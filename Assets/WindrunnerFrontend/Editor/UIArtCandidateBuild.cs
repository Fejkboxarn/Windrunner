using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
namespace Windrunner.Frontend.Editor
{
    /// <summary>Explicit development build; never replaces an existing candidate.</summary>
    public static class UIArtCandidateBuild
    {
        [Serializable] sealed class Evidence
        {
            public string result,path;public int errors,warnings;public double seconds;public string[] warningDetails;
        }
        public static void Build()
        {
            BonusObjectiveIntegration.Validate();
            string label="UIArtwork-"+DateTime.UtcNow.ToString("yyyyMMdd-HHmmss");
            string directory="Builds/"+label;
            if(Directory.Exists(directory))throw new IOException("Candidate already exists.");
            Directory.CreateDirectory(directory);
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=directory+"/Windrunner.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
            var result=new Evidence{result=report.summary.result.ToString(),path=Path.GetFullPath(directory+"/Windrunner.exe"),errors=(int)report.summary.totalErrors,warnings=(int)report.summary.totalWarnings,seconds=report.summary.totalTime.TotalSeconds,warningDetails=report.steps.SelectMany(s=>s.messages).Where(m=>m.type==LogType.Warning).Select(m=>m.content).Distinct().ToArray()};
            Directory.CreateDirectory("Logs/UIArt");File.WriteAllText("Logs/UIArt/"+label+"-build.json",JsonUtility.ToJson(result,true));
            Debug.Log("UI_ART_BUILD "+JsonUtility.ToJson(result));
            if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new InvalidOperationException("UI artwork candidate build failed.");
        }
    }
}
