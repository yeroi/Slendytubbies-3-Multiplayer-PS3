using System;
using System.IO;
using System.Text;
using UnityEngine;

// Only read a small, fixed, plain-text file. No executable content or arbitrary URLs.
public sealed class UsbOptions
{
    public const string DefaultId="";
    public string AppId=DefaultId, Address="192.168.1.10", Code="123456";
    public string Status="Photon predeterminado / Europa";
    public bool Ready { get {return AppId!="";} }
    public static bool PrivateIP(string ip) {
        string[] fields=ip.Split('.');
        if(fields.Length!=4) return false;
        int[] v=new int[4];
        for(int i=0;i<4;i++) {
            if(fields[i].Length<1||fields[i].Length>3||!Int32.TryParse(fields[i],out v[i])||v[i]<0||v[i]>255||fields[i]!=v[i].ToString()) return false;
        }
        return ip=="127.0.0.1" || v[0]==10 || (v[0]==192&&v[1]==168) || (v[0]==172&&v[1]>=16&&v[1]<=31);
    }
    public static bool Digits(string s,int n){
        if(s.Length!=n)return false;
        foreach(char c in s) if(c<'0'||c>'9') return false;
        return true;
    }
    public void Parse(string text){
        if(text.Length>2048)throw new FormatException();
        foreach(string raw in text.TrimStart('\uFEFF').Split('\n')){
            string line=raw.Trim();
            if(line==""||line.StartsWith("#"))continue;
            int k=line.IndexOf('=');
            if(k<1 && line.Length==36){line="PHOTON_APP_ID="+line;k=line.IndexOf('=');}
            if(k<1)throw new FormatException();
            string value=line.Substring(k+1).Trim();
            if(value=="")continue;
            switch(line.Substring(0,k).Trim().ToUpperInvariant()){
            case "PHOTON_APP_ID":
                Guid id=new Guid(value);
                if(id==Guid.Empty || id.ToString("D")!=value.ToLowerInvariant())throw new FormatException();
                AppId=id.ToString("D");break;
            case "BRIDGE_IP": break; // Ignore the old PC bridge setting.
            case "LAN_IP": if(!PrivateIP(value))throw new FormatException();Address=value;break;
            case "ROOM": if(!Digits(value,6))throw new FormatException();Code=value;break;
            default: throw new FormatException();
            }
        }
        Status=Ready?"SL1.CFG  /  Photon configurado":"SL1.CFG  /  LAN  /  falta el App ID";
    }
    static UsbOptions ReadAt(string path){
        try {
            if(!File.Exists(path))return null;
            UsbOptions result=new UsbOptions();
            using(FileStream stream=File.OpenRead(path)){
                if(stream.Length>2048)throw new FormatException();
                using(StreamReader reader=new StreamReader(stream,Encoding.UTF8))result.Parse(reader.ReadToEnd());
            }
            return result;
        }catch(Exception){
            UsbOptions bad=new UsbOptions();bad.Status="SL1.CFG no valido / usando Photon predeterminado";return bad;
        }
    }
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
    [System.Runtime.InteropServices.DllImport("kernel32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern uint GetDriveTypeW(string path);
#endif
    public static UsbOptions Read(){
        UsbOptions found;
#if UNITY_PS3 && !UNITY_EDITOR
        for(int i=0;i<8;i++){
            found=ReadAt("/dev_usb00"+i+"/SL1.CFG");
            if(found!=null)return found;
        }
        found=ReadAt("/dev_hdd0/tmp/SL1.CFG");
        if(found!=null)return found;
#else
        found=ReadAt(Path.Combine(Path.GetDirectoryName(Application.dataPath),"SL1.CFG"));
        if(found!=null)return found;
#if UNITY_EDITOR_WIN || UNITY_STANDALONE_WIN
        try{
            for(char letter='A';letter<='Z';letter++){
                string root=letter+":\\";
                if(GetDriveTypeW(root)!=2)continue;
                found=ReadAt(Path.Combine(root,"SL1.CFG"));
                if(found!=null)return found;
            }
        }catch(Exception){return new UsbOptions();}
#endif
#endif
        return new UsbOptions();
    }
}
