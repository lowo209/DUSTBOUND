using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using static Dustbound.Ink;
using static UnityEngine.Mathf;

// Screen-printed three-colour club insignia. Baked once at each native shell size.
public static class Brand
{
    const string Dir = "Assets/Dustbound/Brand";

    static Color Sample(float x, float y)
    {
        float s = Max(0, Abs(x - .50f) - .316f),
            t = Max(0, Abs(y - .50f) - .316f);
        if (s * s + t * t > .155f * .155f)
            return Color.clear;
        var background = Color.Lerp(Hex(0x0d1b25), Hex(0x245352), y);
        float px = x - (y - .5f) * .40f;
        if (y < .28f - .19f * Abs(x - .55f))
            background = Hex(0x132732);
        if (y < .17f - .16f * Abs(x - .3f))
            background = Hex(0x0a161e);
        if (y < .76f && y > .225f && px > .213f && px < .79f)
        {
            float u = (px - .213f) / .204f;
            float f = u - Floor(u);
            if (f <= .78f)
            {
                var ink =
                    u < 1 ? signal
                    : u < 2 ? Hex(0xffba39)
                    : cream;
                if (y < .357f + .11f * px)
                    return ink * .86f + new Color(0, 0, 0, .14f);
                return ink;
            }
        }
        return background;
    }

    static Texture2D Make(int n)
    {
        int quality = n >= 512 ? 2 : 4;
        var image = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var pixels = new Color32[n * n];
        for (int y = 0; y < n; y++)
        for (int x = 0; x < n; x++)
        {
            Color sum = Color.clear;
            for (int j = 0; j < quality; j++)
            for (int i = 0; i < quality; i++)
                sum += Sample((x + (i + .5f) / quality) / n, (y + (j + .5f) / quality) / n);
            if (sum.a > 0)
            {
                float alpha = sum.a / (quality * quality);
                sum /= sum.a;
                sum.a = alpha;
            }
            pixels[y * n + x] = sum;
        }
        image.SetPixels32(pixels);
        image.Apply();
        string file = Dir + "/Club-" + n + ".png";
        File.WriteAllBytes(file, image.EncodeToPNG());
        Object.DestroyImmediate(image);
        AssetDatabase.ImportAsset(file, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(file);
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.npotScale = TextureImporterNPOTScale.None;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(file);
    }

    [MenuItem("Dustbound/Bake club icons")]
    public static void Bake()
    {
        if (!AssetDatabase.IsValidFolder(Dir))
            AssetDatabase.CreateFolder("Assets/Dustbound", "Brand");
        var target = NamedBuildTarget.Standalone;
        var sizes = PlayerSettings.GetIconSizes(target, IconKind.Application);
        var textures = System.Array.ConvertAll(sizes, Make);
        PlayerSettings.SetIcons(target, textures, IconKind.Application);
        PlayerSettings.SetIcons(
            NamedBuildTarget.Unknown,
            new[] { AssetDatabase.LoadAssetAtPath<Texture2D>(Dir + "/Club-128.png") },
            IconKind.Application
        );
        AssetDatabase.SaveAssets();
    }
}
