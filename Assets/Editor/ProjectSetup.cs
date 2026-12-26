using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

/// <summary>Editor-only, repeatable project validation and URP/Android configuration.</summary>
[InitializeOnLoad]
public static class ProjectSetup
{
    private const string PipelinePath = "Assets/Art/RoyalSheruURP.asset";

    static ProjectSetup()
    {
        EditorApplication.delayCall += ConfigureProject;
    }

    [MenuItem("Royal Sheru/Configure Project")]
    private static void ConfigureProject()
    {
        try { ConfigurePipeline(); }
        catch (Exception exception) { Debug.LogWarning("Royal Sheru URP setup was skipped: " + exception.Message); }

        try { ConfigurePlayerSettings(); }
        catch (Exception exception) { Debug.LogWarning("Royal Sheru player settings were not updated: " + exception.Message); }

        if (EditorUserBuildSettings.activeBuildTarget == BuildTarget.Android)
        {
            try { AndroidIconSetup.Configure(); }
            catch (Exception exception) { Debug.LogWarning("Android icon setup was skipped: " + exception.Message); }
        }

        try { ConfigureScenes(); }
        catch (Exception exception) { Debug.LogWarning("Royal Sheru scene setup was skipped: " + exception.Message); }

        AssetDatabase.SaveAssets();
    }

    private static void ConfigurePipeline()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        bool created = pipeline == null;
        if (created)
        {
            pipeline = UniversalRenderPipelineAsset.Create();
            if (pipeline == null) throw new InvalidOperationException("Unity could not create a Universal Render Pipeline asset.");
            pipeline.name = "Royal Sheru URP";
            pipeline.renderScale = 0.8f;
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }

        // Create() initializes an in-memory renderer. Persist that renderer explicitly;
        // also repair an existing asset whose renderer reference was lost during import.
        bool needsRenderer = created;
        SerializedObject serializedPipeline = new SerializedObject(pipeline);
        SerializedProperty renderers = serializedPipeline.FindProperty("m_RendererDataList");
        if (renderers == null || renderers.arraySize == 0 || renderers.GetArrayElementAtIndex(0).objectReferenceValue == null)
            needsRenderer = true;
        if (needsRenderer) pipeline.LoadBuiltinRendererData();

        GraphicsSettings.defaultRenderPipeline = pipeline;
        ConfigureQualityPipelines(pipeline);
        EditorUtility.SetDirty(pipeline);
    }

    private static void ConfigureQualityPipelines(UniversalRenderPipelineAsset pipeline)
    {
        SerializedObject quality = new SerializedObject(QualitySettings.GetQualitySettings());
        SerializedProperty levels = quality.FindProperty("m_QualitySettings");
        if (levels == null || !levels.isArray) return;
        for (int i = 0; i < levels.arraySize; i++)
        {
            SerializedProperty customPipeline = levels.GetArrayElementAtIndex(i).FindPropertyRelative("customRenderPipeline");
            if (customPipeline != null) customPipeline.objectReferenceValue = pipeline;
        }
        quality.ApplyModifiedProperties();
    }

    private static void ConfigurePlayerSettings()
    {
        PlayerSettings.companyName = "Royal Sheru Studios";
        PlayerSettings.productName = "Royal Sheru - King of the City";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.royalsheru.kingofthecity");
        PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
    }

    private static void ConfigureScenes()
    {
        string[] paths = { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/GameWorld.unity" };
        List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
        foreach (string path in paths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                Debug.LogWarning("Royal Sheru scene is missing: " + path);
                continue;
            }
            scenes.Add(new EditorBuildSettingsScene(path, true));
        }
        EditorBuildSettings.scenes = scenes.ToArray();
    }
}
