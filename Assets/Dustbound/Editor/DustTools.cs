using Dustbound;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class DustTools
{
    public static string Setup()
    {
        var scene = EditorSceneManager.OpenScene(DustBuild.Scene);
        string file = "Assets/Dustbound/Resources/Handling.asset";
        var config = AssetDatabase.LoadAssetAtPath<RallyTuning>(file);
        if (!config)
        {
            config = ScriptableObject.CreateInstance<RallyTuning>();
            AssetDatabase.CreateAsset(config, file);
        }
        var game = Object.FindAnyObjectByType<DustGame>();
        if (!game)
            game = new GameObject("DUSTBOUND").AddComponent<DustGame>();
        game.handling = config;
        var ui = Object.FindAnyObjectByType<Canvas>();
        if (!ui)
            ui = new GameObject("Rally interface", typeof(RectTransform), typeof(Canvas)).GetComponent<Canvas>();
        ui.renderMode = RenderMode.ScreenSpaceOverlay;
        ui.pixelPerfect = false;
        game.ui = ui;
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        return scene.path
            + " "
            + game.handling.cars.Length
            + " vehicles, "
            + game.handling.surfaces.Length
            + " surfaces";
    }
}
