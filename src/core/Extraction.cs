// SPDX-License-Identifier: GPL-2.0-only
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using Microsoft.Win32.SafeHandles;
namespace EasyMyp.Universal;
public static class Extraction {
 public static List<ExtractionItem> Plan(IReadOnlyList<Entry> entries,string[]? selected){
  var wanted=selected==null?null:new HashSet<string>(selected,StringComparer.Ordinal);if(wanted!=null&&wanted.Any(id=>!entries.Any(e=>e.Id==id)))throw new ArchiveFault("usage","Unknown selected entry ID");
  var result=new List<ExtractionItem>();for(int i=0;i<entries.Count;i++){var e=entries[i];if(wanted!=null&&!wanted.Contains(e.Id))continue;if(e.Metadata.TryGetValue("entry_type",out var type)&&type?.ToString() is "symlink" or "directory")throw new ArchiveFault("unsupported","Link/directory entries cannot be materialized in flat-file extraction");
   string tag=Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(e.Id))).ToLowerInvariant()[..16];result.Add(new(e.Id,e.Name,$"entry-{i:D6}-{tag}.bin",e.Size,"planned"));}
  return result;
 }
 public static ExtractionItem Materialize(SafeInput input,IFormatAdapter adapter,Entry entry,string mode,ExtractionItem item,WindowsOutputGuard guard){
  input.Check();string temporary=Path.Combine(guard.Root,item.OutputName);using var handle=Native.CreateFileW(temporary,0xc0010000,0,IntPtr.Zero,1,0x80,IntPtr.Zero);if(handle.IsInvalid)throw new ArchiveFault("io","Cannot create exclusive output staging file");
  using var file=new FileStream(handle,FileAccess.ReadWrite,65536,false);bool committed=false;Native.DeleteOnClose(handle);try{using var digest=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);using var sink=new DigestWriter(file,digest,input);string state=adapter.Decode(input,entry,mode,sink);if(state!="verified")throw new ArchiveFault("invalid","Extraction requires complete applicable checksum verification; compatibility observation is not success");file.Flush(true);if(file.Length!=entry.Size)throw new ArchiveFault("invalid","Output length mismatch");string expected=Convert.ToHexString(digest.GetHashAndReset()).ToLowerInvariant();file.Position=0;using var check=IncrementalHash.CreateHash(HashAlgorithmName.SHA256);byte[] buffer=new byte[65536];int n;while((n=file.Read(buffer))>0){input.Check();check.AppendData(buffer,0,n);}string actual=Convert.ToHexString(check.GetHashAndReset()).ToLowerInvariant();if(expected!=actual)throw new ArchiveFault("invalid","Read-back output hash mismatch");input.Check();Native.VerifyCommitted(handle,Path.Combine(guard.Root,item.OutputName),true);Native.Keep(handle);Native.VerifyCommitted(handle,Path.Combine(guard.Root,item.OutputName));committed=true;return item with{Status="extracted",Sha256=actual};}
  finally{if(!committed&&!handle.IsClosed)Native.DeleteOnClose(handle);}
 }
 sealed class DigestWriter(Stream target,IncrementalHash hash,SafeInput input):Stream {
  public override bool CanRead=>false;public override bool CanSeek=>false;public override bool CanWrite=>true;public override long Length=>target.Length;public override long Position{get=>target.Position;set=>throw new NotSupportedException();}
  public override void Write(byte[] b,int o,int c){input.Check();target.Write(b,o,c);hash.AppendData(b,o,c);}public override void Write(ReadOnlySpan<byte> b){input.Check();target.Write(b);hash.AppendData(b);}public override void Flush()=>target.Flush();public override int Read(byte[]b,int o,int c)=>throw new NotSupportedException();public override long Seek(long p,SeekOrigin s)=>throw new NotSupportedException();public override void SetLength(long n)=>throw new NotSupportedException();
 }
 internal static class Native {
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]internal static extern SafeFileHandle CreateFileW(string path,uint access,uint share,IntPtr security,uint disposition,uint flags,IntPtr template);
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]internal static extern bool CreateDirectoryW(string path,IntPtr security);
  [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]internal static extern bool GetFileInformationByHandle(SafeFileHandle h,out FileInfo info);
  [DllImport("kernel32.dll",SetLastError=true)][return:MarshalAs(UnmanagedType.Bool)]static extern bool SetFileInformationByHandle(SafeFileHandle h,int cls,IntPtr data,uint size);
  [StructLayout(LayoutKind.Sequential)]internal struct FileInfo {public uint Attributes;public System.Runtime.InteropServices.ComTypes.FILETIME Creation,Access,Write;public uint Volume,SizeHigh,SizeLow,Links,IndexHigh,IndexLow;}
  [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern uint GetFinalPathNameByHandleW(SafeFileHandle handle,StringBuilder path,uint size,uint flags);
  internal static void VerifyCommitted(SafeFileHandle handle,string expected,bool pending=false){var name=new StringBuilder(1024);uint n=GetFinalPathNameByHandleW(handle,name,1024,0);if(n==0||n>=1024)throw new ArchiveFault("io","Cannot verify committed file identity");string actual=name.ToString();if(actual.StartsWith(@"\\?\"))actual=actual[4..];bool got=GetFileInformationByHandle(handle,out var info);if(!string.Equals(Path.GetFullPath(actual),Path.GetFullPath(expected),StringComparison.OrdinalIgnoreCase)||!got||(pending?info.Links>1:info.Links!=1))throw new ArchiveFault("io","Committed path/identity/hardlink verification failed: "+actual+" links="+info.Links);}
  internal static void Keep(SafeFileHandle handle){IntPtr p=Marshal.AllocHGlobal(4);try{Marshal.WriteInt32(p,0);if(!SetFileInformationByHandle(handle,4,p,4))throw new ArchiveFault("io","Cannot clear delete-pending state after validation");}finally{Marshal.FreeHGlobal(p);}}
  internal static void DeleteOnClose(SafeFileHandle handle){IntPtr p=Marshal.AllocHGlobal(4);try{Marshal.WriteInt32(p,1);if(!SetFileInformationByHandle(handle,4,p,4))throw new ArchiveFault("io","Staging cleanup failed; partial file must not be treated as extracted");}finally{Marshal.FreeHGlobal(p);}}
 }
}
public sealed class WindowsOutputGuard:IDisposable {
 readonly List<SafeFileHandle> held=[];public string Root{get;}internal SafeFileHandle Handle=>held[^1];
 public WindowsOutputGuard(string path){
  if(!OperatingSystem.IsWindows())throw new ArchiveFault("unsupported","Secure extraction currently requires validated Windows NTFS directory-handle guard");Root=Path.GetFullPath(path);
  if(Root.StartsWith(@"\\")||Root.Length>240||Root.Length<4||Root[1]!=':'||Root[2]!=Path.DirectorySeparatorChar)throw new ArchiveFault("usage","Output must be a local normal drive path");
  string drive=Path.GetPathRoot(Root)!;if(new DriveInfo(drive).DriveFormat!="NTFS")throw new ArchiveFault("unsupported","Only NTFS extraction guard is validated");
  try{string parent=Path.GetDirectoryName(Root)??throw new ArchiveFault("usage","No parent directory");string current=drive;Lock(current);foreach(string part in parent[drive.Length..].Split(Path.DirectorySeparatorChar,StringSplitOptions.RemoveEmptyEntries)){current=Path.Combine(current,part);Lock(current);}
   if(!Extraction.Native.CreateDirectoryW(Root,IntPtr.Zero))throw new ArchiveFault("io","Output directory must be newly created; existing paths are refused");Lock(Root,true);
  }catch{Dispose();throw;}
 }
 void Lock(string path,bool writable=false){var h=Extraction.Native.CreateFileW(path,writable?0x83u:0x81u,1,IntPtr.Zero,3,0x02200000,IntPtr.Zero);if(h.IsInvalid){h.Dispose();throw new ArchiveFault("io","Cannot lock output ancestor directory");}held.Add(h);if(!Extraction.Native.GetFileInformationByHandle(h,out var info)||(info.Attributes&0x400)!=0||(info.Attributes&0x10)==0)throw new ArchiveFault("io","Reparse point or non-directory output ancestor refused");}
 public void Dispose(){for(int i=held.Count-1;i>=0;i--)held[i].Dispose();held.Clear();}
}
