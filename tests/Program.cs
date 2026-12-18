// SPDX-License-Identifier: GPL-2.0-only
using EasyMyp.Universal;
using EasyMyp.Adapters;
using System.Text.Json;
using System.Security.Cryptography;
if(args.Length==4&&args[0]=="--pending-child")return P3Tests.PendingChild(args[1],args[2],args[3]);
var directory=args.Length>0?args[0]:"tests/fixtures/synthetic/generated";Fixtures.Write(directory);
var outcomes=new List<object>();int failed=0,skipped=0;
void Skip(string id){skipped++;outcomes.Add(new{id,status="SKIPPED",detail="Requires Windows local NTFS backend"});}
void Test(string id,Action body){try{body();outcomes.Add(new{id,status="PASS"});}catch(Exception e){failed++;outcomes.Add(new{id,status="FAIL",detail=e.Message});}}
void Assert(bool value,string why){if(!value)throw new Exception(why);}
ArchiveEngine Engine(){var e=new ArchiveEngine();e.Register(new MypAdapter());e.Register(new ZipAdapter());return e;}
Response Run(string name,string operation="verify",Limits? limits=null,string mode="strict")=>Engine().Run(Path.Combine(directory,name),operation,mode,limits);
foreach(var name in new[]{"normal.myp","deflated.myp","multi.myp","normal.zip","stored.zip","empty.zip"}){
 Test("verify_"+name,()=>{var r=Run(name);Assert(r.Status=="verified",r.Status+":"+string.Join(',',r.Diagnostics.Select(d=>d.Message)));Assert(r.Source?.Unchanged==true,"input identity");});
 Test("list_"+name,()=>Assert(Run(name,"list").Status=="observed","listing"));
 Test("probe_"+name,()=>Assert(Run(name,"probe").Status=="observed","probe"));}
