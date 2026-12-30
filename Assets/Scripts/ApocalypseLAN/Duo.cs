using UnityEngine;
using System.Collections.Generic;
namespace ApocalypseLAN {
public class Duo {
    public Sala net;
    public bool open,ready,running;
    public int map,seed;
    public bool Online {get{return net!=null&&net.conectado&&running;}}
    public bool Host {get{return net!=null&&net.anfitrion;}}
    List<string> ips=Sala.Direcciones();
    string host="192.168.1.1",pin="",error="";
    int index,focus,edit=-1;
    float next;
    CursorLockMode lockMode;bool saved;
    public void Show(bool on){
        if(on==open)return;
        if(on){saved=Cursor.visible;lockMode=Cursor.lockState;focus=0;edit=-1;}
        else{Cursor.lockState=lockMode;Cursor.visible=saved;}
        open=on;
    }
    public void Leave(){
        if(net!=null)net.Dispose();
        net=null;ready=running=false;seed=map=0;focus=0;edit=-1;error="";pin="";
    }
    public void Connect(bool server){
        int n;if(server)pin=Random.Range(100000,1000000).ToString();
        if(!int.TryParse(pin,out n)||n<100000||n>999999){error="Usa las seis cifras de la sala";return;}
        try{net=new Sala(server,server?ips[index]:host.Trim(),n);error="";focus=0;edit=-1;}
        catch(System.Exception){error="Comprueba la IP privada y el código";}
    }
    void Adjust(int d){
        if(focus==0){index=(index+ips.Count+d)%ips.Count;return;}
        if(focus==2){
            string[] ar=host.Split('.');if(ar.Length!=4)ar=new string[]{"192","168","1","1"};
            int val;int.TryParse(ar[edit],out val);ar[edit]=((val+256+d)%256).ToString();host=string.Join(".",ar);
        }else if(focus==3){
            var ar=pin.PadRight(6,'0').ToCharArray();ar[edit]=(char)(48+((ar[edit]-48+d+10)%10));pin=new string(ar);
        }
    }
    bool canStart;
    public bool request;
    void Choose(int n){
        focus=n;
        if(net==null){
            if(n==0)Adjust(1);
            if(n==1)Connect(true);
            if(n==2||n==3)edit=edit<0?0:-1;
            if(n==4)Connect(false);
            if(n==5)Show(false);
        }else if(n==0&&canStart){
            if(Host)request=true;else ready=!ready;
        }else if(n==1)Leave();else if(n==2)Show(false);
    }
    public bool Tick(int selected,bool allowed){
        if(Input.GetKeyDown(KeyCode.F8)||Input.GetKeyDown(KeyCode.Joystick1Button6))Show(!open);
        if(open){
            Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
            int y=(int)Mathf.Sign(-Input.GetAxisRaw("Vertical")),x=(int)Mathf.Sign(Input.GetAxisRaw("Horizontal"));
            if(Mathf.Abs(Input.GetAxisRaw("Vertical"))<.55f)y=0;
            if(Mathf.Abs(Input.GetAxisRaw("Horizontal"))<.55f)x=0;
            int rows=net==null?6:3;
            if(x==0&&y==0)next=0;
            else if(Time.realtimeSinceStartup>=next){
                next=Time.realtimeSinceStartup+(next==0?.33f:.15f);
                if(edit>=0){
                    if(x!=0)edit=Mathf.Clamp(edit+x,0,focus==2?3:5);else Adjust(-y);
                }else if(y!=0)focus=(focus+y+rows)%rows;
                else if(net==null&&focus==0)Adjust(x);
            }
            if(Input.GetKeyDown(KeyCode.Joystick1Button0))Choose(focus);
            if(Input.GetKeyDown(KeyCode.Joystick1Button1)){if(edit>=0)edit=-1;else Show(false);}
        }
        canStart=false;
        if(net==null||running)return false;
        Estado other=net.remoto;
        if(!net.conectado){ready=false;request=false;}
        if(net.conectado&&other!=null&&allowed){
            canStart=!Host||other.inicio==1;
            if((Host&&request&&canStart)||(!Host&&ready&&other.inicio==2&&other.mapa>=1&&other.mapa<=23)){
                seed=Host?Random.Range(1,10000000):other.semilla;map=Host?selected:other.mapa;
                running=true;request=false;Show(false);net.local=Pack(0);return true;
            }
        }
        request=false;net.local=Pack(0);return false;
    }
    public Estado Pack(int scene){return new Estado{escena=scene,inicio=running?2:ready?1:0,mapa=map,semilla=seed};}
    bool Row(int id,int y,string text){
        var old=GUI.backgroundColor;
        if(focus==id)GUI.backgroundColor=new Color(.32f,.92f,.78f);
        bool hit=PadPointer.Button(new Rect(24,y,390,36),(id==focus?">   ":"")+text);
        GUI.backgroundColor=old;return hit;
    }
    public void Draw(string title,string detail){
        GUI.depth=-30000;
        if(!open){
            Rect launch=new Rect(Screen.width-241,12,228,36);
            if(PadPointer.Button(launch,"")) Show(true);
            DS3Hints.Row(launch,Online?"Select:2 / 2   ·   LAN   /   F8":"Select:CO-OP LAN   /   F8",14);
            return;
        }
        Matrix4x4 orig=GUI.matrix;
        float z=Mathf.Min(Screen.width/460f,Screen.height/437f,1.35f);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-438*z)/2,(Screen.height-416*z)/2,0),Quaternion.identity,Vector3.one*z);
        var col=GUI.color;GUI.color=new Color(.035f,.055f,.075f,.99f);GUI.DrawTexture(new Rect(0,0,438,416),Texture2D.whiteTexture);GUI.color=col;
        GUI.Label(new Rect(25,15,392,30),"<b>"+title+"     /     COOPERATIVO LAN</b>");
        GUI.Label(new Rect(25,43,398,27),detail);
        int hit=-1;
        if(net==null){
            if(Row(0,80,"IP local     "+ips[index]+"     >"))hit=0;
            if(Row(1,122,"Crear sala"))hit=1;
            GUI.Label(new Rect(30,175,180,28),(focus==2?"> ":"")+"IP del anfitrión");
            GUI.Label(new Rect(30,217,180,28),(focus==3?"> ":"")+"Código");
            host=GUI.TextField(new Rect(197,171,211,33),host,15);
            pin=GUI.TextField(new Rect(197,213,211,33),pin,6);
            if(Row(4,257,"Unirme"))hit=4;
            if(Row(5,299,"Volver"))hit=5;
            GUI.Label(new Rect(24,342,409,32),edit>=0?"Posición "+(edit+1)+"    Izq / der elegir     Arriba / abajo cambiar":error==""?"Red privada   ·   TCP "+Sala.Puerto:error);
        }else{
            GUI.Label(new Rect(25,88,395,52),net.mensaje);
            GUI.Label(new Rect(25,137,395,34),"IP    "+(Host?ips[index]:host)+"      Código    "+pin);
            if(!running){
                GUI.enabled=canStart;
                if(Row(0,200,Host?(canStart?"Jugar":"Esperando al invitado"):ready?"Cancelar listo":"Listo"))hit=0;
                GUI.enabled=true;
            }
            if(Row(1,258,"Desconectar"))hit=1;
            if(Row(2,300,"Volver"))hit=2;
        }
        DS3Hints.Row(new Rect(24,374,390,32),"Cross:Elegir / editar|Circle:Volver|LS:Mover",14);
        GUI.matrix=orig;if(hit>=0)Choose(hit);
    }
}
}
