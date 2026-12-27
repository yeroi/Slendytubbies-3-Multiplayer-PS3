using UnityEngine;
using UnityEditor;
using System.IO;
public static class LongAudio {
 public static void Apply(){
  int count=0;
  foreach(string path in AssetDatabase.GetAllAssetPaths()){
   if(!(path.StartsWith("Assets/Resources/")||path.StartsWith("Assets/AudioClip/")))continue;
   if(!path.EndsWith(".ogg")&&!path.EndsWith(".wav"))continue;
   var importer=AssetImporter.GetAtPath(path) as AudioImporter;
   var clip=AssetDatabase.LoadAssetAtPath<AudioClip>(path);
   if(!clip||clip.length<15)continue;
   if(!importer){Debug.LogError("No audio importer for "+path);continue;}
   float secs=clip.length;
   var opt=importer.defaultSampleSettings;
   opt.loadType=secs>=45?AudioClipLoadType.Streaming:AudioClipLoadType.CompressedInMemory;
   opt.compressionFormat=AudioCompressionFormat.Vorbis;
   opt.quality=0.65f;
   importer.defaultSampleSettings=opt;
   importer.preloadAudioData=false;
   importer.SaveAndReimport();
   Debug.Log("AUDIO "+path+" "+secs+" "+AssetDatabase.LoadAssetAtPath<AudioClip>(path).loadType);
   count++;
  }
  Debug.Log("Long audio count "+count);
 }
}
