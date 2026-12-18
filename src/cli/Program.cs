// SPDX-License-Identifier: GPL-2.0-only
using System.Text.Json;
using System.Text.Json.Serialization;
using EasyMyp.Universal;
using EasyMyp.Adapters;
return Cli.Run(args);
public static class Cli {
 public static readonly JsonSerializerOptions Json=new(){PropertyNamingPolicy=JsonNamingPolicy.SnakeCaseLower,WriteIndented=true,Converters={new JsonStringEnumConverter()}};
 public static string Display(string? text)=>string.Concat((text??"").Select(c=>char.IsControl(c)||char.GetUnicodeCategory(c)==System.Globalization.UnicodeCategory.Format?"\\u"+((int)c).ToString("X4"):c.ToString()));
 public static int Run(string[] args){
  string op=args.FirstOrDefault()??"",path=args.Length>1?args[1]:"",mode="strict";bool json=false;string? output=null;var limits=OperationBudgets.For(op);string? extractDir=null;var entryIds=new List<string>();bool planOnly=false;Response response;
  using var cts=new CancellationTokenSource();ConsoleCancelEventHandler handler=(_,e)=>{e.Cancel=true;cts.Cancel();};Console.CancelKeyPress+=handler;
  try{
   for(int i=2;i<args.Length;i++){string flag=args[i];if(flag=="--json"){json=true;continue;}if(flag=="--plan"){planOnly=true;continue;}if(i+1>=args.Length)throw new ArchiveFault("usage","Option requires a value");string value=args[++i];switch(flag){
    case "--directory":extractDir=value;break;case "--entry":entryIds.Add(value);break;
    case "--max-memory-bytes":limits=limits with{MaxMemoryBytes=long.Parse(value)};break;
    case "--mode":mode=value;break;case "--output":output=value;break;
    case "--max-input-bytes":limits=limits with{MaxInputBytes=long.Parse(value)};break;
    case "--max-read-bytes":limits=limits with{MaxReadBytes=long.Parse(value)};break;
    case "--max-entry-bytes":limits=limits with{MaxEntryBytes=long.Parse(value)};break;
    case "--max-total-bytes":limits=limits with{MaxTotalBytes=long.Parse(value)};break;
    case "--max-entries":limits=limits with{MaxEntries=int.Parse(value)};break;
    case "--max-tables":limits=limits with{MaxTables=int.Parse(value)};break;
    case "--max-ratio":limits=limits with{MaxRatio=double.Parse(value,System.Globalization.CultureInfo.InvariantCulture)};break;
    case "--timeout-ms":limits=limits with{TimeoutMs=int.Parse(value)};break;
    default:throw new ArchiveFault("usage","Unknown option: "+flag);
   }}
   if(args.Length<2)throw new ArchiveFault("usage","Usage: probe|list|verify|extract INPUT [--json] [--output NEWFILE] [--mode strict|compatibility]");
   limits.Validate();if(output!=null){string dest=Path.GetFullPath(output),source=Path.GetFullPath(path);if(string.Equals(dest,source,OperatingSystem.IsWindows()?StringComparison.OrdinalIgnoreCase:StringComparison.Ordinal)||File.Exists(dest)||Directory.Exists(dest))throw new ArchiveFault("usage","Output collision: output must be a new file distinct from input");}
   var engine=BuiltInCatalog.Create();response=engine.Run(path,op,mode,limits,cts.Token,extractDir,entryIds.Count==0?null:entryIds.ToArray(),planOnly);
  }catch(Exception e) when(e is ArchiveFault or FormatException or OverflowException or ArgumentException){var code=e is ArchiveFault af?af.Code:"usage";limits=new Limits();response=new("2.0.0","0.3.0-rc.4",op,null,code,null,[],[],[new(code,e.Message)],null,limits);}
  finally{Console.CancelKeyPress-=handler;}
  string text=json?JsonSerializer.Serialize(response,Json):$"{response.Operation}: {response.Status} [{response.Format??"unknown"}] entries={response.Entries.Count}"+Environment.NewLine+string.Join(Environment.NewLine,response.Entries.Select(x=>$"{x.Id} {Display(x.Name)} stored={x.StoredSize} size={x.Size}"));
  if(!json&&response.Extraction!=null)text+=Environment.NewLine+"Output: "+response.Extraction.OutputDirectory+Environment.NewLine+string.Join(Environment.NewLine,response.Extraction.Items.Select(i=>$"{i.EntryId} -> {i.OutputName}: {i.Status} {Display(i.Reason)}"));
  foreach(var d in response.Diagnostics)Console.Error.WriteLine($"{d.Severity}: {d.Code}: {Display(d.Message)}");
  if(output!=null){try{using var file=new FileStream(output,FileMode.CreateNew,FileAccess.Write,FileShare.None);using var writer=new StreamWriter(file);writer.Write(text);}catch(Exception e)when(e is IOException or UnauthorizedAccessException or ArgumentException){Console.Error.WriteLine("Output not written: "+e.Message);Console.WriteLine(text);return 9;}}
  else Console.WriteLine(text);return ExitCodes.For(response.Status);
 }
}
