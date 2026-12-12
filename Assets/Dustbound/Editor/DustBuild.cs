using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEditor.SceneManagement;

public static class DustBuild
{
    public const string Scene = "Assets/Scenes/Dustbound.unity";
    [MenuItem("Dustbound/Build Windows")]
    public static void Windows()
    {
        string file = Path.GetFullPath("../Windows/Dustbound.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
            scenes = new [] { Scene }, target = BuildTarget.StandaloneWindows64,
            locationPathName = file, options = BuildOptions.None
        });
        if (report.summary.result != BuildResult.Succeeded)
            throw new Exception("Windows build: " + report.summary.result);
        Debug.Log($"DUST_BUILD {file} {report.summary.totalTime}, {report.summary.totalSize} bytes");
    }
}
[InitializeOnLoad]
public static class DustBatch
{
    const string Command = "Library/DustCommand.txt";
    const string Reply = "Library/DustResult.txt";
    static double next;
    static DustBatch() {
        if (Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-dustLoop") >= 0)
            EditorApplication.update += Poll;
    }
    static void Poll() {
        if (EditorApplication.timeSinceStartup < next || EditorApplication.isUpdating || EditorApplication.isCompiling) return;
        next = EditorApplication.timeSinceStartup + 0.3;
        if(!File.Exists(Command)) return;
        try {
            var cmd = File.ReadAllText(Command).Trim();
            File.Delete(Command);
            Debug.Log("DUST_COMMAND " + cmd);
            if(cmd=="exit") { EditorApplication.Exit(0); return; }
            if(cmd=="refresh") { AssetDatabase.Refresh(); return; }
            if(cmd=="build") DustBuild.Windows();
            if(cmd=="test" || cmd=="setup") {
                var t=Type.GetType("DustTools, Assembly-CSharp-Editor");
                t.GetMethod(cmd=="test" ? "Test" : "Setup").Invoke(null, null);
            }
            File.WriteAllText(Reply, "done " + cmd + " " + DateTime.Now);
            Debug.Log("DUST_DONE " + cmd);
        } catch(Exception e) { Debug.LogException(e); File.WriteAllText(Reply, e.ToString()); }
    }
    public static void Connect() {
        Debug.Log("DUST_CONNECTED " + Application.unityVersion + " " + Application.dataPath);
    }
}
