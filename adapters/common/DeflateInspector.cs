// SPDX-License-Identifier: GPL-2.0-only
// New bounded structural RFC1951 reader. Does not materialize decoded payload.
using EasyMyp.Universal;
namespace EasyMyp.Adapters;
public sealed record DeflateInfo(long OutputBytes,long ConsumedBytes,int PaddingBits,bool PaddingZero);
public static class DeflateInspector {
 static readonly int[] LB=[3,4,5,6,7,8,9,10,11,13,15,17,19,23,27,31,35,43,51,59,67,83,99,115,131,163,195,227,258];
 static readonly int[] LE=[0,0,0,0,0,0,0,0,1,1,1,1,2,2,2,2,3,3,3,3,4,4,4,4,5,5,5,5,0];
 static readonly int[] DB=[1,2,3,4,5,7,9,13,17,25,33,49,65,97,129,193,257,385,513,769,1025,1537,2049,3073,4097,6145,8193,12289,16385,24577];
 static readonly int[] DE=[0,0,0,0,1,1,2,2,3,3,4,4,5,5,6,6,7,7,8,8,9,9,10,10,11,11,12,12,13,13];
 public static DeflateInfo Inspect(Stream stream,SafeInput input,long maxOutput){
  var bits=new Bits(stream,input);long output=0;bool last=false;int blocks=0;
  while(!last){input.Check();if(++blocks>1000000)throw new ArchiveFault("limit","Deflate block budget");last=bits.Read(1)!=0;int type=bits.Read(2);
   if(type==0){bits.Align();int len=bits.Read(16),inverse=bits.Read(16);if((len^inverse)!=65535)throw new ArchiveFault("invalid","Deflate stored block length mismatch");for(int j=0;j<len;j++)bits.Read(8);output=checked(output+len);}
   else if(type is 1 or 2){Huffman lit,dist;
    if(type==1){int[] lengths=new int[288];for(int i=0;i<288;i++)lengths[i]=i<144?8:i<256?9:i<280?7:8;lit=new(lengths);dist=new(Enumerable.Repeat(5,32).ToArray());}
    else {int nl=bits.Read(5)+257,nd=bits.Read(5)+1,nc=bits.Read(4)+4;if(nl>286)throw new ArchiveFault("invalid","Deflate HLIT invalid");int[] order=[16,17,18,0,8,7,9,6,10,5,11,4,12,3,13,2,14,1,15];int[] cl=new int[19];for(int i=0;i<nc;i++)cl[order[i]]=bits.Read(3);var code=new Huffman(cl);var all=new List<int>();
     while(all.Count<nl+nd){int s=code.Decode(bits);if(s<16)all.Add(s);else{int repeat,value;if(s==16){if(all.Count==0)throw new ArchiveFault("invalid","Deflate repeat without previous length");repeat=bits.Read(2)+3;value=all[^1];}else if(s==17){repeat=bits.Read(3)+3;value=0;}else if(s==18){repeat=bits.Read(7)+11;value=0;}else throw new ArchiveFault("invalid","Deflate code length symbol");if(repeat>nl+nd-all.Count)throw new ArchiveFault("invalid","Deflate repeated lengths exceed tree");for(int i=0;i<repeat;i++)all.Add(value);}}
     if(all[256]==0)throw new ArchiveFault("invalid","Deflate tree has no end marker");lit=new(all.Take(nl).ToArray());dist=new(all.Skip(nl).ToArray());}
    while(true){input.Check();int s=lit.Decode(bits);if(s<256)output++;else if(s==256)break;else{int i=s-257;if(i<0||i>=LB.Length)throw new ArchiveFault("invalid","Reserved deflate length");int length=LB[i]+bits.Read(LE[i]);int ds=dist.Decode(bits);if(ds>=30)throw new ArchiveFault("invalid","Reserved deflate distance");int distance=DB[ds]+bits.Read(DE[ds]);if(distance>output)throw new ArchiveFault("invalid","Deflate distance before output");output=checked(output+length);}if(output>maxOutput)throw new ArchiveFault("limit","Deflate output exceeds bound");}
   }else throw new ArchiveFault("invalid","Reserved deflate block type");
   if(output>maxOutput)throw new ArchiveFault("limit","Deflate output exceeds bound");
  }
  return new(output,(bits.Position+7)/8,(int)((8-bits.Position%8)%8),bits.PaddingZero);
 }
 sealed class Bits(Stream stream,SafeInput input){readonly byte[] buffer=new byte[32768];int pos,count,current,remaining;public long Position{get;private set;}public bool PaddingZero=>remaining==0||current==0;
  public int Read(int n){int result=0;for(int i=0;i<n;i++){if(remaining==0){if(pos==count){input.Check();count=stream.Read(buffer);pos=0;if(count==0)throw new ArchiveFault("invalid","Truncated deflate bitstream");}current=buffer[pos++];remaining=8;}result|=(current&1)<<i;current>>=1;remaining--;Position++;}return result;}
  public void Align(){if(remaining>0)Read(remaining);}
 }
 sealed class Huffman {readonly Dictionary<int,int> map=[];readonly int max;
  public Huffman(int[] lengths){int[] counts=new int[16],next=new int[16];foreach(int n in lengths){if(n<0||n>15)throw new ArchiveFault("invalid","Huffman bit length");if(n>0)counts[n]++;}int left=1,code=0;for(int i=1;i<=15;i++){left=(left<<1)-counts[i];if(left<0)throw new ArchiveFault("invalid","Oversubscribed Huffman tree");code=(code+counts[i-1])<<1;next[i]=code;}for(int i=0;i<lengths.Length;i++){int n=lengths[i];if(n>0){map[(n<<16)|next[n]++]=i;max=Math.Max(max,n);}}}
  public int Decode(Bits b){int code=0;for(int n=1;n<=max;n++){code=(code<<1)|b.Read(1);if(map.TryGetValue((n<<16)|code,out int s))return s;}throw new ArchiveFault("invalid","Invalid or empty Huffman code");}
 }
}
