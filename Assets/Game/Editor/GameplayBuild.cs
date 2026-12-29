using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;

// Rebuild the authored bootstrap scene only when explicitly requested.
// Windows and Android build the checked-in scene and never replace it.
public static class GameplayBuild
{
    const string Scene="Assets/Game/After the Rain.unity";
    const string Earlier="Assets/InteractionPrototype/Interaction Prototype.unity";
    static readonly string[] scenes={Scene, Earlier};
    static string Output => Environment.GetEnvironmentVariable("MAYAPUR_OUTPUT") ??
        Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","Playtest Revisions"));

    public static void Prepare()
    {
        var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var controller=new GameObject("After the Rain").AddComponent<AfterTheRain>();
        controller.view=new GameObject("Stage camera").AddComponent<Camera>();
        controller.view.tag="MainCamera";
        controller.view.gameObject.AddComponent<AudioListener>();
        controller.view.orthographic=true;
        controller.view.orthographicSize=Stage.H/2;
        controller.view.transform.rotation=Stage.Angle;
        controller.view.transform.position=Stage.Angle*Vector3.back*3400;
        controller.view.farClipPlane=7000;
        controller.surface=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Stage.shader");
        controller.footprint=AssetDatabase.LoadAssetAtPath<Shader>("Assets/Game/Footprint.shader");
        controller.townMap=Plate("town");
        controller.woodland=Plate("forest");
        controller.scenery=AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/World/Mayapur.bytes");
        controller.figures=new[]{"Sheela","Chiku","Baagh","Kumira","Visitor","VisitorFront"}
            .Select(n=>AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/Game/Actors/"+n+".bytes")).ToArray();
        if(controller.figures.Any(f=>!f)||!controller.scenery||!controller.surface||!controller.footprint)
            throw new BuildFailedException("Missing game assets.");
        EditorSceneManager.SaveScene(scene,Scene);
        EditorBuildSettings.scenes=scenes.Select(s=>new EditorBuildSettingsScene(s,true)).ToArray();
        PlayerSettings.productName="Mayapur World - Explore in 3D";
        PlayerSettings.companyName="Ogopogo Studios";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1344;
        PlayerSettings.defaultScreenHeight=756;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.defaultIsNativeResolution=false;
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone,"com.ogopogostudios.mayapurworld.gameplay");
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,"com.ogopogostudios.mayapurworld.gameplay");
        PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
        PlayerSettings.allowedAutorotateToPortrait=false;
        PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
        PlayerSettings.allowedAutorotateToLandscapeLeft=PlayerSettings.allowedAutorotateToLandscapeRight=true;
        AssetDatabase.SaveAssets();
        Debug.Log("Gameplay scene saved. The interaction scene is still available separately.");
    }

    static Texture2D Plate(string name)
    {
        string path="Assets/Game/Art/"+name+".png";
        var importer=(TextureImporter)AssetImporter.GetAtPath(path);
        importer.sRGBTexture=true;
        importer.npotScale=TextureImporterNPOTScale.None;
        importer.maxTextureSize=2048;
        importer.wrapMode=TextureWrapMode.Clamp;
        importer.mipmapEnabled=name=="forest";
        importer.textureCompression=TextureImporterCompression.Uncompressed;
        importer.alphaSource=TextureImporterAlphaSource.None;
        importer.isReadable=false;
        importer.SaveAndReimport();
        var result=AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        if(!result || result.width!=1672 || result.height!=941)
            throw new BuildFailedException("Expected original 1672 x 941 image at "+path);
        return result;
    }

    public static void FirstBuild() { Prepare(); Windows(); }

    [MenuItem("Mayapur/Build Windows playtest")]
    public static void Windows() => Build(BuildTarget.StandaloneWindows64,"Windows/Mayapur World.exe");

    [MenuItem("Mayapur/Build Android playtest")]
    public static void Android()
    {
        EditorUserBuildSettings.buildAppBundle=false;
        PlayerSettings.Android.minSdkVersion=AndroidSdkVersions.AndroidApiLevel26;
        PlayerSettings.Android.targetSdkVersion=AndroidSdkVersions.AndroidApiLevelAuto;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android,ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
        Build(BuildTarget.Android,"Mayapur-Explore-3D.apk");
    }

    static void Build(BuildTarget platform,string path)
    {
        string file=Path.Combine(Output,path);
        Directory.CreateDirectory(Path.GetDirectoryName(file));
        var report=BuildPipeline.BuildPlayer(scenes,file,platform,BuildOptions.None);
        if(report.summary.result!=BuildResult.Succeeded)
            throw new BuildFailedException("Mayapur build did not finish. "+report.summary.result);
        Debug.Log("MAYAPUR READY "+file+" "+report.summary.totalSize+" bytes");
    }
}
