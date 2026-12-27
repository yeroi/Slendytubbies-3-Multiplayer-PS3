using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEditor;
using UnityEngine;

// These are input files for Unity 5.4's native PS3 exporter.
// The exporter writes PARAM.SFO and also uses the title ID while linking.
public class SL1Xmb : EditorWindow
{
    const string Folder = "Assets/PS3 Submission Package/";
    const string Xml = Folder + "TITLECONFIG.XML";
    const string Icon = Folder + "ICON0.PNG";
    const string Pic = Folder + "BACKGROUND0.PNG";
    const string Music = Folder + "SND0.AT3";
    string game, id, icon, pic, music, message;
    bool useMusic, error;
    Texture2D iconPreview, picPreview;

    [MenuItem("Tools/SL1/Presentación PS3 (XMB)")]
    static void Open()
    {
        SL1Xmb window = GetWindow<SL1Xmb>(false, "PS3 · XMB");
        window.minSize = new Vector2(490, 470);
        window.Show();
    }

    static XmlDocument Config()
    {
        XmlDocument doc = new XmlDocument();
        doc.XmlResolver = null;
        doc.Load(Xml);
        return doc;
    }

    static XmlNode Field(XmlDocument doc, string key)
    {
        XmlNode node = doc.SelectSingleNode("/paramsfo/param[@key='" + key + "']");
        if (node == null) throw new InvalidDataException("Falta " + key + " en TITLECONFIG.XML");
        return node;
    }

    static SerializedObject Settings()
    {
        return new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
    }

    static void Preview(ref Texture2D texture, string path)
    {
        if (texture != null) DestroyImmediate(texture);
        texture = null;
        if (!File.Exists(path)) return;
        texture = new Texture2D(2, 2, TextureFormat.RGBA32, false);
        texture.hideFlags = HideFlags.HideAndDontSave;
        if (!texture.LoadImage(File.ReadAllBytes(path))) {
            DestroyImmediate(texture);
            texture = null;
        }
    }

    void OnDisable()
    {
        if (picPreview != null) DestroyImmediate(picPreview);
        if (iconPreview != null) DestroyImmediate(iconPreview);
    }

    void OnEnable()
    {
        icon = Icon;
        pic = Pic;
        music = Music;
        error = false;
        message = "";
        try {
            XmlDocument doc = Config();
            game = Field(doc, "TITLE").InnerText;
            id = Field(doc, "TITLE_ID").InnerText;
            useMusic = Settings().FindProperty("ps3SoundPath").stringValue.Length > 0;
            Preview(ref picPreview, pic);
            Preview(ref iconPreview, icon);
        } catch (Exception ex) { Fail(ex); }
    }

    void Fail(Exception ex) { error = true; message = ex.Message; }

    bool Choose(string label, string extension, ref string path)
    {
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label(label, GUILayout.Width(150));
        GUILayout.Label(new GUIContent(Path.GetFileName(path), path), EditorStyles.miniLabel);
        bool pick = GUILayout.Button("Cambiar…", GUILayout.Width(90));
        EditorGUILayout.EndHorizontal();
        if (!pick) return false;
        string file = EditorUtility.OpenFilePanel(label, Application.dataPath + "/PS3", extension);
        if (String.IsNullOrEmpty(file)) return false;
        path = file;
        return true;
    }

