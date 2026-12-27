using UnityEditor;
using UnityEngine;

// Unity 5.4.0b3's PS3 compiler rejects the fog interpolator in all six
// built-in terrain splat shaders. Keep the terrain, detail data and materials.
// Only the PS3 target needs to omit the incompatible shader variants.
[InitializeOnLoad]
public static class SL1TerrainBuild
{
    static SL1TerrainBuild()
    {
        EditorApplication.delayCall += ApplyTarget;
        EditorUserBuildSettings.activeBuildTargetChanged += ApplyTarget;
    }

    [MenuItem("Tools/SL1/Configurar shaders para la plataforma activa")]
    public static void ApplyTarget()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var graphics=AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset");
        if (graphics.Length==0) return;
        var so=new SerializedObject(graphics[0]);
        bool ps3=EditorUserBuildSettings.activeBuildTarget==BuildTarget.PS3;
        var mode=so.FindProperty("m_FogStripping");
        if (mode==null) return;
        var linear=so.FindProperty("m_FogKeepLinear");
        var exp=so.FindProperty("m_FogKeepExp");
        var exp2=so.FindProperty("m_FogKeepExp2");
        if (linear==null || exp==null || exp2==null) return;
        // Restore automatic selection only from our own PS3 preset.
        if (!ps3 && (mode.intValue!=1 || linear.boolValue || exp.boolValue || exp2.boolValue)) return;
        mode.intValue=ps3?1:0;
        linear.boolValue=exp.boolValue=exp2.boolValue=!ps3;
        if (so.ApplyModifiedProperties())
            Debug.Log(ps3?"SL1 PS3: terreno nativo sin variantes de niebla.":"SL1: niebla automatica restaurada.");
    }
}
