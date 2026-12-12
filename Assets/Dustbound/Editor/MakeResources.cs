using Dustbound;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

public static class MakeResources
{
    static float Noise(float x, float y, int tiles, int seed)
    {
        float a = x * tiles,
            b = y * tiles;
        int u = FloorToInt(a),
            v = FloorToInt(b);
        float at(int i, int j) =>
            (Itinerary.Mash((uint)((i % tiles) * 19349 + (j % tiles) * 71513 + seed)) & 65535) / 65535f;
        float h = SmoothStep(0, 1, a - u),
            k = SmoothStep(0, 1, b - v);
        return Lerp(Lerp(at(u, v), at(u + 1, v), h), Lerp(at(u, v + 1), at(u + 1, v + 1), h), k);
    }

    [MenuItem("Dustbound/Bake texture atlas")]
    public static void Bake()
    {
        const string file = "Assets/Dustbound/Resources/Grain.asset";
        const int n = 512;
        var tex = AssetDatabase.LoadAssetAtPath<Texture2D>(file);
        bool create = !tex;
        if (create)
            tex = new Texture2D(n, n, TextureFormat.RGBA32, true, true);
        tex.wrapMode = TextureWrapMode.Repeat;
        tex.filterMode = FilterMode.Trilinear;
        tex.anisoLevel = 4;
        var dice = new Dice(716);
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            float u = (float)x / n,
                v = (float)y / n;
            float cloud =
                Noise(u, v, 6, 18) * .54f
                + Noise(u, v, 13, 35) * .27f
                + Noise(u, v, 27, 90) * .14f
                + Noise(u, v, 50, 157) * .05f;
            float gravel = Noise(u, v, 134, 25) * .46f + dice.Next() * .54f;
            float patch = Noise(u, v, 24, 189) * .5f + Noise(u, v, 54, 372) * .28f + Noise(u, v, 8, 521) * .22f;
            pixels[y * n + x] = new Color(gravel, patch, cloud);
        }
        tex.SetPixels32(pixels);
        tex.Apply();
        if (create)
            AssetDatabase.CreateAsset(tex, file);
        EditorUtility.SetDirty(tex);
        AssetDatabase.SaveAssets();
    }
}