foreach(var name in new[]{"fake.myp","truncated.zip","offset.myp","overflow.myp","cycle.myp","overlap.myp","crc.myp","crc.zip","offset.zip","count.zip","fake.zip","adler.myp","truncated.myp","zlib-header.myp","payload-overlap.myp","table-overlap.myp","overlap.zip"})Test("reject_"+name,()=>Assert(Run(name).Status=="invalid","must reject: "+Run(name).Status));
Test("unknown",()=>Assert(Run("unknown.bin").Status=="unknown","unknown"));
foreach(var name in new[]{"version.myp","method.myp","encrypted.zip","method.zip","descriptor-flag.zip"})Test("unsupported_"+name,()=>Assert(Run(name).Status=="unsupported","unsupported"));
Test("compatibility_adler_not_strict",()=>{var r=Run("adler.myp",mode:"compatibility");Assert(r.Status=="observed"&&r.Diagnostics.Any(d=>d.Code=="compatibility_adler_mismatch"),"compat not verified");});
Test("crc_still_required_in_compat",()=>Assert(Run("crc.myp",mode:"compatibility").Status=="invalid","CRC"));
Test("bomb_ratio",()=>Assert(Run("bomb.zip").Status=="limit","ratio"));
Test("entry_count_limit",()=>Assert(Run("multi.myp",limits:new(MaxEntries:1)).Status=="limit","count"));
Test("table_limit",()=>Assert(Run("multi.myp",limits:new(MaxTables:1)).Status=="limit","tables"));
Test("lying_zip_output_bound",()=>Assert(Run("size-lie.zip").Status=="limit","actual output"));
Test("entry_limit",()=>Assert(Run("normal.myp",limits:new(MaxEntryBytes:8)).Status=="limit","entry"));
Test("aggregate_limit",()=>Assert(Run("normal.zip",limits:new(MaxTotalBytes:8)).Status=="limit","total"));
Test("input_limit",()=>Assert(Run("normal.zip",limits:new(MaxInputBytes:4)).Status=="limit","input"));
Test("read_budget",()=>Assert(Run("normal.myp",limits:new(MaxReadBytes:4)).Status=="limit","read"));
Test("cancelled",()=>{using var c=new CancellationTokenSource();c.Cancel();Assert(Engine().Run(Path.Combine(directory,"normal.myp"),token:c.Token).Status=="cancelled","cancel");});
Test("timeout",()=>{using var s=new SafeInput(Path.Combine(directory,"normal.myp"),new(TimeoutMs:2));Thread.Sleep(5);try{s.Check();throw new Exception("deadline not enforced");}catch(ArchiveFault e){Assert(e.Code=="timeout","timeout");}});
Test("mid_read_cancellation",()=>{using var c=new CancellationTokenSource();using var input=new SafeInput(Path.Combine(directory,"normal.zip"),new(),c.Token);using var stream=input.View();stream.ReadByte();c.Cancel();try{stream.ReadByte();throw new Exception("cancellation ignored");}catch(ArchiveFault e){Assert(e.Code=="cancelled","cancel code");}});
Test("invalid_limits",()=>{var r=Run("normal.zip",limits:new(MaxRatio:double.NaN));Assert(r.Status=="usage","NaN");JsonSerializer.Serialize(r);});
Test("crc32_adler_known_vector",()=>{using var input=new SafeInput(Path.Combine(directory,"normal.myp"),new());using var m=new MemoryStream(System.Text.Encoding.ASCII.GetBytes("123456789"));var c=Checksums.Consume(m,input,9);Assert(c.Crc==0xcbf43926&&c.Adler==0x091e01de,"known checksums");});
Test("bounded_read_only",()=>{using var i=new SafeInput(Path.Combine(directory,"normal.myp"),new());using var s=i.View();Assert(!s.CanWrite,"read only");try{s.WriteByte(1);throw new Exception("write succeeded");}catch(NotSupportedException){}});
Test("source_integrity_all_fixtures",()=>{foreach(var pair in Fixtures.Corpus()){var path=Path.Combine(directory,pair.Key);Engine().Run(path);Assert(SHA256.HashData(File.ReadAllBytes(path)).SequenceEqual(SHA256.HashData(pair.Value)),"changed "+pair.Key);}});
Test("registration_no_core_changes",()=>{var e=new ArchiveEngine();e.Register(new TestAdapter());Assert(e.Run(Path.Combine(directory,"unknown.bin")).Format=="test-format","new adapter was not selected");});
Test("real_zip_registered_after_myp_without_core_change",()=>{var e=new ArchiveEngine();e.Register(new MypAdapter());Assert(e.Run(Path.Combine(directory,"normal.zip")).Status=="unknown","MYP recognized ZIP");e.Register(new ZipAdapter());Assert(e.Run(Path.Combine(directory,"normal.zip")).Status=="verified","ZIP registration failed");});
foreach(var hs in new[]{0,135,136,137})Test("metadata_size_"+hs,()=>{var p=Path.Combine(directory,"metadata-"+hs+".myp");File.WriteAllBytes(p,Fixtures.Myp(headerSize:hs));Assert(Engine().Run(p).Status=="verified","metadata synthetic preservation");});
Test("bounded_mutations_no_unhandled_or_source_write",()=>{var random=new Random(1701);foreach(var basis in new[]{Fixtures.Myp(true),Fixtures.Zip()})for(int k=0;k<120;k++){var b=basis.ToArray();int offset=random.Next(b.Length);b[offset]^=(byte)(1<<random.Next(8));var p=Path.Combine(directory,"mutation.tmp");File.WriteAllBytes(p,b);var r=Engine().Run(p,limits:new(MaxInputBytes:1048576,MaxReadBytes:4194304,MaxEntries:128,MaxTables:32,MaxEntryBytes:1048576,MaxTotalBytes:2097152));Assert(new[]{"verified","observed","unknown","unsupported","invalid","limit"}.Contains(r.Status),"unexpected status");Assert(File.ReadAllBytes(p).SequenceEqual(b),"mutation wrote source");}File.Delete(Path.Combine(directory,"mutation.tmp"));});
P3Tests.Run(directory,(id,body)=>Test(id,body),Skip);
P31Tests.Run(directory,(id,body)=>Test(id,body),Skip);
var result=new{suite="P2 managed functional/security tests",environment=Environment.OSVersion.ToString(),runtime=System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,runtime_version=Environment.Version.ToString(),process_architecture=System.Runtime.InteropServices.RuntimeInformation.ProcessArchitecture.ToString(),passed=outcomes.Count-failed-skipped,failed,skipped,tests=outcomes};Console.WriteLine(JsonSerializer.Serialize(result,new JsonSerializerOptions{WriteIndented=true}));return failed==0?0:1;
sealed class TestAdapter:IFormatAdapter{
 public string Id=>"test-format";public Capabilities Capabilities=>new(true,true,false,false,"Architecture test adapter only",["payload","write"]);
 public Probe Probe(SafeInput input)=>new(Id,"recognized",1,"Test-only injected registry adapter");public ReadResult Read(SafeInput i,bool v,string m)=>new([],[],"observed");
}
