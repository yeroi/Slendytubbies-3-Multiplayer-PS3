using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public static class Port3Build {
 static string[] Paths(){return EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray();}
 public static void Check(){
 Debug.Log("ST3 scenes "+Paths().Length);
 foreach(var path in Paths()){
 var scene=EditorSceneManager.OpenScene(path);
 int lost=0;
 foreach(var root in scene.GetRootGameObjects()) foreach(var tr in root.GetComponentsInChildren<Transform>(true))
 foreach(var c in tr.GetComponents<Component>())if(c==null){if(lost<3)Debug.Log("ST3 lost "+tr.name);lost++;}
 foreach(var t in Object.FindObjectsOfType<Terrain>()){
 var data=t.terrainData;
 if(data) Debug.Log("ST3 world "+data.name+" trees "+data.treeInstanceCount+" layers "+data.splatPrototypes.Length+" details "+data.detailPrototypes.Length);
 }
 Debug.Log("ST3 "+path+" roots "+scene.rootCount+" lost "+lost+" cameras "+Camera.allCamerasCount+" renderers "+Object.FindObjectsOfType<Renderer>().Length);
 }
 }
 public static void PS3(){
 PlayerSettings.bundleVersion="1.0.2";
 var so=new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
 so.FindProperty("ps3DLCConfigPath").stringValue="DLCconfig.txt";
 so.ApplyModifiedProperties();AssetDatabase.SaveAssets();
 EditorUserBuildSettings.sceBuildSubtarget=SCEBuildSubtarget.HddTitle;
 EditorUserBuildSettings.development=false;
 SL1TerrainBuild.ApplyTarget();
 Build("ExportDS3/SLTB30001",BuildTarget.PS3);
 }
 public static void PC(){
 PlayerSettings.defaultScreenWidth=1280;PlayerSettings.defaultScreenHeight=720;PlayerSettings.defaultIsFullScreen=false;PlayerSettings.runInBackground=true;
 Build("PCDS3/SL3.exe",BuildTarget.StandaloneWindows64);
 }
 static void Build(string name,BuildTarget target){
 string path=Path.GetFullPath("../"+name);Directory.CreateDirectory(Path.GetDirectoryName(path));
 if(Paths().Length<2)throw new System.Exception("Faltan escenas");
 var result=BuildPipeline.BuildPlayer(Paths(),path,target,BuildOptions.None);
 if(!string.IsNullOrEmpty(result))throw new System.Exception(result);
 Debug.Log("BUILD PASS "+target);
 }
}