    void OnGUI()
    {
        GUILayout.Space(8);
        GUILayout.Label("Presentación en el menú de PS3", EditorStyles.boldLabel);
        Rect area = GUILayoutUtility.GetRect(10, 160, GUILayout.ExpandWidth(true));
        Rect frame = new Rect(area.center.x - 142, area.y, 284, 160);
        if (picPreview != null) GUI.DrawTexture(frame, picPreview, ScaleMode.ScaleToFit);
        if (iconPreview != null) GUI.DrawTexture(new Rect(frame.x+18, frame.y+55, 80, 44), iconPreview);
        EditorGUI.BeginChangeCheck();
        game = EditorGUILayout.TextField("Nombre del juego", game ?? "");
        id = EditorGUILayout.TextField("Title ID", id ?? "").ToUpperInvariant();
        GUILayout.Space(6);
        try {
            if (Choose("Icono · 320 × 176", "png", ref icon)) Preview(ref iconPreview, icon);
            if (Choose("Fondo · 1920 × 1080", "png", ref pic)) Preview(ref picPreview, pic);
            useMusic = EditorGUILayout.Toggle("Reproducir música", useMusic);
            if (useMusic) Choose("ATRAC3plus · 48 kHz", "at3", ref music);
        } catch (Exception ex) { Fail(ex); }
        if (EditorGUI.EndChangeCheck()) { error = false; message = ""; }
        GUILayout.Space(5);
        EditorGUILayout.HelpBox("Al guardar se actualizan las copias de PS3 Submission Package. Los cambios se verán en la próxima exportación de PS3. Cambiar el ID puede separar las partidas guardadas.", MessageType.Info);
        EditorGUILayout.BeginHorizontal();
        if (GUILayout.Button("Deshacer cambios", GUILayout.Height(28))) { GUI.FocusControl(null); OnEnable(); }
        if (GUILayout.Button("Guardar para PS3", GUILayout.Height(28))) {
            try {
                Apply(game, id, icon, pic, useMusic ? music : null);
                OnEnable();
                message = "Guardado. Ya puedes exportar desde Build Settings.";
            } catch (Exception ex) { Fail(ex); }
        }
        EditorGUILayout.EndHorizontal();
        if (!String.IsNullOrEmpty(message)) EditorGUILayout.HelpBox(message, error ? MessageType.Error : MessageType.Info);
    }

    static byte[] Png(string file, int width, int height)
    {
        byte[] b = File.ReadAllBytes(file);
        if (b.Length < 33 || BitConverter.ToString(b,0,8) != "89-50-4E-47-0D-0A-1A-0A" ||
            b[16]!=0 || b[17]!=0 || b[18]*256+b[19]!=width || b[20]!=0 || b[21]!=0 ||
            b[22]*256+b[23]!=height || b[24]!=8 || (b[25]!=2 && b[25]!=6) || b[28]!=0)
            throw new InvalidDataException("Elige un PNG RGB o RGBA de 8 bits sin entrelazar de " + width + " × " + height + ".");
        return b;
    }

    static byte[] Sound(string file)
    {
        byte[] b = File.ReadAllBytes(file);
        if (b.Length < 80 || Encoding.ASCII.GetString(b,0,4)!="RIFF" ||
            Encoding.ASCII.GetString(b,8,8)!="WAVEfmt " || BitConverter.ToUInt16(b,20)!=0xfffe ||
            BitConverter.ToUInt32(b,24)!=48000 || (b[22]!=1 && b[22]!=2) ||
            BitConverter.ToString(b,44,16)!="BF-AA-23-E9-58-CB-71-44-A1-19-FF-FA-01-E4-CE-62")
            throw new InvalidDataException("Usa un AT3 de PS3 en ATRAC3plus a 48 kHz, mono o estéreo.");
        return b;
    }

    static void Apply(string name, string titleId, string thumbnail, string background, string audio)
    {
        name = name.Trim();
        if (name.Length == 0 || Encoding.UTF8.GetByteCount(name) > 127)
            throw new InvalidDataException("El nombre debe ocupar entre 1 y 127 bytes UTF-8.");
        if (!Regex.IsMatch(titleId, "^[A-Z]{4}[0-9]{5}$"))
            throw new InvalidDataException("El ID necesita cuatro letras y cinco números, por ejemplo SLTB00001.");
        byte[] iconData = Png(thumbnail,320,176);
        byte[] picData = Png(background,1920,1080);
        byte[] audioData = audio == null ? null : Sound(audio);
        XmlDocument doc = Config();
        Field(doc, "TITLE").InnerText = name;
        Field(doc, "TITLE_ID").InnerText = titleId;
        SerializedObject so = Settings();
        so.FindProperty("ps3TitleConfigPath").stringValue = Path.GetFileName(Xml);
        so.FindProperty("ps3ThumbnailPath").stringValue = Path.GetFileName(Icon);
        so.FindProperty("ps3BackgroundPath").stringValue = Path.GetFileName(Pic);
        so.FindProperty("ps3SoundPath").stringValue = audio == null ? "" : Path.GetFileName(Music);
        File.WriteAllBytes(Icon,iconData);
        File.WriteAllBytes(Pic,picData);
        if (audioData != null) File.WriteAllBytes(Music,audioData);
        doc.Save(Xml);
        so.ApplyModifiedProperties();
        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("SL1 XMB: " + name + " (" + titleId + ")");
    }

    public static void Configure()
    {
        XmlDocument doc = Config();
        Apply(Field(doc,"TITLE").InnerText, Field(doc,"TITLE_ID").InnerText, Icon, Pic, Music);
    }
}

