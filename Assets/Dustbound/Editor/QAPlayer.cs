using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
public static class QAPlayer
{
    public static void Queue() {
        EditorApplication.delayCall+=Build;
    }
    static void Build() {
        var path=Path.GetFullPath("../../work/qa/Dustbound.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{
            scenes=new[]{DustBuild.Scene},locationPathName=path,target=BuildTarget.StandaloneWindows64,
            extraScriptingDefines=new[]{"DUSTBOUND_QA"},options=BuildOptions.None});
        File.WriteAllText(Path.GetFullPath("../../work/qa/report.txt"),report.summary.result+" "+report.summary.totalErrors+" "+report.summary.totalWarnings+" "+report.summary.totalTime);
    }
}
