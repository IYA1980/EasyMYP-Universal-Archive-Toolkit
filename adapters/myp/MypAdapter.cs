// SPDX-License-Identifier: GPL-2.0-only
// New implementation from P1 field evidence, not a transplant of legacy code.
using System.Buffers.Binary;
using System.IO.Compression;
using EasyMyp.Universal;
namespace EasyMyp.Adapters;
public sealed class MypAdapter:IFormatAdapter {
 public string Id=>"myp";
 public Capabilities Capabilities=>new(true,true,true,false,"MYP magic, version 5 observed profile; method 0/1; synthetic validation only",["other versions/profiles","new-entry metadata semantics","write","historical stream variants limited by structural checks"],true);
 static uint U(byte[]b,int p)=>BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(p,4));
 static ulong Q(byte[]b,int p)=>BinaryPrimitives.ReadUInt64LittleEndian(b.AsSpan(p,8));
 public Probe Probe(SafeInput input){if(input.Length<4)return new(Id,"unknown",0,"Too short for signature");return input.At(0,4).SequenceEqual(new byte[]{77,89,80,0})?new(Id,"recognized",100,"Signature only; not validation or write permission"):new(Id,"unknown",0,"Signature mismatch");}
 public ReadResult Read(SafeInput input,bool verify,string mode){
  var header=input.At(0,40);if(!header.AsSpan(0,4).SequenceEqual(new byte[]{77,89,80,0}))throw new ArchiveFault("invalid","MYP signature mismatch");
  if(U(header,4)!=5)throw new ArchiveFault("unsupported","Only observed MYP version 5 profile is supported");
  var ranges=new List<(long Start,long End)>{(0,40)};var pending=new List<(Entry Entry,long Start,long Data,uint Crc,byte Method)>();var keys=new HashSet<string>();var visited=new HashSet<ulong>();ulong table=Q(header,12);uint claimed=U(header,24);int slots=0;long usable=0;
  if(table==0)throw new ArchiveFault("invalid","Missing first MYP table");
  while(table!=0){input.Check();if(!visited.Add(table))throw new ArchiveFault("invalid","MYP table cycle");if(visited.Count>input.Limits.MaxTables)throw new ArchiveFault("limit","Table limit");
   Ranges.End(table,12,input.Length);var th=input.At((long)table,12);uint count=U(th,0);ulong bytes=checked(12UL+34UL*count);long end=Ranges.End(table,bytes,input.Length);ranges.Add(((long)table,end));
   if(count>input.Limits.MaxEntries-slots)throw new ArchiveFault("limit","Descriptor slot limit");slots+=checked((int)count);
   for(uint i=0;i<count;i++){
    long off=checked((long)table+12+34L*i);var d=input.At(off,34);ulong start=Q(d,0);uint hs=U(d,8),stored=U(d,12),size=U(d,16);uint sh=U(d,20),ph=U(d,24),crc=U(d,28);byte method=d[32];
    if(d.All(x=>x==0))continue;
    if(start==0||stored==0||size==0)throw new ArchiveFault("unsupported","Nonzero empty/partial MYP descriptor is not in validated profile");
    long rangeEnd=Ranges.End(start,checked((ulong)hs+stored),input.Length);long data=Ranges.End(start,hs,input.Length);ranges.Add(((long)start,rangeEnd));input.DeclareSize(size,stored);
    string key=$"{ph:X8}_{sh:X8}";if(!keys.Add(key))throw new ArchiveFault("invalid","Duplicate MYP file hash");usable++;
    var meta=new Dictionary<string,object?>{{"profile","observed-v5"},{"archive_unknown_8_11",Convert.ToHexString(header.AsSpan(8,4))},{"archive_unknown_20_23",Convert.ToHexString(header.AsSpan(20,4))},{"archive_unknown_28_39",Convert.ToHexString(header.AsSpan(28,12))},{"descriptor_raw_hex",Convert.ToHexString(d)},{"hash",key},{"data_offset",data},{"descriptor_offset",off},{"starting_position",start},{"header_size",hs},{"compression_method",method},{"byte33",d[33]},{"descriptor_crc32",crc.ToString("X8")},{"opaque_metadata",hs>0},{"metadata_semantics","unknown"}};
    if(hs>0){using var ms=input.View((long)start,hs);meta["metadata_sha256"]=Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(ms)).ToLowerInvariant();}
    pending.Add((new(key,null,stored,size,meta),(long)start,data,crc,method));
   }table=Q(th,4);
  }
  if(usable!=claimed)throw new ArchiveFault("invalid","MYP claimed count differs from usable descriptors");Ranges.Disjoint(ranges);
  var diags=new List<Diagnostic>();bool unsupported=false,compat=false;
  foreach(var p in pending){input.Check();if(p.Method>1){unsupported=true;diags.Add(new("method_unsupported","Unknown MYP compression method","warning",p.Entry.Id));continue;}if(!verify)continue;
   if(Decode(input,p.Entry,mode)!="verified"){compat=true;diags.Add(new("compatibility_adler_mismatch","Adler mismatch; structural/length/CRC checked; not strict verification","warning",p.Entry.Id));}
  }
  return new(pending.Select(x=>x.Entry).ToList(),diags,unsupported?"unsupported":verify&&!compat?"verified":"observed");
 }
 public string Decode(SafeInput input,Entry entry,string mode,Stream? destination=null){
  long data=Convert.ToInt64(entry.Metadata["data_offset"]);int method=Convert.ToInt32(entry.Metadata["compression_method"]);uint crc=Convert.ToUInt32(entry.Metadata["descriptor_crc32"]?.ToString(),16);bool mismatch=false;
  using var stored=input.View(data,entry.StoredSize);(uint Crc,uint Adler,long Length) result;
  if(method==0)result=Checksums.Consume(stored,input,entry.Size,destination);
  else if(method==1){
   if(entry.StoredSize<2)throw new ArchiveFault("invalid","Truncated zlib header");var z=input.At(data,2);if((z[0]&15)!=8||(z[0]>>4)>7||((z[0]<<8)+z[1])%31!=0)throw new ArchiveFault("invalid","Invalid zlib header");if((z[1]&32)!=0)throw new ArchiveFault("unsupported","zlib dictionary unsupported");
   using var inspect=input.View(data+2,entry.StoredSize-2);var info=DeflateInspector.Inspect(inspect,input,entry.Size);long trailer=entry.StoredSize-2-info.ConsumedBytes;
   entry.Metadata["deflate_consumed_bytes"]=info.ConsumedBytes;entry.Metadata["deflate_output_bytes"]=info.OutputBytes;entry.Metadata["trailer_bytes"]=trailer;
   if(info.OutputBytes!=entry.Size)throw new ArchiveFault("invalid","Deflate output declaration mismatch");if(trailer!=4)throw new ArchiveFault("invalid",trailer<4?"Truncated zlib trailer":"Extra trailing zlib data");
   using var body=input.View(data+2,info.ConsumedBytes);using var decoded=new DeflateStream(body,CompressionMode.Decompress);result=Checksums.Consume(decoded,input,entry.Size,destination);
   uint adler=BinaryPrimitives.ReadUInt32BigEndian(input.At(data+2+info.ConsumedBytes,4));mismatch=result.Adler!=adler;if(mismatch&&mode=="strict")throw new ArchiveFault("invalid","zlib Adler32 mismatch");
  }else throw new ArchiveFault("unsupported","MYP compression method unsupported");
  if(result.Crc!=crc)throw new ArchiveFault("invalid","MYP descriptor CRC32 mismatch");return mismatch?"observed":"verified";
 }

}
