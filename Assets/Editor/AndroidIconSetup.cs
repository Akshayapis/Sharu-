#if UNITY_ANDROID
using UnityEditor.Android;
#endif
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

/// <summary>Applies the original Royal Sheru artwork to Android launcher icon slots.</summary>
public static class AndroidIconSetup
{
    private const string SourcePath = "Assets/Resources/UI/RoyalSheruIcon.png";
    private const string Folder = "Assets/Art/AndroidIcons";

    public static void Configure()
    {
#if UNITY_ANDROID
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
        {
            Debug.Log("Royal Sheru Android icons are configured when the Android build target is active.");
            return;
        }

        Texture2D source = LoadSource();
        if (source == null)
        {
            Debug.LogWarning("Royal Sheru icon is missing or could not be read; using Unity's default Android icon.");
            return;
        }

        EnsureFolder();
        NamedBuildTarget android = NamedBuildTarget.Android;
        ConfigureAdaptive(android, source);
        ConfigureLegacy(android, source);
        AssetDatabase.SaveAssets();
        Debug.Log("Royal Sheru Android legacy and adaptive icons configured.");
#else
        Debug.Log("Royal Sheru Android icon setup is available in an Android editor target.");
#endif
    }

#if UNITY_ANDROID
    private static void ConfigureAdaptive(NamedBuildTarget android, Texture2D source)
    {
        PlatformIconKind kind = AndroidPlatformIconKind.Adaptive;
        PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(android, kind);
        if (slots == null || slots.Length == 0)
        {
            Debug.LogWarning("Unity did not expose Android adaptive icon slots.");
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            PlatformIcon slot = slots[i];
            if (slot == null || slot.maxLayerCount < 2) continue;

            int width = slot.width > 0 ? slot.width : 108;
            int height = slot.height > 0 ? slot.height : width;
            string suffix = width + "x" + height;
            Texture2D background = CreateSolid(Folder + "/adaptive_background_" + suffix + ".png", width, height,
                new Color(0.035f, 0.055f, 0.09f, 1f));
            Texture2D foreground = CreateForeground(source, Folder + "/adaptive_foreground_" + suffix + ".png",
                width, height, false);
            if (background == null || foreground == null) continue;

            // Unity 6.0 requires two layers. Newer slots may also expose an
            // optional monochrome layer, which is generated as a white silhouette.
            int layerCount = Mathf.Max(2, slot.minLayerCount);
            if (slot.maxLayerCount >= 3 && layerCount == 2) layerCount = 3;
            if (layerCount > slot.maxLayerCount) continue;

            Texture2D[] layers = new Texture2D[layerCount];
            layers[0] = background;
            layers[1] = foreground;
            if (layerCount >= 3)
            {
                Texture2D monochrome = CreateForeground(source, Folder + "/adaptive_monochrome_" + suffix + ".png",
                    width, height, true);
                if (monochrome == null) continue;
                for (int layer = 2; layer < layers.Length; layer++) layers[layer] = monochrome;
            }
            slot.SetTextures(layers);
        }
        PlayerSettings.SetPlatformIcons(android, kind, slots);
    }

    private static void ConfigureLegacy(NamedBuildTarget android, Texture2D source)
    {
        PlatformIconKind kind = AndroidPlatformIconKind.Legacy;
        PlatformIcon[] slots = PlayerSettings.GetPlatformIcons(android, kind);
        if (slots == null || slots.Length == 0)
        {
            Debug.LogWarning("Unity did not expose Android legacy icon slots.");
            return;
        }

        for (int i = 0; i < slots.Length; i++)
        {
            PlatformIcon slot = slots[i];
            if (slot == null || slot.maxLayerCount < 1) continue;

            int width = slot.width > 0 ? slot.width : 48;
            int height = slot.height > 0 ? slot.height : width;
            Texture2D resized = Resize(source, width, height);
            if (resized == null) continue;
            Texture2D icon = SaveTexture(resized, Folder + "/legacy_" + width + "x" + height + ".png");
            if (icon == null) continue;

            int layerCount = Mathf.Max(1, slot.minLayerCount);
            if (layerCount > slot.maxLayerCount) layerCount = slot.maxLayerCount;
            Texture2D[] layers = new Texture2D[layerCount];
            for (int layer = 0; layer < layers.Length; layer++) layers[layer] = icon;
            slot.SetTextures(layers);
        }
        PlayerSettings.SetPlatformIcons(android, kind, slots);
    }
#endif

