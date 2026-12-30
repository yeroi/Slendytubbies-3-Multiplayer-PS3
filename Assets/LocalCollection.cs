using ApocalypseLAN;
 using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections.Generic;

// Standalone local rules for the recovered V1.295 maps. No account or updater.
public sealed class LocalCollection : MonoBehaviour {
    enum Phase {Select, Playing, Pause, Lost, Won}
    Phase phase;
    static int choice;
    Duo duo;
    int mask;
    Vector3 home;
    GameObject mate;
    Light torch;
    float sendAt,immune;
    bool shared {get{return duo!=null&&duo.Online;}}
    void Awake(){duo=new Duo();}
    void OnDestroy(){if(duo!=null)duo.Leave();}
    void OnApplicationQuit(){if(duo!=null)duo.Leave();}
    static int Order(Transform a,Transform b){
        var x=a.position;var y=b.position;
        int n=x.x.CompareTo(y.x);if(n==0)n=x.z.CompareTo(y.z);return n==0?x.y.CompareTo(y.y):n;
    }
    void Take(int i){
        if((mask&(1<<i))!=0)return;
        mask|=1<<i;items[i].gameObject.SetActive(false);count++;
        if(count>=goal)State(Phase.Won);
    }
    void MakeMate(){
        var prefab=Resources.Load<GameObject>("coop/whitetubby");
        if(!prefab)return;
        mate=(GameObject)Instantiate(prefab,home,Quaternion.identity);
        var r=mate.GetComponent<Renderer>();if(r)r.enabled=false;
        foreach(var animator in mate.GetComponentsInChildren<Animator>(true))animator.applyRootMotion=false;
        foreach(var mesh in mate.GetComponentsInChildren<SkinnedMeshRenderer>(true))mesh.enabled=true;
        var light=new GameObject("Companion torch");light.transform.SetParent(mate.transform,false);
        torch=light.AddComponent<Light>();torch.type=LightType.Spot;torch.range=30;torch.spotAngle=55;torch.intensity=1.6f;
        mate.SetActive(false);
    }
    void LateUpdate(){
        if(loading||!shared||!body||level==0)return;
        var peer=duo.net.remoto;
        if(peer!=null&&peer.escena==level&&peer.semilla==duo.seed&&peer.visible){
            for(int i=0;i<items.Count;i++)if((peer.mascara&(1<<i))!=0)Take(i);
            float blend=1-Mathf.Exp(-18*Time.unscaledDeltaTime);
            var p=peer.raiz;var pos=new Vector3(p[0],p[1],p[2]);
            if(mate){
                var tr=mate.transform;
                tr.position=mate.activeSelf?Vector3.Lerp(tr.position,pos,blend):pos;
                tr.rotation=Quaternion.Euler(0,peer.punto[0],0);
                torch.transform.rotation=Quaternion.Euler(peer.punto[1],peer.punto[0],0);
                torch.transform.position=pos+Vector3.up*1.48f+tr.forward*.42f;
                torch.enabled=peer.punto[2]>0;
                mate.SetActive((pos-body.transform.position).sqrMagnitude>.16f);
            }
            if(!duo.Host&&enemy){
                var v=peer.rival;var et=enemy.transform;
                et.position=Vector3.Lerp(et.position,new Vector3(v[0],v[1],v[2]),blend);
                et.rotation=Quaternion.Euler(0,v[3],0);
            }
        }else if(mate)mate.SetActive(false);
        if(Time.unscaledTime<sendAt)return;
        sendAt=Time.unscaledTime+.05f;
        var e=duo.Pack(level);e.visible=true;e.mascara=mask;
        var point=body.transform.position;
        e.raiz[0]=point.x;e.raiz[1]=point.y;e.raiz[2]=point.z;
        e.punto[0]=body.transform.eulerAngles.y;e.punto[1]=pitch;e.punto[2]=beam.enabled?1:0;
        if(enemy){
            var v=enemy.transform.position;e.rival[0]=v.x;e.rival[1]=v.y;e.rival[2]=v.z;e.rival[3]=enemy.transform.eulerAngles.y;
        }
        duo.net.local=e;
    }
    void Fallen(){
        if(!shared){State(Phase.Lost);return;}
        body.enabled=false;body.transform.position=home;body.enabled=true;
        vertical=0;immune=Time.time+4;
    }
    static readonly string[] maps={"Main Land (Day)","Possessed School","Laa Laa's Dream","Custard Facility (Night)","Mountains","Cave","Satellite Station","Secret Lair","Outskirts (Night)","Cabin","Main Land (Night)","Slendytubbies Classic","Blue Room","Fortress (Day)","Lake","Outskirts (Day)","Training Maze","Military Base","Custard Facility (Day)","Reject Facility","Secret Center Remastered","Research Lab","Slendytubbies Classic (Day)"};
    int command, count, goal;
    Camera eyes;
    Light beam;
    CharacterController body;
    AudioSource sound;
    GameObject enemy;
    NavMeshAgent agent;
    CharacterController walker;
    Texture2D backdrop;
    readonly List<Transform> items=new List<Transform>();
    float pitch, vertical, nextPath, delay, spawnY;
    int level;
    bool crouch;
    GUIStyle text,small,title,button;
    [RuntimeInitializeOnLoadMethod]
    static void Boot(){
        GameObject host=new GameObject("ST3 Local");
        DontDestroyOnLoad(host);
        host.AddComponent<LocalCollection>().Setup(SceneManager.GetActiveScene().buildIndex);
    }
    bool loading;
    public bool IsReady { get { return !loading && eyes && level==SceneManager.GetActiveScene().buildIndex; } }
    void OnLevelWasLoaded(int id){loading=true;StartCoroutine(Ready(id));}
    System.Collections.IEnumerator Ready(int id){yield return null;Setup(id);loading=false;}
    int last=-1;
    void Setup(int id){
        if(last==Time.frameCount)return;
        last=Time.frameCount;
        mask=0;sendAt=immune=0;level=id; count=command=0;pitch=vertical=0;crouch=false;
        items.Clear();Time.timeScale=1;ConsolePad.Blocked=false; ConsolePad.ResetLook();
        foreach(var c in Camera.allCameras)c.enabled=false;
        foreach(var c in FindObjectsOfType<AudioListener>())c.enabled=false;
        foreach(var c in FindObjectsOfType<Canvas>())c.enabled=false;
        foreach(var c in FindObjectsOfType<GUITexture>())c.enabled=false;
        foreach(var c in FindObjectsOfType<GUIText>())c.enabled=false;
        GameObject head=new GameObject("Vista local");
        eyes=head.AddComponent<Camera>();eyes.nearClipPlane=.07f; eyes.farClipPlane=280;eyes.fieldOfView=74;
        eyes.tag="MainCamera";head.AddComponent<AudioListener>();sound=head.AddComponent<AudioSource>();
        if(id==0){
            phase=Phase.Select;eyes.cullingMask=0;eyes.clearFlags=CameraClearFlags.Color;eyes.backgroundColor=Color.black;
            backdrop=Resources.Load<Texture2D>(choice==1?"School":"Hills");
            sound.clip=Resources.Load<AudioClip>("Slendytubbies III Theme");sound.loop=true;sound.volume=.38f;if(sound.clip)sound.Play();return;
        }
        phase=Phase.Playing;backdrop=null;
        List<Transform> spots=new List<Transform>(),starts=new List<Transform>(),foes=new List<Transform>();
        foreach(var root in SceneManager.GetActiveScene().GetRootGameObjects())
        foreach(var t in root.GetComponentsInChildren<Transform>(true)){
            string tag=t.gameObject.tag;
            if(tag=="custardPos")spots.Add(t);
            else if(tag=="TeamASpawn") starts.Add(t);
            else if(tag=="TeamBSpawn") foes.Add(t);
            else if(tag!="ShopPoint")continue;
            var mark=t.GetComponent<Renderer>();if(mark)mark.enabled=false;
            var col=t.GetComponent<Collider>();if(col)col.enabled=false;
        }
        if(starts.Count==0 || spots.Count==0){Debug.LogError("Faltan puntos de salida en "+id);SceneManager.LoadScene(0);return;}
        var rand=new System.Random(shared?duo.seed:Random.Range(1,100000000));
        starts.Sort(Order);spots.Sort(Order);foes.Sort(Order);
        var point=starts[rand.Next(starts.Count)];
        var player=new GameObject("Jugador");player.tag="Player";
        player.transform.position=Floor(point.position)+Vector3.up*.12f;spawnY=player.transform.position.y;
        player.transform.eulerAngles=new Vector3(0,point.eulerAngles.y,0);
        body=player.AddComponent<CharacterController>();body.radius=.31f;body.height=1.8f;body.center=Vector3.up*.9f;body.stepOffset=.32f;
        head.transform.SetParent(player.transform,false);head.transform.localPosition=Vector3.up*1.6f;
        beam=head.AddComponent<Light>();beam.type=LightType.Spot;beam.range=34;beam.spotAngle=55;beam.intensity=2.2f;beam.renderMode=LightRenderMode.ForcePixel;
        GameObject item=Resources.Load<GameObject>("custard");
        // Keep the ten pickups outside the automatic collection radius at spawn.
        for(int i=spots.Count-1;i>=0 && spots.Count>10;i--){
            Vector3 diff=spots[i].position-player.transform.position;
            diff.y=0;
            if(diff.sqrMagnitude<9f)spots.RemoveAt(i);
        }
        goal=Mathf.Min(10,spots.Count);
        for(int i=0;i<goal;i++){
            int n=rand.Next(spots.Count);
            Vector3 p=spots[n].position;spots.RemoveAt(n);
            GameObject pickup=(GameObject)Instantiate(item,p,Quaternion.identity);
            pickup.SetActive(true);
            foreach(var col in pickup.GetComponentsInChildren<Collider>())col.enabled=false;
            items.Add(pickup.transform);
        }
        if(shared&&!duo.Host){
            for(int k=0;k<8;k++){
                var test=Floor(player.transform.position+Quaternion.Euler(0,k*45,0)*Vector3.right*2);
                if(Mathf.Abs(test.y-spawnY)>.85f||Physics.CheckCapsule(test+Vector3.up*.4f,test+Vector3.up*1.52f,.33f))continue;
                body.enabled=false;player.transform.position=test+Vector3.up*.12f;body.enabled=true;break;
            }
        }
        home=player.transform.position;if(shared)MakeMate();
        Vector3 spawn=point.position;
        foreach(Transform t in foes)if((t.position-point.position).sqrMagnitude>(spawn-point.position).sqrMagnitude)spawn=t.position;
        spawn=Floor(spawn);
        NavMeshHit hit;
        bool nav=NavMesh.SamplePosition(spawn,out hit,8,-1);
        enemy=(GameObject)Instantiate(Resources.Load<GameObject>("coop/tinkywinky"),nav?hit.position:spawn,Quaternion.identity);
        enemy.SetActive(true);
        foreach(var col in enemy.GetComponentsInChildren<Collider>())col.enabled=false;
        foreach(var c in enemy.GetComponentsInChildren<Camera>())c.enabled=false;
        foreach(var c in enemy.GetComponentsInChildren<AudioListener>())c.enabled=false;
        foreach(var anim in enemy.GetComponentsInChildren<Animator>()){
            anim.applyRootMotion=false;
            if(anim.runtimeAnimatorController&&anim.HasState(0,Animator.StringToHash("Base Layer.player-run")))anim.Play("Base Layer.player-run");
        }
        agent=enemy.GetComponent<NavMeshAgent>();
        if(shared&&!duo.Host){if(agent)agent.enabled=false;}else if(!nav||!agent){
            if(agent)agent.enabled=false;
            walker=enemy.AddComponent<CharacterController>();walker.height=1.8f;walker.center=Vector3.up*.9f;walker.radius=.42f;
        }else {agent.enabled=true;agent.stoppingDistance=.5f;}
        delay=Time.time+4;nextPath=Time.time;
        Debug.Log("LOCAL "+id+" targets="+items.Count+" spawn="+body.transform.position+" nav="+nav);
    }
    static Vector3 Floor(Vector3 p){
        RaycastHit hit;
        if(Physics.Raycast(p+Vector3.up*.6f,Vector3.down,out hit,8,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))return hit.point;
        return p;
    }
    void Load(int id){
        if(loading)return;
        if(id==0){duo.Leave();duo.Show(false);}
        loading=true;
        Time.timeScale=1;ConsolePad.Blocked=true;
        if(sound){sound.Stop();sound.clip=null;}
        backdrop=null;items.Clear();
        StartCoroutine(SwitchMap(id));
    }
    System.Collections.IEnumerator SwitchMap(int id){
        yield return null;
        if(level==0)yield return Resources.UnloadUnusedAssets();
        SceneManager.LoadScene(id,LoadSceneMode.Single);
    }
    void State(Phase p){phase=p;command=0;ConsolePad.Blocked=p!=Phase.Playing;Time.timeScale=ConsolePad.Blocked&&!shared?0:1;}
    void Confirm(){
        if(phase==Phase.Select){if(duo.net!=null)duo.Show(true);else Load(choice+1);return;}
        if(command==1||shared&&phase==Phase.Won){Load(0);return;}
        if(phase==Phase.Pause)State(Phase.Playing);else Load(level);
    }
    void Update(){
        if(loading||last==Time.frameCount)return;
        if(level==0){
            bool opened=duo.open;
            if(duo.Tick(choice+1,true)){choice=duo.map-1;Load(duo.map);return;}
            if(opened||duo.open)return;
        }else if(duo.running&&!shared){Load(0);return;}
        if(phase==Phase.Select){
            int prev=choice;
            choice=ConsolePad.Wrap(choice+ConsolePad.Y+6*ConsolePad.X,maps.Length);
            if(prev!=choice)backdrop=Resources.Load<Texture2D>(choice==1?"School":"Hills");
            if(ConsolePad.Accept)Confirm();else if(ConsolePad.Back)Application.Quit();return;
        }
        if(phase==Phase.Pause||phase==Phase.Playing){
            if(ConsolePad.Start || Input.GetKeyDown(KeyCode.Escape)){
                State(phase==Phase.Pause?Phase.Playing:Phase.Pause);return;
            }
        }
        if(phase!=Phase.Playing){
            if(ConsolePad.Back){if(phase==Phase.Pause)State(Phase.Playing);else Load(0);return;}
            if(ConsolePad.Y!=0)command=1-command;
            if(ConsolePad.Accept)Confirm();return;
        }
        float dt=Time.deltaTime;
        var t=body.transform;
        t.Rotate(0,ConsolePad.Pan+Input.GetAxis("Mouse X")*3,0);
        pitch=Mathf.Clamp(pitch-ConsolePad.Tilt-Input.GetAxis("Mouse Y")*3,-82,82);
        eyes.transform.localEulerAngles=Vector3.right*pitch;
        if(ConsolePad.Flash||Input.GetKeyDown(KeyCode.F))beam.enabled=!beam.enabled;
        bool low=ConsolePad.Crouch||Input.GetKey(KeyCode.LeftControl);
        if(crouch!=low && (low||!Physics.Raycast(t.position+Vector3.up,Vector3.up,.9f))){
            crouch=low;body.height=low?1.12f:1.8f;body.center=Vector3.up*(body.height*.5f);
            eyes.transform.localPosition=Vector3.up*(body.height-.2f);
        }
        var dir=Vector3.ClampMagnitude(new Vector3(Input.GetAxis("Horizontal"),0,Input.GetAxis("Vertical")),1);
        if(body.isGrounded)vertical=(!low&&(ConsolePad.Accept||Input.GetKeyDown(KeyCode.Space)))?6:-1;
        vertical-=18*dt;
        body.Move((t.TransformDirection(dir)*(low?2.3f:ConsolePad.Run||Input.GetKey(KeyCode.LeftShift)?7:4.65f)+Vector3.up*vertical)*dt);
        if(t.position.y<spawnY-80){Fallen();return;}
        for(int i=items.Count-1;i>=0;i--){
            if((mask&(1<<i))!=0)continue;var x=items[i];x.Rotate(0,50*dt,0);
            if((x.position-t.position).sqrMagnitude<3.6f){
                Take(i);
                if(count>=goal){State(Phase.Won);return;}
            }
        }
        if(Time.time<delay)return;
        Vector3 towards=t.position-enemy.transform.position;
        if(Time.time>immune&&towards.sqrMagnitude<2.8f){
            AudioClip scream=Resources.Load<AudioClip>("tinkiwinki_scream");if(scream)sound.PlayOneShot(scream);
            Fallen();return;
        }
        Vector3 destination=t.position;
        if(shared){
            if(!duo.Host)return;
            if(mate&&mate.activeSelf&&(mate.transform.position-enemy.transform.position).sqrMagnitude<towards.sqrMagnitude){
                destination=mate.transform.position;towards=destination-enemy.transform.position;
            }
        }
        float speed=2.7f+count*.31f;
        if(agent&&agent.enabled&&agent.isOnNavMesh&&Time.time>=nextPath){agent.speed=speed;agent.SetDestination(destination);nextPath=Time.time+.35f;}
        if(walker){towards.y=0;enemy.transform.forward=towards.normalized;walker.SimpleMove(towards.normalized*speed);}
    }
    static void Block(float x,float y,float w,float h,Color c){GUI.color=c;GUI.DrawTexture(new Rect(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;}
    static GUIStyle Style(int size,bool bold){
        GUIStyle style=new GUIStyle(GUI.skin.label);
        style.fontSize=size;style.alignment=TextAnchor.MiddleLeft;
        style.fontStyle=bold?FontStyle.Bold:FontStyle.Normal;style.normal.textColor=Color.white;
        return style;
    }
    bool Row(string s,int y,bool on){
        Block(74,y,456,44,on?new Color(.65f,.055f,.065f):new Color(.025f,.03f,.043f,.91f));
        return PadPointer.Button(new Rect(92,y,428,44),s,button);
    }
    void OnGUI(){
        if(text==null){text=Style(23,true);small=Style(16,false);title=Style(38,true);button=Style(18,false);}
        Matrix4x4 orig=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(Screen.width/960f,Screen.height/540f,1));
        if(loading){
            Block(0,0,960,540,Color.black);
            GUI.Label(new Rect(74,236,810,68),"Cargando...",title);
            GUI.matrix=orig;return;
        }
        if(phase==Phase.Select){
            if(backdrop)GUI.DrawTexture(new Rect(0,0,960,540),backdrop,ScaleMode.ScaleAndCrop);
            Block(0,0,960,540,new Color(.016f,.025f,.044f,.53f));
            GUI.Label(new Rect(74,38,790,58),"SLENDYTUBBIES  III",title);
            GUI.Label(new Rect(76,98,810,28),"RECOGIDA  /  LAN     /     10 NATILLAS                                         MAPA   "+(choice+1)+"  /  "+maps.Length,small);
            int start=choice/6*6;
            for(int j=start;j<Mathf.Min(maps.Length,start+6);j++)if(Row(maps[j],149+49*(j-start),choice==j)&&!duo.open){choice=j;Confirm();}
            DS3Hints.Row(new Rect(74,467,835,35),"Cross:Jugar|Dpad:Página|Circle:Salir",17,null,false);
        }else if(phase==Phase.Playing){
            Block(44,40,179,42,new Color(0,0,0,.68f));GUI.Label(new Rect(58,40,160,42),count+" / "+goal+"    Natillas",small);
        }else{
            Block(0,0,960,540,new Color(.015f,.02f,.03f,.83f));
            GUI.Label(new Rect(74,82,820,60),phase==Phase.Lost?"Te ha atrapado":phase==Phase.Won?"Todas las natillas":"Pausa",title);
            GUI.Label(new Rect(74,145,820,40),maps[level-1]+"     /     "+count+" de "+goal,text);
            if(Row(phase==Phase.Pause?"Continuar":shared?"Volver al menú":"Volver a jugar",226,command==0)){command=0;Confirm();}
            if(Row("Cambiar de mapa",280,command==1)){command=1;Confirm();}
            DS3Hints.Row(new Rect(74,423,830,38),"Cross:Saltar|L1:Correr|Circle:Agacharse|Triangle:Linterna|Start:Pausa",16,null,false);
        }
        GUI.matrix=orig;
        if(level==0&&!loading)duo.Draw("MULTIPLAYER", "Mapa del anfitrión    /    "+maps[choice]);
        else if(shared)GUI.Label(new Rect(Screen.width-210,22,195,34),"2 / 2   ·   LAN");
    }
}
