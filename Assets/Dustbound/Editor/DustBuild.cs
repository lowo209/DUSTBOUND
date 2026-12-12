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
