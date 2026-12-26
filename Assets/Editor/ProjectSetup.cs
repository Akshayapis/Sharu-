using UnityEditor;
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

    private static void ConfigureProject()
    {
        UniversalRenderPipelineAsset pipeline = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(PipelinePath);
        if (pipeline == null)
        {
            pipeline = UniversalRenderPipelineAsset.Create();
            pipeline.LoadBuiltinRendererData();
            pipeline.name = "Royal Sheru URP";
            pipeline.renderScale = 0.8f;
            AssetDatabase.CreateAsset(pipeline, PipelinePath);
        }
        GraphicsSettings.renderPipelineAsset = pipeline;
        PlayerSettings.companyName = "Royal Sheru Studios";
        PlayerSettings.productName = "Royal Sheru - King of the City";
        PlayerSettings.bundleVersion = "1.0.0";
        PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.royalsheru.kingofthecity");
        PlayerSettings.defaultInterfaceOrientation = ScreenOrientation.LandscapeLeft;
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity", true),
            new EditorBuildSettingsScene("Assets/Scenes/GameWorld.unity", true)
        };
        AssetDatabase.SaveAssets();
        Debug.Log("Royal Sheru project validated: URP, Android identity, landscape orientation and scenes configured.");
    }
}
