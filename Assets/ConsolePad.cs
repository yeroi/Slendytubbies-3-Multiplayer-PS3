using UnityEngine;

// PS3 Player input mapping from the Unity 5.4 controller manual.
public static class ConsolePad
{
    public static bool Blocked, MenuBusy;
    public static int MenuFrame=-1;
    public static float Sensitivity = 1;
    public static bool Invert;
    public const int DefaultFov=65;
    public static int FieldOfView=DefaultFov;
    public static bool Accept {get{return Input.GetKeyDown(KeyCode.Joystick1Button0)||Input.GetKeyDown(KeyCode.Return);}}
    public static bool Back {get{return Input.GetKeyDown(KeyCode.Joystick1Button1)||Input.GetKeyDown(KeyCode.Backspace);}}
    public static bool Start {get{return Input.GetKeyDown(KeyCode.Joystick1Button7)||Input.GetKeyDown(KeyCode.F1);}}
    public static bool Run {get{return !Blocked && !PadPointer.Active && (Input.GetKey(KeyCode.Joystick1Button4)||Input.GetKey(KeyCode.Joystick1Button8));}}
    public static bool Crouch {get{return !Blocked && !PadPointer.Active && Input.GetKey(KeyCode.Joystick1Button1);}}
    public static bool Flash {get{return !Blocked && !PadPointer.Active && (Input.GetKeyDown(KeyCode.Joystick1Button5)||Input.GetKeyDown(KeyCode.Joystick1Button3));}}
    public static bool Vision {get{return !Blocked && !PadPointer.Active && Input.GetKeyDown(KeyCode.Joystick1Button2);}}
    public static bool ChangeView {get{return !Blocked && !PadPointer.Active && (Input.GetKeyDown(KeyCode.Joystick1Button9)||Input.GetKeyDown(KeyCode.V));}}
    public static bool MapDown {get{return !Blocked && !PadPointer.Active && Input.GetKeyDown(KeyCode.Joystick1Button6);}}
    public static bool MapUp {get{return Input.GetKeyUp(KeyCode.Joystick1Button6);}}
    // A circular dead zone preserves diagonals. Ease in near the centre, then
    // reach full speed before the stick hits the outer edge.
    public static Vector2 LookStep(Vector2 stick,float dt,ref Vector2 speed){
        float radius=stick.magnitude;
        if(Blocked || PadPointer.Active || dt<=0 || radius<=.17f){speed=Vector2.zero;return Vector2.zero;}
        float travel=Mathf.Clamp01((radius-.17f)/.80f);
        Vector2 target=stick*(travel*(.35f+.65f*travel)/radius);
        dt=Mathf.Min(dt,.06667f);
        if(Vector2.Dot(speed,target)<0) speed=Vector2.zero;
        // Integrate the ramp over the frame, so 30 and 60 Hz turn equally far.
        float blend=1f-Mathf.Exp(-dt/.032f);
        Vector2 change=(target-speed)*blend;
        Vector2 delta=target*dt-change*.032f;
        speed+=change;
        return new Vector2(delta.x*175f,delta.y*(Invert?-115f:115f))*Sensitivity;
    }
    static int lookFrame=-1;
    static Vector2 lookRate,lookDelta;
    public static void ResetLook(){lookRate=lookDelta=Vector2.zero;lookFrame=Time.frameCount;}
    public static Vector2 Look {
        get {
            if(Blocked || PadPointer.Active)return Vector2.zero;
            if(lookFrame!=Time.frameCount){
                lookFrame=Time.frameCount;
                lookDelta=LookStep(new Vector2(Input.GetAxisRaw("PadLookX"),Input.GetAxisRaw("PadLookY")),Time.deltaTime,ref lookRate);
            }
            return lookDelta;
        }
    }
    public static float Pan {get{return Look.x;}}
    public static float Tilt {get{return Look.y;}}

    static int frame=-1, stepX,stepY, lastX,lastY;
    static float next;
    static int Direction(float axis,float dpad) {
        float v = Mathf.Abs(dpad)>.5f ? dpad : axis;
        return v>.52f ? 1 : (v<-.52f ? -1 : 0);
    }
    static void Sample(){
        if(frame==Time.frameCount) return;
        frame=Time.frameCount;
        int x=Direction(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("PadDpadX"));
        int y=-Direction(Input.GetAxisRaw("Vertical"),Input.GetAxisRaw("PadDpadY"));
        if(y!=0)x=0;
        bool changed=x!=lastX||y!=lastY;
        stepX=stepY=0;
        if(changed || Time.realtimeSinceStartup>=next){
            stepX=x; stepY=y;
            next=Time.realtimeSinceStartup+(changed?.38f:.14f);
        }
        lastX=x;lastY=y;
    }
    public static int X {get{Sample();return stepX;}}
    public static int Y {get{Sample();return stepY;}}
    public static int Wrap(int i,int length){return (i+length)%length;}
}
