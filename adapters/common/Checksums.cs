// SPDX-License-Identifier: GPL-2.0-only
// New bitwise CRC32 (IEEE polynomial), not copied from SharpZipLib.
using EasyMyp.Universal;
namespace EasyMyp.Adapters;
public static class Checksums {
 public static (uint Crc,uint Adler,long Length) Consume(Stream stream,SafeInput input,long expected,Stream? destination=null){
  uint crc=0xffffffff,a=1,b=0;long total=0;byte[] block=new byte[32768];
  while(true){input.Check();int n=stream.Read(block);if(n==0)break;total=checked(total+n);if(total>expected||total>input.Limits.MaxEntryBytes)throw new ArchiveFault("limit","Decoder exceeded output size bound");
   destination?.Write(block,0,n);
   foreach(byte value in block.AsSpan(0,n)){crc^=value;for(int k=0;k<8;k++)crc=(crc>>1)^((crc&1)!=0?0xedb88320u:0);a=(a+value)%65521;b=(b+a)%65521;}}
  if(total!=expected)throw new ArchiveFault("invalid","Decoded size differs from declaration");return (~crc,(b<<16)|a,total);
 }
}
