// SPDX-License-Identifier: GPL-2.0-only
namespace EasyMyp.Universal;
public sealed class ArchiveEngine {
 readonly List<IFormatAdapter> adapters=[];
 public void Register(IFormatAdapter adapter){if(adapter.ContractVersion!="1.0"||adapters.Any(x=>x.Id==adapter.Id))throw new ArgumentException("Duplicate adapter or unsupported contract");adapters.Add(adapter);}
 public Response Run(string path,string operation="verify",string mode="strict",Limits? limits=null,CancellationToken token=default,string? outputDirectory=null,string[]? selectedEntries=null,bool planOnly=false){
  limits??=OperationBudgets.For(operation);ExtractionReport? extraction=null;var probes=new List<Probe>();IFormatAdapter? selected=null;SourceInfo? source=null;List<Entry> entries=[];List<Diagnostic> diagnostics=[];string status="unknown";
  try{
   if(!new[]{"probe","list","verify","extract"}.Contains(operation)||!new[]{"strict","compatibility"}.Contains(mode))throw new ArchiveFault("usage","Invalid operation or validation mode");
   using var input=new SafeInput(path,limits,token);var before=operation=="probe"?null:input.Hash();source=new(input.Length,before,null);
   foreach(var a in adapters){input.Check();probes.Add(a.Probe(input));}
   var candidates=probes.Where(x=>x.Confidence>0).OrderByDescending(x=>x.Confidence).ToList();
   if(candidates.Count==0)throw new ArchiveFault("unknown","No adapter recognized this input");
   if(candidates.Count>1&&candidates[0].Confidence==candidates[1].Confidence)throw new ArchiveFault("unsupported","Ambiguous format; explicit profile selection requires future support");
   selected=adapters.Single(x=>x.Id==candidates[0].Adapter);
   if(operation=="probe")status="observed";else{var r=selected.Read(input,operation=="verify",mode);entries=r.Entries;diagnostics=r.Diagnostics;status=r.Status;}
   if(operation=="extract"){if(!selected.Capabilities.Extract)throw new ArchiveFault("unsupported","Adapter does not support extraction");if(status=="unsupported")throw new ArchiveFault("unsupported","Cannot extract unsupported archive profile");if(string.IsNullOrWhiteSpace(outputDirectory))throw new ArchiveFault("usage","Explicit extraction output directory is required");var items=Extraction.Plan(entries,selectedEntries);extraction=new(planOnly,Path.GetFullPath(outputDirectory),items);if(!planOnly){using var guard=new WindowsOutputGuard(outputDirectory);for(int i=0;i<items.Count;i++){var item=items[i];try{items[i]=Extraction.Materialize(input,selected,entries.Single(x=>x.Id==item.EntryId),mode,item,guard);}catch(ArchiveFault fault){items[i]=item with{Status="failed",Reason=fault.Message};throw;}catch(Exception fault) when(fault is IOException or UnauthorizedAccessException){items[i]=item with{Status="failed",Reason=fault.Message};throw;}}status="verified";}}
   var after=operation=="probe"?null:input.Hash();source=source with{Unchanged=before==null?null:input.LengthUnchanged&&before==after};if(before!=null&&source.Unchanged!=true)throw new ArchiveFault("invalid","Input changed during read");
  }catch(ArchiveFault e){if(e.Code=="usage")limits=new Limits();status=e.Code;diagnostics.Add(new(e.Code,e.Message));}
  catch(OperationCanceledException){status="cancelled";diagnostics.Add(new(status,"Cancelled"));}
  catch(OverflowException){status="invalid";diagnostics.Add(new(status,"Integer overflow"));}
  catch(InvalidDataException e){status="invalid";diagnostics.Add(new(status,e.Message));}
  catch(NotSupportedException e){status="unsupported";diagnostics.Add(new(status,e.Message));}
  catch(ArgumentException e){status="invalid";diagnostics.Add(new(status,e.Message));}
  catch(Exception e) when(e is IOException or UnauthorizedAccessException){status="io";diagnostics.Add(new(status,e.Message));}
  return new("2.0.0","0.3.0-rc.4",operation,selected?.Id,status,source,probes,entries,diagnostics,selected?.Capabilities,limits,extraction);
 }
}
