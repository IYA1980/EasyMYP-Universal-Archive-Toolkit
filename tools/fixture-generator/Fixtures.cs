// SPDX-License-Identifier: GPL-2.0-only
// All payloads and metadata are artificial; no commercial game bytes.
using System.Buffers.Binary;
using System.IO.Compression;
using System.Text;
public static class Fixtures {
 public static void U(byte[]b,int p,uint v)=>BinaryPrimitives.WriteUInt32LittleEndian(b.AsSpan(p,4),v);
 public static void Q(byte[]b,int p,ulong v)=>BinaryPrimitives.WriteUInt64LittleEndian(b.AsSpan(p,8),v);
 public static uint Crc(byte[] b){uint c=uint.MaxValue;foreach(byte v in b){c^=v;for(int j=0;j<8;j++)c=(c>>1)^((c&1)==1?0xedb88320u:0);}return ~c;}
 public static byte[] Myp(bool compressed=false,int headerSize=8){
  byte[] raw=Encoding.ASCII.GetBytes("123456789"),stored=raw;
  if(compressed){using var m=new MemoryStream();using(var z=new ZLibStream(m,CompressionLevel.Optimal,true))z.Write(raw);stored=m.ToArray();}
  int start=86;byte[] b=new byte[start+headerSize+stored.Length];b[0]=77;b[1]=89;b[2]=80;U(b,4,5);Q(b,12,40);U(b,24,1);U(b,40,1);Q(b,52,(ulong)start);U(b,60,(uint)headerSize);U(b,64,(uint)stored.Length);U(b,68,(uint)raw.Length);U(b,72,0x01020304);U(b,76,0x05060708);U(b,80,0xcbf43926);b[84]=(byte)(compressed?1:0);b[85]=0xa5;
  for(int i=0;i<headerSize;i++)b[start+i]=(byte)(i%251);stored.CopyTo(b,start+headerSize);return b;
 }
 public static byte[] Zip(bool bomb=false,bool empty=false,bool stored=false){using var m=new MemoryStream();using(var zip=new ZipArchive(m,ZipArchiveMode.Create,true)){if(!empty){var entry=zip.CreateEntry("docs/example.txt",stored?CompressionLevel.NoCompression:CompressionLevel.Optimal);entry.LastWriteTime=new DateTimeOffset(2020,1,1,0,0,0,TimeSpan.Zero);using var s=entry.Open();s.Write(bomb?new byte[1000000]:Encoding.ASCII.GetBytes("123456789"));}}return m.ToArray();}
 public static int Find(byte[] b,uint signature){for(int i=0;i<=b.Length-4;i++)if(BinaryPrimitives.ReadUInt32LittleEndian(b.AsSpan(i,4))==signature)return i;throw new Exception("fixture signature not found");}
 public static Dictionary<string,byte[]> Corpus(){var normal=Myp();var zipped=Zip();var dict=new Dictionary<string,byte[]>{{"normal.myp",normal},{"deflated.myp",Myp(true)},{"normal.zip",zipped},{"stored.zip",Zip(stored:true)},{"empty.zip",Zip(empty:true)},{"bomb.zip",Zip(bomb:true)},{"unknown.bin",Encoding.ASCII.GetBytes("synthetic unknown format")},{"fake.myp",new byte[]{77,89,80,0}},{"truncated.zip",zipped[..^8]}};
  byte[] Mut(string name,byte[] src,Action<byte[]> change){var b=src.ToArray();change(b);dict[name]=b;return b;}
  Mut("version.myp",normal,b=>U(b,4,99));Mut("offset.myp",normal,b=>Q(b,52,999999));Mut("overflow.myp",normal,b=>Q(b,52,ulong.MaxValue));Mut("cycle.myp",normal,b=>Q(b,44,40));Mut("overlap.myp",normal,b=>Q(b,52,1));Mut("crc.myp",normal,b=>U(b,80,0));Mut("method.myp",normal,b=>b[84]=7);Mut("adler.myp",Myp(true),b=>b[^1]^=1);
  int cd=Find(zipped,0x02014b50);Mut("crc.zip",zipped,b=>{U(b,14,0);U(b,cd+16,0);});Mut("offset.zip",zipped,b=>U(b,cd+42,uint.MaxValue-1));Mut("count.zip",zipped,b=>b[Find(b,0x06054b50)+10]=2);Mut("encrypted.zip",zipped,b=>b[cd+8]|=1);Mut("fake.zip",zipped,b=>U(b,cd,0));Mut("descriptor-flag.zip",zipped,b=>{b[6]|=8;b[cd+8]|=8;});Mut("method.zip",zipped,b=>{b[8]=12;b[cd+10]=12;});Mut("overlap.zip",zipped,b=>{U(b,cd+42,(uint)cd);});Mut("size-lie.zip",Zip(bomb:true),b=>{int c=Find(b,0x02014b50);U(b,22,9);U(b,c+24,9);});Mut("zlib-header.myp",Myp(true),b=>b[94]=0);dict["truncated.myp"]=normal[..^1];
  // Two table chain and two non-overlapping entries; all bytes artificial.
  var multi=new byte[150];Array.Copy(normal,0,multi,0,86);U(multi,24,2);Q(multi,44,86);U(multi,86,1);Array.Copy(normal,52,multi,98,34);Q(multi,52,132);Q(multi,98,141);U(multi,60,0);U(multi,106,0);U(multi,122,0x0a0b0c0d);System.Text.Encoding.ASCII.GetBytes("123456789").CopyTo(multi,132);System.Text.Encoding.ASCII.GetBytes("123456789").CopyTo(multi,141);dict["multi.myp"]=multi;
  Mut("payload-overlap.myp",multi,b=>Q(b,98,132));Mut("table-overlap.myp",multi,b=>Q(b,44,52));return dict;
 }
 public static void Write(string directory){Directory.CreateDirectory(directory);foreach(var pair in Corpus())File.WriteAllBytes(Path.Combine(directory,pair.Key),pair.Value);}
}
