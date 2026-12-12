using Dustbound;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[CustomEditor(typeof(DustGame))]
public class DustInspector : Editor
{
    [MenuItem("Dustbound/Open driving scene")]
    static void Open()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            return;
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;
        EditorSceneManager.OpenScene(DustBuild.Scene);
        SelectGame();
    }

    [MenuItem("Dustbound/Select game")]
    public static void SelectGame()
    {
        var game = Object.FindAnyObjectByType<DustGame>();
        if (game)
            Selection.activeGameObject = game.gameObject;
    }

    [MenuItem("Dustbound/Tune cars and surfaces")]
    static void Tune()
    {
        Selection.activeObject = AssetDatabase.LoadAssetAtPath<RallyTuning>(
            "Assets/Dustbound/Resources/Handling.asset"
        );
        EditorGUIUtility.PingObject(Selection.activeObject);
    }

    public override void OnInspectorGUI()
    {
        var game = (DustGame)target;
        var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Dustbound/Brand/Club-64.png");
        using (new EditorGUILayout.HorizontalScope())
        {
            GUILayout.Label(icon, GUILayout.Width(52), GUILayout.Height(52));
            using (new EditorGUILayout.VerticalScope())
            {
                EditorGUILayout.Space(9);
                EditorGUILayout.LabelField("DUSTBOUND", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Arcade rally   /   Copper Kite", EditorStyles.miniLabel);
            }
        }
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            var photo = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Dustbound/Editor/Drive.jpg");
            if (photo)
            {
                EditorGUILayout.Space(6);
                var rect = GUILayoutUtility.GetAspectRect(16f / 9f, GUILayout.ExpandWidth(true));
                GUI.DrawTexture(rect, photo, ScaleMode.ScaleToFit);
            }
        }
        EditorGUILayout.Space(6);
        EditorGUILayout.HelpBox(
            "The route, cars and menus are built when you enter Play mode. Editor driving sessions use a separate profile.",
            MessageType.Info
        );
        serializedObject.Update();
        EditorGUILayout.PropertyField(serializedObject.FindProperty("handling"));
        EditorGUILayout.PropertyField(serializedObject.FindProperty("ui"));
        serializedObject.ApplyModifiedProperties();
        EditorGUILayout.Space(6);
        if (!EditorApplication.isPlayingOrWillChangePlaymode)
        {
            if (GUILayout.Button("Play DUSTBOUND", GUILayout.Height(32)))
                EditorApplication.isPlaying = true;
        }
        else if (game.career != null)
        {
            EditorGUILayout.LabelField("View", game.page.ToString());
            EditorGUILayout.LabelField("Route", game.plan.seed + "   /   " + game.plan.profile);
            if (game.car)
            {
                EditorGUILayout.LabelField("Car", game.machine.name);
                EditorGUILayout.LabelField("Speed", (game.car.speed * 3.6f).ToString("F0") + " km/h");
                EditorGUILayout.LabelField("Stage position", game.loc.distance.ToString("F0") + " m");
                for (int i = 0; i < 4; i++)
                {
                    var wheel = game.car.wheels[i];
                    EditorGUILayout.LabelField(
                        i == 0 ? "Front left"
                            : i == 1 ? "Front right"
                            : i == 2 ? "Rear left"
                            : "Rear right",
                        wheel.grounded ? wheel.surface + "   /   slip " + wheel.slip.ToString("F2") : "In air"
                    );
                }
            }
        }
        if (GUILayout.Button("Tune cars and surfaces"))
            Tune();
        EditorGUILayout.Space(4);
        EditorGUILayout.LabelField("WASD    Drive      Space    Handbrake", EditorStyles.miniLabel);
        EditorGUILayout.LabelField("C    Camera      R    Recover      P    Photo", EditorStyles.miniLabel);
    }

    public override bool RequiresConstantRepaint() => Application.isPlaying;
}