    private static Texture2D LoadSource()
    {
        Texture2D source = AssetDatabase.LoadAssetAtPath<Texture2D>(SourcePath);
        if (source == null) return null;
        EnsureReadable();
        return AssetDatabase.LoadAssetAtPath<Texture2D>(SourcePath);
    }

    private static void EnsureReadable()
    {
        TextureImporter importer = AssetImporter.GetAtPath(SourcePath) as TextureImporter;
        if (importer == null || importer.isReadable) return;
        importer.isReadable = true;
        importer.mipmapEnabled = false;
        importer.textureType = TextureImporterType.Default;
        importer.SaveAndReimport();
    }

    private static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(Folder)) AssetDatabase.CreateFolder("Assets/Art", "AndroidIcons");
    }

    private static Texture2D CreateSolid(string path, int width, int height, Color color)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
        texture.SetPixels(pixels);
        texture.Apply();
        return SaveTexture(texture, path);
    }

    private static Texture2D CreateForeground(Texture2D source, string path, int width, int height, bool monochrome)
    {
        if (source == null || source.width <= 0 || source.height <= 0 || width <= 0 || height <= 0) return null;
        Color32[] sourcePixels = source.GetPixels32();
        if (sourcePixels == null || sourcePixels.Length != source.width * source.height) return null;

        int visibleWidth = Mathf.Max(1, Mathf.RoundToInt(width * 2f / 3f));
        int visibleHeight = Mathf.Max(1, Mathf.RoundToInt(height * 2f / 3f));
        int offsetX = (width - visibleWidth) / 2;
        int offsetY = (height - visibleHeight) / 2;
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * width + x;
                if (x >= offsetX && x < offsetX + visibleWidth && y >= offsetY && y < offsetY + visibleHeight)
                {
                    int sx = Mathf.Clamp((x - offsetX) * source.width / visibleWidth, 0, source.width - 1);
                    int sy = Mathf.Clamp((y - offsetY) * source.height / visibleHeight, 0, source.height - 1);
                    Color32 pixel = sourcePixels[sy * source.width + sx];
                    pixels[index] = monochrome
                        ? new Color(1f, 1f, 1f, pixel.a / 255f)
                        : pixel;
                }
                else pixels[index] = Color.clear;
            }
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return SaveTexture(texture, path);
    }

    private static Texture2D Resize(Texture2D source, int width, int height)
    {
        if (source == null || source.width <= 0 || source.height <= 0 || width <= 0 || height <= 0) return null;
        Color32[] sourcePixels = source.GetPixels32();
        if (sourcePixels == null || sourcePixels.Length != source.width * source.height) return null;
        Texture2D result = new Texture2D(width, height, TextureFormat.RGBA32, false);
        Color[] pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int sx = Mathf.Clamp(x * source.width / width, 0, source.width - 1);
                int sy = Mathf.Clamp(y * source.height / height, 0, source.height - 1);
                pixels[y * width + x] = sourcePixels[sy * source.width + sx];
            }
        }
        result.SetPixels(pixels);
        result.Apply();
        return result;
    }

    private static Texture2D SaveTexture(Texture2D texture, string path)
    {
        try
        {
            byte[] png = texture.EncodeToPNG();
            if (png == null || png.Length == 0) return null;
            string projectRoot = Directory.GetParent(Application.dataPath).FullName;
            string absolutePath = Path.GetFullPath(Path.Combine(projectRoot, path));
            Directory.CreateDirectory(Path.GetDirectoryName(absolutePath));
            File.WriteAllBytes(absolutePath, png);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
        catch (Exception exception)
        {
            Debug.LogWarning("Could not import Royal Sheru icon texture " + path + ": " + exception.Message);
            return null;
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(texture);
        }
    }
}
