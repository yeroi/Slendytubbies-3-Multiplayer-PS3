using UnityEditor;
using UnityEngine;
using System.IO;
using System.Linq;
public static class PreReleaseExport {
    public static void PS3(){
#if !SL_PRERELEASE
        throw new System.Exception("Enable the pre-release controller cursor and restart Unity first.");
#else
        if(EditorUserBuildSettings.activeBuildTarget!=BuildTarget.PS3)
            throw new System.Exception("Select PS3 before exporting.");
        var scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray();
        if(scenes.Length==0||!scenes.All(File.Exists))throw new System.Exception("Check enabled scenes.");
        var output=System.Environment.GetEnvironmentVariable("SL_PRERELEASE_OUTPUT");
        if(string.IsNullOrEmpty(output))throw new System.Exception("Set SL_PRERELEASE_OUTPUT to an absolute output path.");
        var settings=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
        var dlc=settings.FindProperty("ps3DLCConfigPath");
        if(dlc!=null){dlc.stringValue="DLCconfig.txt";settings.ApplyModifiedProperties();}
        EditorUserBuildSettings.sceBuildSubtarget=SCEBuildSubtarget.HddTitle;
        EditorUserBuildSettings.development=false;
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string error=BuildPipeline.BuildPlayer(scenes,output,BuildTarget.PS3,BuildOptions.None);
        if(!string.IsNullOrEmpty(error))throw new System.Exception(error);
        Debug.Log("PRE-RELEASE BUILD PASS "+output);
#endif
    }
}
