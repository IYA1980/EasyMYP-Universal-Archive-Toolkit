// SPDX-License-Identifier: GPL-2.0-only
// New P2 implementation; no quarantined source copied.
namespace EasyMyp.Universal;
public sealed record Limits(long MaxInputBytes=1L<<30, long MaxReadBytes=4L<<30, int MaxEntries=100000, int MaxTables=10000, long MaxEntryBytes=64L<<20, long MaxTotalBytes=256L<<20, double MaxRatio=200, int TimeoutMs=30000, long MaxMemoryBytes=256L<<20) {
 public void Validate(){if(MaxInputBytes<1||MaxReadBytes<1||MaxEntries<1||MaxTables<1||MaxEntryBytes<1||MaxTotalBytes<1||!double.IsFinite(MaxRatio)||MaxRatio<1||TimeoutMs<1||MaxMemoryBytes<1048576)throw new ArchiveFault("usage","Limits must be positive and finite");}
}
public sealed record Diagnostic(string Code,string Message,string Severity="error",string? EntryId=null);
public sealed record Entry(string Id,string? Name,long StoredSize,long Size,Dictionary<string,object?> Metadata);
public sealed record Probe(string Adapter,string State,int Confidence,string Reason);
public sealed record Capabilities(bool List,bool Structure,bool Payload,bool Write,string Scope,string[] Unsupported,bool Extract=false);
public sealed record ReadResult(List<Entry> Entries,List<Diagnostic> Diagnostics,string Status="observed");
public sealed record SourceInfo(long Length,string? Sha256,bool? Unchanged);
public sealed record Response(string SchemaVersion,string ToolVersion,string Operation,string? Format,string Status,SourceInfo? Source,List<Probe> Probes,List<Entry> Entries,List<Diagnostic> Diagnostics,Capabilities? Capabilities,Limits Limits,ExtractionReport? Extraction=null);
public interface IFormatAdapter {
 string Id {get;}
 string ContractVersion => "1.0";
 Capabilities Capabilities {get;}
 Probe Probe(SafeInput input);
 ReadResult Read(SafeInput input,bool verify,string mode);
 string Decode(SafeInput input,Entry entry,string mode,Stream? destination=null)=>throw new ArchiveFault("unsupported","Adapter has no extraction decoder");
}
public sealed class ArchiveFault(string code,string message):Exception(message){public string Code {get;}=code;}
public static class ExitCodes {
 public static int For(string status)=>status switch {"observed" or "verified"=>0,"usage"=>2,"unknown"=>3,"unsupported"=>4,"invalid"=>5,"limit"=>6,"cancelled"=>7,"timeout"=>8,"io"=>9,_=>10};
}
public static class Ranges {
 public static long End(ulong start,ulong length,long fileLength){
  if(start>long.MaxValue||length>long.MaxValue||start>(ulong)fileLength||length>(ulong)fileLength-start)throw new ArchiveFault("invalid","Range outside archive or integer overflow");
  return checked((long)start+(long)length);
 }
 public static void Disjoint(List<(long Start,long End)> ranges){
  ranges.Sort((a,b)=>a.Start.CompareTo(b.Start));long end=0;
  foreach(var r in ranges){if(r.Start<end)throw new ArchiveFault("invalid","Overlapping structures or payload ranges");end=Math.Max(end,r.End);}
 }
}

public sealed record ExtractionItem(string EntryId,string? OriginalName,string OutputName,long ExpectedSize,string Status,string? Sha256=null,string? Reason=null);
public sealed record ExtractionReport(bool PlanOnly,string OutputDirectory,List<ExtractionItem> Items);
public static class OperationBudgets {public static Limits For(string operation)=>operation switch{
 "probe"=>new(MaxReadBytes:1L<<20,MaxEntries:1,TimeoutMs:5000),
 "list"=>new(MaxReadBytes:512L<<20,MaxTotalBytes:8L<<30),
 "extract"=>new(MaxInputBytes:8L<<30,MaxReadBytes:32L<<30,MaxEntryBytes:512L<<20,MaxTotalBytes:4L<<30,TimeoutMs:120000),
 _=>new()};}
