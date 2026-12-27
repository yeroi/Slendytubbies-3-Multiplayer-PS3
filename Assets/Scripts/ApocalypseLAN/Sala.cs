using System;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Collections.Generic;
using System.Net.NetworkInformation;

namespace ApocalypseLAN { internal sealed class MalformedPacket : IOException {}
    // Solo datos numéricos de tamaño acotado. No se aceptan objetos, rutas ni comandos.
    public sealed class Estado {
        public int escena=-1, inicio, aviso, mascara, mapa, semilla; public float[] rival=new float[4];
        public float[] raiz=new float[10], punto=new float[3], pose=new float[0];
        public bool visible;
        public const int MaxHuesos=160;
        const int Firma=0x41504C32;
        static void LeerFloats(BinaryReader r,float[] vals, float limite) {
            for(int i=0;i<vals.Length;i++) {
                float v=r.ReadSingle();
                if(float.IsNaN(v)||Math.Abs(v)>limite) throw new MalformedPacket();
                vals[i]=v;
            }
        }
        public void Escribir(BinaryWriter w) {
            if(pose.Length>MaxHuesos*4 || pose.Length%4!=0) throw new MalformedPacket();
            w.Write(Firma); w.Write(escena); w.Write(inicio); w.Write(aviso); w.Write(visible);
            w.Write(mascara);w.Write(mapa);w.Write(semilla);foreach(float v in rival)w.Write(v);
            foreach(float v in punto) w.Write(v);
            foreach(float v in raiz) w.Write(v);
            w.Write((ushort)pose.Length);
            foreach(float v in pose) w.Write(v);
            w.Flush();
        }
        public static Estado Leer(BinaryReader r) {
            if(r.ReadInt32()!=Firma) throw new MalformedPacket();
            var e=new Estado {escena=r.ReadInt32(),inicio=r.ReadInt32(),aviso=r.ReadInt32(),visible=r.ReadBoolean()};
            e.mascara=r.ReadInt32();e.mapa=r.ReadInt32();e.semilla=r.ReadInt32();LeerFloats(r,e.rival,100000);
            if(e.inicio<0||e.inicio>2||e.mapa<0||e.mapa>23||e.escena < -1 || e.escena>23) throw new MalformedPacket();
            LeerFloats(r,e.punto,100000); LeerFloats(r,e.raiz,100000);
            for(int i=3;i<7;i++) if(Math.Abs(e.raiz[i])>1.01f) throw new MalformedPacket();
            for(int i=7;i<10;i++) if(Math.Abs(e.raiz[i])>20) throw new MalformedPacket();
            int n=r.ReadUInt16();
            if(n>MaxHuesos*4 || n%4!=0) throw new MalformedPacket();
            e.pose=new float[n]; LeerFloats(r,e.pose,1.01f);
            return e;
        }
    }

    public sealed class Sala : IDisposable {
        public const int Puerto=28733;
        const int Protocolo=1258733;
        public volatile Estado local=new Estado(), remoto;
        public volatile string mensaje="Preparando la sala";
        public volatile bool conectado, terminado;
        public readonly bool anfitrion;
        readonly IPAddress ip;
        readonly int codigo;
        volatile bool salir;
        volatile TcpListener servidor;
        volatile TcpClient par;
        public static bool Privada(IPAddress dir) {
            if(dir==null || dir.AddressFamily!=AddressFamily.InterNetwork) return false;
            var b=dir.GetAddressBytes();
            return b[0]==127 || b[0]==10 || (b[0]==192 && b[1]==168) ||
                (b[0]==172 && b[1]>=16 && b[1]<=31) || (b[0]==169 && b[1]==254);
        }
        public static List<string> Direcciones() {
            var lista=new List<string>();
            try {
                foreach(var n in NetworkInterface.GetAllNetworkInterfaces()) {
                    if(n.OperationalStatus!=OperationalStatus.Up) continue;
                    foreach(var u in n.GetIPProperties().UnicastAddresses)
                        if(Privada(u.Address) && !IPAddress.IsLoopback(u.Address) && !lista.Contains(u.Address.ToString()))
                            lista.Add(u.Address.ToString());
                }
            } catch (Exception) { }
            lista.Add("127.0.0.1");
            return lista;
        }
        public Sala(bool host,string direccion,int pin) {
            if(!IPAddress.TryParse(direccion,out ip) || !Privada(ip) || pin<100000 || pin>999999)
                throw new ArgumentException("Revisa la IPv4 privada y el código de seis cifras.");
            anfitrion=host; codigo=pin;
            new Thread(Bucle){IsBackground=true,Name="Apocalypse LAN"}.Start();
        }
        void Bucle() {
            try {
                if(anfitrion) {
                    servidor=new TcpListener(ip,Puerto);
                    servidor.Start(1);
                    while(!salir) {
                        mensaje="Esperando al segundo jugador";
                        while(!salir && !servidor.Pending()) Thread.Sleep(40);
                        if(salir) break;
                        par=servidor.AcceptTcpClient();
                        try {
                            if(Privada(((IPEndPoint)par.Client.RemoteEndPoint).Address)) Intercambiar();
                        } catch(Exception) { }
                        finally {
                            conectado=false; remoto=null; par.Close();
                        }
                        if(!salir) Thread.Sleep(300);
                    }
                } else {
                    mensaje="Conectando";
                    par=new TcpClient(AddressFamily.InterNetwork);
                    var ar=par.BeginConnect(ip,Puerto,null,null);
                    using(var espera=ar.AsyncWaitHandle) {
                        if(!espera.WaitOne(4500)) throw new TimeoutException();
                        par.EndConnect(ar);
                    }
                    if(!Intercambiar()) mensaje="Código de sala incorrecto";
                    else mensaje="Sala cerrada";
                }
            } catch(Exception e) {
                if(!salir) mensaje=anfitrion ? "No se pudo abrir la sala. Revisa la IP y el puerto." :
                    (conectado ? "Conexión perdida" : "No se pudo conectar. Verifica la IP y la sala.") ;
                if(e is MalformedPacket) mensaje="Las versiones de la sala no coinciden.";
            } finally {
                conectado=false; remoto=null;
                if(par!=null) par.Close();
                if(servidor!=null) servidor.Stop();
                terminado=true;
            }
        }
        bool Intercambiar() {
            par.NoDelay=true;
            par.ReceiveTimeout=4500; par.SendTimeout=4500;
            using(var stream=par.GetStream())
            using(var r=new BinaryReader(stream))
            using(var w=new BinaryWriter(new BufferedStream(stream,4096))) {
                if(anfitrion) {
                    bool ok=r.ReadInt32()==Protocolo && r.ReadInt32()==codigo;
                    w.Write(ok); w.Flush(); if(!ok) return false;
                } else {
                    w.Write(Protocolo); w.Write(codigo); w.Flush();
                    if(!r.ReadBoolean()) return false;
                }
                mensaje="Conectados"; conectado=true;
                while(!salir) {
                    local.Escribir(w);
                    remoto=Estado.Leer(r);
                    Thread.Sleep(45);
                }
                return true;
            }
        }
        public void Dispose() {
            salir=true;
            var c=par; if(c!=null) c.Close();
            var s=servidor; if(s!=null) s.Stop();
        }
    }
}

