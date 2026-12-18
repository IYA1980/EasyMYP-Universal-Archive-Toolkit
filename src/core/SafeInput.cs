// SPDX-License-Identifier: GPL-2.0-only
using System.Diagnostics;
using System.Security.Cryptography;
namespace EasyMyp.Universal;
public sealed class SafeInput:IDisposable {
 readonly FileStream file;readonly Stopwatch clock=Stopwatch.StartNew();readonly CancellationToken token;long readBytes,totalOutput,memoryReserved;
 public Limits Limits {get;} public long Length {get;}
 public SafeInput(string path,Limits limits,CancellationToken token=default){limits.Validate();Limits=limits;this.token=token;Check();file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);Length=file.Length;if(Length>limits.MaxInputBytes){file.Dispose();throw new ArchiveFault("limit","Input size limit");}}
 public void Check(){if(token.IsCancellationRequested)throw new ArchiveFault("cancelled","Operation cancelled");if(clock.ElapsedMilliseconds>=Limits.TimeoutMs)throw new ArchiveFault("timeout","Operation deadline exceeded");}
 public byte[] At(long offset,int count){Check();if(count<0||count>1048576)throw new ArchiveFault("limit","Read allocation limit");Ranges.End((ulong)offset,(ulong)count,Length);byte[] b=new byte[count];ReadInto(offset,b);return b;}
 internal int ReadInto(long offset,Span<byte> buffer){Check();Ranges.End((ulong)offset,(ulong)buffer.Length,Length);if(buffer.Length>Limits.MaxReadBytes-readBytes)throw new ArchiveFault("limit","Cumulative read limit");readBytes+=buffer.Length;int done=0;while(done<buffer.Length){Check();int n=RandomAccess.Read(file.SafeFileHandle,buffer[done..],offset+done);if(n==0)throw new ArchiveFault("invalid","Unexpected short read");done+=n;}return done;}
 public Stream View(long offset=0,long? count=null){var n=count??Length-offset;Ranges.End((ulong)offset,(ulong)n,Length);return new ViewStream(this,offset,n);}
 public string Hash(){using var s=View();return Convert.ToHexString(SHA256.HashData(s)).ToLowerInvariant();}
 public bool LengthUnchanged=>file.Length==Length;
 public void DeclareSize(long size,long stored){Check();if(size<0||stored<0||size>Limits.MaxEntryBytes)throw new ArchiveFault("limit","Entry size limit");if(size>0&&(stored==0||(double)size/stored>Limits.MaxRatio))throw new ArchiveFault("limit","Compression ratio limit");if(size>Limits.MaxTotalBytes-totalOutput)throw new ArchiveFault("limit","Aggregate output limit");totalOutput+=size;ReserveMemory(4096);}
 public void ReserveMemory(long bytes){Check();if(bytes<0||bytes>Limits.MaxMemoryBytes-memoryReserved)throw new ArchiveFault("limit","Estimated managed working-memory budget");memoryReserved+=bytes;}
 public void Dispose()=>file.Dispose();
 sealed class ViewStream(SafeInput owner,long start,long length):Stream {
  long position;public override bool CanRead=>true;public override bool CanSeek=>true;public override bool CanWrite=>false;public override long Length=>length;public override long Position{get=>position;set{if(value<0||value>length)throw new ArchiveFault("invalid","Seek outside slice");position=value;}}
  public override int Read(byte[] b,int o,int c)=>Read(b.AsSpan(o,c));public override int Read(Span<byte>b){owner.Check();int n=(int)Math.Min(Math.Min(b.Length,65536),length-position);if(n==0)return 0;owner.ReadInto(start+position,b[..n]);position+=n;return n;}
  public override long Seek(long offset,SeekOrigin origin){try{Position=checked((origin switch{SeekOrigin.Begin=>0,SeekOrigin.Current=>position,SeekOrigin.End=>length,_=>throw new ArgumentOutOfRangeException(nameof(origin))})+offset);return position;}catch(OverflowException){throw new ArchiveFault("invalid","Seek overflow");}}
  public override void Flush(){}public override void Write(byte[]b,int o,int c)=>throw new NotSupportedException();public override void SetLength(long v)=>throw new NotSupportedException();
 }
}
