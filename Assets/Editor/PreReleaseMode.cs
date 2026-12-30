using UnityEditor;
using UnityEngine;
public static class PreReleaseMode {
    const string Symbol="SL_PRERELEASE";
    public static void Enable(){Set(true);}
    public static void Disable(){Set(false);}
    [MenuItem("Slendytubbies/Pre-release/Enable controller cursor")]
    static void EnableMenu(){Enable();}
    [MenuItem("Slendytubbies/Pre-release/Disable controller cursor")]
    static void DisableMenu(){Disable();}
    static void EnsureAxes(){
        var assets=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/InputManager.asset");
        if(assets.Length==0)throw new System.Exception("InputManager no disponible");
        var settings=new SerializedObject(assets[0]);
        var axes=settings.FindProperty("m_Axes");
        if(axes==null)throw new System.Exception("m_Axes no disponible");
        string[] names={"PadLookX","PadLookY","PadDpadX","PadDpadY"};
        int[] numbers={3,4,5,6};
        for(int n=0;n<names.Length;n++){
            bool found=false;
            for(int i=0;i<axes.arraySize;i++)
                if(axes.GetArrayElementAtIndex(i).FindPropertyRelative("m_Name").stringValue==names[n])found=true;
            if(found)continue;
            int index=axes.arraySize;
            axes.InsertArrayElementAtIndex(index);
            var axis=axes.GetArrayElementAtIndex(index);
            axis.FindPropertyRelative("m_Name").stringValue=names[n];
            foreach(string field in new[]{"descriptiveName","descriptiveNegativeName","negativeButton","positiveButton","altNegativeButton","altPositiveButton"})
                axis.FindPropertyRelative(field).stringValue="";
            axis.FindPropertyRelative("gravity").floatValue=0;
            axis.FindPropertyRelative("dead").floatValue=.01f;
            axis.FindPropertyRelative("sensitivity").floatValue=1;
            axis.FindPropertyRelative("snap").boolValue=false;
            axis.FindPropertyRelative("invert").boolValue=n==1;
            axis.FindPropertyRelative("type").intValue=2;
            axis.FindPropertyRelative("axis").intValue=numbers[n];
            axis.FindPropertyRelative("joyNum").intValue=1;
        }
        settings.ApplyModifiedProperties();
    }
    static void Set(bool enabled){
        if(enabled)EnsureAxes();
        foreach(var group in new[]{BuildTargetGroup.Standalone,BuildTargetGroup.PS3}){
            string current=PlayerSettings.GetScriptingDefineSymbolsForGroup(group);
            var symbols=new System.Collections.Generic.List<string>(current.Split(';'));
            symbols.RemoveAll(x=>x==Symbol||string.IsNullOrEmpty(x));
            if(enabled)symbols.Add(Symbol);
            PlayerSettings.SetScriptingDefineSymbolsForGroup(group,string.Join(";",symbols.ToArray()));
        }
        AssetDatabase.SaveAssets();
        Debug.Log("Pre-release controller cursor: "+enabled);
    }
}
