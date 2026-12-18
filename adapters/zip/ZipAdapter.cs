// SPDX-License-Identifier: GPL-2.0-only
// New bounded preflight + .NET ZipArchive. APPNOTE referenced, not reproduced.
using System.Buffers.Binary;
using System.IO.Compression;
using EasyMyp.Universal;
namespace EasyMyp.Adapters;
public sealed class ZipAdapter:IFormatAdapter {
 public string Id=>"zip";
 public Capabilities Capabilities=>new(true,true,true,false,"Single-disk classic ZIP; stored/deflate; no data descriptor; bounded preflight + .NET ZipArchive",["ZIP64","encryption","multi-disk","data descriptors","other methods","write","full extra-field semantics"],true);
 static uint U(byte[]b,int p)=>BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(p,4));static ushort W(byte[]b,int p)=>BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(p,2));
 public Probe Probe(SafeInput input){if(input.Length<4)return new(Id,"unknown",0,"No ZIP signature");uint m=U(input.At(0,4),0);return m is 0x04034b50 or 0x06054b50?new(Id,"recognized",100,"ZIP signature; structure not validated"):new(Id,"unknown",0,"Signature mismatch; prefixed/self-extracting ZIP unsupported");}
 public ReadResult Read(SafeInput input,bool verify,string mode){
  if(input.Length<22)throw new ArchiveFault("invalid","Truncated ZIP end record");int n=(int)Math.Min(input.Length,65557);long tailStart=input.Length-n;var tail=input.At(tailStart,n);int found=-1;
  for(int i=n-22;i>=0;i--){input.Check();if(U(tail,i)==0x06054b50&&i+22+W(tail,i+20)==n){found=i;break;}}
  if(found<0)throw new ArchiveFault("invalid","ZIP end record missing or truncated");long eocd=tailStart+found;var end=tail[found..];
  if(W(end,4)!=0||W(end,6)!=0)throw new ArchiveFault("unsupported","Multi-disk ZIP not supported");
  if(W(end,8)!=W(end,10))throw new ArchiveFault("invalid","ZIP end record counts differ");
  uint count=W(end,10),cdSize=U(end,12),cdStart=U(end,16);if(count==65535||cdSize==uint.MaxValue||cdStart==uint.MaxValue)throw new ArchiveFault("unsupported","ZIP64 not supported");if(count>input.Limits.MaxEntries)throw new ArchiveFault("limit","ZIP entry limit");
  long cdEnd=Ranges.End(cdStart,cdSize,input.Length);if(cdEnd!=eocd)throw new ArchiveFault("invalid","ZIP central directory boundary mismatch");long pos=cdStart;var ranges=new List<(long Start,long End)>{(cdStart,cdEnd),(eocd,input.Length)};var records=new List<(uint Crc,ushort Method,long Stored,long Size,uint Local,long Data)>();
  for(uint i=0;i<count;i++){
   input.Check();var c=input.At(pos,46);if(U(c,0)!=0x02014b50)throw new ArchiveFault("invalid","ZIP central signature mismatch");ushort flags=W(c,8),method=W(c,10),nl=W(c,28),el=W(c,30),cl=W(c,32);uint crc=U(c,16),stored=U(c,20),size=U(c,24),local=U(c,42);
   if(W(c,34)!=0)throw new ArchiveFault("unsupported","Split ZIP entry");if(stored==uint.MaxValue||size==uint.MaxValue||local==uint.MaxValue)throw new ArchiveFault("unsupported","ZIP64 entry");
   if((flags&~0x0800)!=0||method is not (0 or 8))throw new ArchiveFault("unsupported","ZIP flags/encryption/data-descriptor/method outside supported subset");
   input.ReserveMemory(checked(6L*(nl+el+cl)+512));long next=Ranges.End((ulong)pos,checked(46UL+nl+el+cl),cdEnd);var name=input.At(pos+46,nl);var l=input.At(local,30);if(U(l,0)!=0x04034b50||W(l,6)!=flags||W(l,8)!=method||U(l,14)!=crc||U(l,18)!=stored||U(l,22)!=size)throw new ArchiveFault("invalid","ZIP local/central fields differ");
   ushort ln=W(l,26),le=W(l,28);if(ln!=nl||!input.At((long)local+30,ln).SequenceEqual(name))throw new ArchiveFault("invalid","ZIP local/central names differ");long data=Ranges.End(local,checked(30UL+ln+le),input.Length);long payloadEnd=Ranges.End((ulong)data,stored,input.Length);ranges.Add((local,payloadEnd));input.DeclareSize(size,stored);records.Add((crc,method,stored,size,local,data));pos=next;
  }
  if(pos!=cdEnd)throw new ArchiveFault("invalid","ZIP entry count/directory size mismatch");Ranges.Disjoint(ranges);
  using var view=input.View();using var zip=new ZipArchive(view,ZipArchiveMode.Read,true);if(zip.Entries.Count!=count)throw new ArchiveFault("invalid","ZIP runtime/preflight count differs");var entries=new List<Entry>();var diagnostics=new List<Diagnostic>();
  for(int i=0;i<zip.Entries.Count;i++){
   input.Check();var e=zip.Entries[i];var r=records[i];if(e.Length!=r.Size||e.CompressedLength!=r.Stored)throw new ArchiveFault("invalid","ZIP runtime/preflight sizes differ");
   entries.Add(new(i.ToString(),e.FullName,r.Stored,r.Size,new(){{"data_offset",r.Data},{"entry_type",((e.ExternalAttributes>>16)&0xf000)==0xa000?"symlink":e.FullName.EndsWith("/")?"directory":"file"},{"compression_method",r.Method},{"crc32",r.Crc.ToString("X8")},{"local_header_offset",r.Local},{"last_write_time",e.LastWriteTime.ToString("O")},{"external_attributes",e.ExternalAttributes},{"extra_fields","opaque/not semantically validated"}}));
   if(e.FullName.Split('/','\\').Any(x=>x=="..")||e.FullName.StartsWith('/')||e.FullName.Contains(':'))diagnostics.Add(new("unsafe_name","Name is metadata only; extraction not provided","warning",i.ToString()));
   if(verify)Decode(input,entries[^1],mode);
  }
  return new(entries,diagnostics,verify?"verified":"observed");
 }
 public string Decode(SafeInput input,Entry entry,string mode,Stream? destination=null){
  long data=Convert.ToInt64(entry.Metadata["data_offset"]);int method=Convert.ToInt32(entry.Metadata["compression_method"]);using var payload=input.View(data,entry.StoredSize);
  if(method==8){using var inspect=input.View(data,entry.StoredSize);var info=DeflateInspector.Inspect(inspect,input,entry.Size);if(info.ConsumedBytes!=entry.StoredSize||info.OutputBytes!=entry.Size)throw new ArchiveFault("invalid","ZIP deflate ends early or has extra bytes");}
  using Stream decoded=method==0?payload:new DeflateStream(payload,CompressionMode.Decompress);var result=Checksums.Consume(decoded,input,entry.Size,destination);uint expected=Convert.ToUInt32(entry.Metadata["crc32"]?.ToString(),16);if(result.Crc!=expected)throw new ArchiveFault("invalid","ZIP CRC32 mismatch");return "verified";
 }

}
