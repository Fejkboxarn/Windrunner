using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace Windrunner.Foliage.Editor
{
 public static class FoliageBuildValidation
 {
  public static void BuildWindows()
  {
   var args=Environment.GetCommandLineArgs();int index=Array.IndexOf(args,"-foliageBuildLabel");
   string label=index>=0&&index+1<args.Length?args[index+1]:"FoliageRegions";
   if(!System.Text.RegularExpressions.Regex.IsMatch(label,@"^[a-zA-Z0-9_-]+$"))throw new ArgumentException("Invalid build label");
   string folder="Builds/"+label;
   if(Directory.Exists(folder))throw new InvalidOperationException("Preserve prior builds: choose a fresh output directory in the validation source.");
   Directory.CreateDirectory(folder);
   var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{Array.IndexOf(args,"-zone01Foliage")>=0?Zone01FoliageIntegration.ScenePath:FoliageDemo.ScenePath},locationPathName=folder+"/FoliageRegions.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
   File.WriteAllText("Logs/FoliageRegions/"+label+"-build-summary.txt",report.summary.result+" errors="+report.summary.totalErrors+" warnings="+report.summary.totalWarnings+" seconds="+report.summary.totalTime.TotalSeconds+" bytes="+report.summary.totalSize);
   if(report.summary.result!=BuildResult.Succeeded||report.summary.totalErrors!=0)throw new InvalidOperationException("Disposable foliage Windows build failed.");
  }
 }
}
