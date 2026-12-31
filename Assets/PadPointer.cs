using UnityEngine;
using UnityEngine.EventSystems;

public sealed class PadPointer : MonoBehaviour {
    public static bool Active {get;private set;}
    static Vector2 pos;
    static int lastClick=-1;
    static bool pending;
    static float clickTime;
    float lastSelect=-10;
    int count;
    bool down;
    [RuntimeInitializeOnLoadMethod]
    static void Boot(){
        #if SL_PRERELEASE
        var go=new GameObject("Controller cursor");
        DontDestroyOnLoad(go);go.AddComponent<PadPointer>();
#endif
    }
    void Update(){
        float now=Time.realtimeSinceStartup;
        if(Input.GetKeyDown(KeyCode.Joystick1Button6)){
            if(now-lastSelect>.45f)count=0;
            lastSelect=now;
            if(++count>=5){
                count=0;Active=!Active;
                pos=new Vector2(Screen.width*.5f,Screen.height*.5f);
            }
        }
        if(!Active)return;
        float x=Input.GetAxisRaw("PadLookX"),y=Input.GetAxisRaw("PadLookY");
        float dx=Input.GetAxisRaw("PadDpadX"),dy=Input.GetAxisRaw("PadDpadY");
        if(Mathf.Abs(dx)>.5f)x=dx;
        if(Mathf.Abs(dy)>.5f)y=dy;
        float dt=Mathf.Min(Time.unscaledDeltaTime,.05f);
        if(Mathf.Abs(x)>.16f)pos.x+=x*650*dt;
        if(Mathf.Abs(y)>.16f)pos.y-=y*650*dt;
        pos.x=Mathf.Clamp(pos.x,0,Screen.width-1);
        pos.y=Mathf.Clamp(pos.y,0,Screen.height-1);
        down=TriggerDown();
        if(pending && Time.realtimeSinceStartup-clickTime>.25f)pending=false;
        if(down){pending=true;clickTime=Time.realtimeSinceStartup;Dispatch();}
    }
    public static bool TriggerDown(){
        return Input.GetKeyDown(KeyCode.Joystick1Button8)||Input.GetKeyDown(KeyCode.Joystick1Button9)
            ||Input.GetKeyDown(KeyCode.JoystickButton8)||Input.GetKeyDown(KeyCode.JoystickButton9);
    }
    static void Dispatch(){
        var es=EventSystem.current;if(!es)return;
        var data=new PointerEventData(es);
        data.position=new Vector2(pos.x,Screen.height-pos.y);
        data.button=PointerEventData.InputButton.Left;
        var hits=new System.Collections.Generic.List<RaycastResult>();
        es.RaycastAll(data,hits);
        if(hits.Count==0)return;
        var target=hits[0].gameObject;
        data.pointerCurrentRaycast=hits[0];
        data.eligibleForClick=true;data.clickCount=1;data.clickTime=Time.unscaledTime;
        var handler=ExecuteEvents.ExecuteHierarchy(target,data,ExecuteEvents.pointerDownHandler);
        var click=ExecuteEvents.GetEventHandler<IPointerClickHandler>(target);
        if(handler)ExecuteEvents.Execute(handler,data,ExecuteEvents.pointerUpHandler);
        if(click)ExecuteEvents.Execute(click,data,ExecuteEvents.pointerClickHandler);
        if(click){lastClick=Time.frameCount;pending=false;}
    }
#if UNITY_EDITOR
    // Exercise the same raycast and click path in the editor play test.
    public static bool TestClick(Vector2 screenPoint){
        pos=new Vector2(screenPoint.x,Screen.height-screenPoint.y);
        pending=true;clickTime=Time.realtimeSinceStartup;
        Dispatch();return !pending;
    }
#endif
    static bool Hit(Rect rect){
        if(!Active||Event.current==null||Event.current.type!=EventType.Repaint||
            !pending||lastClick==Time.frameCount||!GUI.enabled)return false;
        Vector2 a=GUIUtility.GUIToScreenPoint(new Vector2(rect.xMin,rect.yMin));
        Vector2 b=GUIUtility.GUIToScreenPoint(new Vector2(rect.xMax,rect.yMax));
        if(pos.x<Mathf.Min(a.x,b.x)||pos.x>Mathf.Max(a.x,b.x)||pos.y<Mathf.Min(a.y,b.y)||pos.y>Mathf.Max(a.y,b.y))return false;
        lastClick=Time.frameCount;pending=false;return true;
    }
    public static bool Button(Rect r,string s){return GUI.Button(r,s)||Hit(r);}
    public static bool Button(Rect r,Texture s){return GUI.Button(r,s)||Hit(r);}
    public static bool Button(Rect r,GUIContent s){return GUI.Button(r,s)||Hit(r);}
    public static bool Button(Rect r,GUIContent s,GUIStyle style){return GUI.Button(r,s,style)||Hit(r);}
    public static bool Button(Rect r,Texture s,GUIStyle style){return GUI.Button(r,s,style)||Hit(r);}
    public static bool Button(Rect r,string s,GUIStyle style){return GUI.Button(r,s,style)||Hit(r);}
    public static bool LayoutButton(string s,params GUILayoutOption[] opts){
        bool click=GUILayout.Button(s,opts);
        return click||Hit(GUILayoutUtility.GetLastRect());
    }
    public static bool LayoutButton(string s,GUIStyle style,params GUILayoutOption[] opts){
        bool click=GUILayout.Button(s,style,opts);return click||Hit(GUILayoutUtility.GetLastRect());
    }
    public static bool LayoutButton(GUIContent s,params GUILayoutOption[] opts){
        bool click=GUILayout.Button(s,opts);return click||Hit(GUILayoutUtility.GetLastRect());
    }
    public static bool LayoutButton(GUIContent s,GUIStyle style,params GUILayoutOption[] opts){
        bool click=GUILayout.Button(s,style,opts);return click||Hit(GUILayoutUtility.GetLastRect());
    }
    public static bool LayoutButton(Texture s,params GUILayoutOption[] opts){
        bool click=GUILayout.Button(s,opts);return click||Hit(GUILayoutUtility.GetLastRect());
    }
    public static bool LayoutButton(Texture s,GUIStyle style,params GUILayoutOption[] opts){
        bool click=GUILayout.Button(s,style,opts);return click||Hit(GUILayoutUtility.GetLastRect());
    }
    void OnGUI(){
        if(!Active)return;
        int old=GUI.depth;GUI.depth=-32000;
        Color col=GUI.color;
        GUI.color=Color.black;GUI.DrawTexture(new Rect(pos.x-1,pos.y-1,4,22),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(pos.x-1,pos.y-1,15,4),Texture2D.whiteTexture);
        GUI.color=Color.white;GUI.DrawTexture(new Rect(pos.x,pos.y,2,18),Texture2D.whiteTexture);
        GUI.DrawTexture(new Rect(pos.x,pos.y,12,2),Texture2D.whiteTexture);
        GUI.color=col;GUI.depth=old;
    }
}

