using UnityEngine;
using static UnityEngine.Mathf;
using static Harameya.FilmLink;
using Pad = UnityEngine.InputSystem.Gamepad;

namespace Harameya.Film {
public partial class Director {
    const float PlanWidth=864, PlanHeight=594, MapX=208, MapY=63;
    float zoom=1, bearing, oldTime, hint;
    Vector2 center, drag;
    bool inMap,closing,oldVisible,oldAudio,dragging;
    CursorLockMode oldLock;
    int oldRow,oldFocus;
    static Vector2 Ground(Vector3 p)=>new(p.x,p.z);
    float Ppm=>1.8f*zoom;
    static readonly Vector2 middle=new(PlanWidth/2,PlanHeight/2);
    Vector2 Plot(Vector2 point)=>middle+Vector2.Scale(point-center,new(Ppm,-Ppm));
    Vector2 WorldPoint(Vector2 xy)=>center+Vector2.Scale(xy-middle,new(1/Ppm,-1/Ppm));
    static float Azimuth(Vector3 f,float last)=>f.x*f.x+f.z*f.z<.0001f?last:Atan2(f.x,f.z)*Rad2Deg;
    Transform Objective=>Find(Rescued?"Ferry":"VanDoor");
    void FramePlan(Vector2 focus,float amount){
        zoom=Clamp(amount,1,4);
        float edge=1-1/zoom;
        center=new(Clamp(focus.x,-240*edge,240*edge),Clamp(focus.y,-165*edge,165*edge));
    }
    bool OpenPlan(){
        if(busy||failed||Paused||Stage!=Phase.Play||!Find("Player")||!Objective)return false;
        Stow(true);oldTime=Time.timeScale;oldAudio=AudioListener.pause;
        oldLock=Cursor.lockState;oldVisible=Cursor.visible;oldRow=row;oldFocus=GUIUtility.keyboardControl;
        bearing=Azimuth(View.transform.forward,bearing);
        FramePlan(Vector2.zero,1);inMap=true;closing=dragging=false;
        Pause(true);hint=0;
        return true;
    }
    void ClosePlan(){
        inMap=closing=dragging=false;Pause(false);
        Time.timeScale=oldTime;AudioListener.pause=oldAudio;
        Cursor.lockState=oldLock;Cursor.visible=oldVisible;
        row=oldRow;GUIUtility.keyboardControl=oldFocus;
    }
    void OnApplicationFocus(bool focused){
        if(!focused)Stow(true);
        if(!focused&&inMap){dragging=closing=false;}
    }
    bool PlanInput(bool cancel){
        var pad=Pad.current;
        bool toggle=Input.GetKeyDown(KeyCode.M)||pad?.selectButton.wasPressedThisFrame==true;
        if(!inMap)return toggle&&OpenPlan();
        if(!Application.isFocused)return true;
        if(toggle||cancel||pad?.buttonEast.wasPressedThisFrame==true)closing=true;
        if(closing){
            // Keep Action paused until the dismiss frame and held gameplay inputs have passed.
            if(!toggle&&!cancel&&!Input.GetMouseButton(0)&&!Input.GetMouseButton(1)
                &&!Input.GetKey(KeyCode.E)&&!Input.GetKey(KeyCode.F)&&!Input.GetKey(KeyCode.Q)
                &&!Input.GetKey(KeyCode.X)&&!Input.GetKey(KeyCode.V)&&!Input.GetKey(KeyCode.Space)
                &&pad?.rightTrigger.isPressed!=true&&pad?.buttonSouth.isPressed!=true)ClosePlan();
            return true;
        }
        if(Input.GetKeyDown(KeyCode.L))placeNames=!placeNames;
        var here=Ground(Find("Player").position);
        var pointer=new Vector2(Input.mousePosition.x,Screen.height-Input.mousePosition.y)/Scale-new Vector2(Left+MapX,Top+MapY);
        bool inside=new Rect(0,0,PlanWidth,PlanHeight).Contains(pointer);
        if(Input.GetKeyDown(KeyCode.Home)||pad?.buttonNorth.wasPressedThisFrame==true)FramePlan(Vector2.zero,1);
        if(Input.GetKeyDown(KeyCode.C)||pad?.buttonWest.wasPressedThisFrame==true)FramePlan(here,Max(2,zoom));
        float wheel=Input.mouseScrollDelta.y;
        float step=(Input.GetKeyDown(KeyCode.Equals)||Input.GetKeyDown(KeyCode.KeypadPlus)||pad?.rightShoulder.wasPressedThisFrame==true?1:0)
            -(Input.GetKeyDown(KeyCode.Minus)||Input.GetKeyDown(KeyCode.KeypadMinus)||pad?.leftShoulder.wasPressedThisFrame==true?1:0);
        if(step!=0||wheel!=0){
            var pivot=inside&&wheel!=0?pointer:middle;
            var origin=WorldPoint(pivot);
            FramePlan(center,zoom*Pow(1.4f,Sign(wheel!=0?wheel:step)));
            FramePlan(center+origin-WorldPoint(pivot),zoom);
        }
        if(Input.GetMouseButtonDown(0)&&inside){drag=pointer;dragging=true;}
        if(!Input.GetMouseButton(0))dragging=false;
        if(dragging){FramePlan(center+WorldPoint(drag)-WorldPoint(pointer),zoom);drag=pointer;}
        float Held(KeyCode key,KeyCode alt)=>Input.GetKey(key)||Input.GetKey(alt)?1:0;
        var pan=new Vector2(Held(KeyCode.D,KeyCode.RightArrow)-Held(KeyCode.A,KeyCode.LeftArrow),
            Held(KeyCode.W,KeyCode.UpArrow)-Held(KeyCode.S,KeyCode.DownArrow));
        if(pad!=null)pan+=pad.leftStick.ReadValue();
        FramePlan(center+Vector2.ClampMagnitude(pan,1)*Time.unscaledDeltaTime*340/Ppm,zoom);
        return true;
    }

    // Orthographic plate captured in the merged level. X increases to the right,
    // Z to the top. IMGUI rects start at the top left, while texture UVs start below.
    Texture2D aerial;
    bool placeNames=true;
    readonly Color beacon=new Color32(255,94,63,255);
    readonly Color playerInk=new Color32(63,222,248,255);
    readonly Color rim=new Color32(18,24,24,249);
    static Rect Coverage(Vector2 focus,float width,float height){
        width=Min(480,width);height=Min(330,height);
        return new Rect(Clamp(focus.x-width/2,-240,240-width),Clamp(focus.y-height/2,-165,165-height),width,height);
    }
    static Rect UV(Rect bounds)=>new((bounds.x+240)/480,(bounds.y+165)/330,bounds.width/480,bounds.height/330);
    static Vector2 Pin(Rect panel,Rect bounds,Vector2 point)=>new(
        panel.x+(point.x-bounds.x)*panel.width/bounds.width,
        panel.yMax-(point.y-bounds.y)*panel.height/bounds.height);
    void Aerial(Rect panel,Rect bounds){
        if(!aerial)aerial=Resources.Load<Texture2D>("Ferry/ElMarsa");
        if(aerial)GUI.DrawTextureWithTexCoords(panel,aerial,UV(bounds),false);
    }
    void Dot(string name,Vector2 p,float diameter,Color color){
        Logo(name,p.x-diameter/2,p.y-diameter/2,diameter,diameter,color);
    }
    void You(Vector2 p,float angle,float size=1){
        var matrix=GUI.matrix;
        GUI.matrix=matrix*Matrix4x4.TRS(p,Quaternion.Euler(0,0,angle),new Vector3(size,size,1));
        Logo("PlanTip",-11,-25,22,22,rim);
        Logo("PlanTip",-8,-22,16,17,playerInk);
        Dot("PlanDot",Vector2.zero,21,rim);
        Dot("PlanDot",Vector2.zero,15,Color.white);
        Dot("PlanDot",Vector2.zero,11,playerInk);
        GUI.matrix=matrix;
    }
    void Destination(Vector2 p,bool near,float size=1){
        float span=(near?60:36)*size;
        Dot("PlanRing",p,span+5,rim);
        Dot("PlanRing",p,span,beacon);
        if(!near){Dot("PlanDot",p,13*size,rim);Dot("PlanDot",p,9*size,beacon);}
    }
    void Markers(Rect panel,Rect bounds,bool compact){
        var me=Pin(panel,bounds,Ground(Find("Player").position));
        var goal=Pin(panel,bounds,Ground(Objective.position));
        float size=compact?.79f:1;
        if(panel.Contains(goal))Destination(goal,Vector2.Distance(me,goal)<32*size,size);
        if(panel.Contains(me))You(me,bearing,size);
    }
    void MiniMap(){
        if(!Find("Player")||!Objective)return;
        // Follow the player's body even when the chase camera is several metres behind it.
        var pos=Ground(Find("Player").position);
        float width=action&&action.Seated&&exited?183:124;
        const float w=184,h=149;
        float x=28-Left,y=720+Top-h-81;
        Rect panel=new(x,y,w,h);
        var bounds=Coverage(pos,width,width*h/w);
        Box(x-4,y-4,w+8,h+8,rim);
        Box(x-1,y-1,w+2,h+2,new Color(.76f,.73f,.62f,.9f));
        Aerial(panel,bounds);
        Box(x+4,y+4,20,20,ink);Text(x+4,y+4,20,20,"N",13,paper,true);
        Box(x+w-25,y+h-23,21,19,ink);Text(x+w-25,y+h-23,21,19,"M",12,gold,true);
        Markers(panel,bounds,true);
    }
    void LabelPlace(string id,string ar,string en,float x,float z,float width,Vector2 me,Vector2 goal){
        Vector2 p=Plot(new Vector2(x,z)+(id==null?Vector2.zero:Ground(Find(id).position)));
        var tag=new Rect(p.x-width/2,p.y-19,width,38);
        if(tag.xMin<3||tag.yMin<3||tag.xMax>PlanWidth-3||tag.yMax>PlanHeight-3)return;
        float Gap(Vector2 v)=>Vector2.Distance(v,new Vector2(Clamp(v.x,tag.xMin,tag.xMax),Clamp(v.y,tag.yMin,tag.yMax)));
        if(Gap(me)<24||Gap(goal)<21)return;
        Box(tag.x,tag.y,width,38,new Color(.025f,.042f,.049f,.68f));
        Logo("Plan"+ar,tag.x+4,tag.y+1,width-8,20,paper);
        Text(tag.x,tag.y+20,width,17,en,11,paper,true);
    }
    void DrawPlan(){
        Box(-Left,-Top,1280+Left*2,720+Top*2,new Color(.012f,.02f,.025f,.74f));
        const float x=MapX,y=MapY;
        var bounds=Coverage(center,PlanWidth/Ppm,PlanHeight/Ppm);
        Box(x-10,y-49,PlanWidth+20,PlanHeight+97,rim);
        Box(x-1,y-1,PlanWidth+2,PlanHeight+2,paper);
        Text(x+4,y-43,260,37,"EL MARSA    /    05:17",16,paper);
        Logo("PlanTitle",x+301,y-39,252,27,paper);
        Text(x+PlanWidth-250,y-43,253,37,Rescued?"FERRY   /   BOARD TOGETHER":"CUSTOMS   /   FREE HESHAM",14,gold,true);
        var screen=GUI.matrix;
        GUI.matrix=screen*Matrix4x4.Translate(new Vector3(x,y,0));
        var panel=new Rect(0,0,PlanWidth,PlanHeight);
        Aerial(panel,bounds);
        var me=Plot(Ground(Find("Player").position));var goal=Plot(Ground(Objective.position));
        if(placeNames){
            LabelPlace("Market","Market","MARKET",-13,0,91,me,goal);
            LabelPlace("Mill","Mill","SPINNING MILL",0,0,110,me,goal);
            LabelPlace("Payroll","Scale","WEIGH STATION",0,16,120,me,goal);
            LabelPlace("VanDoor","Yard","CUSTOMS",0,-27,100,me,goal);
            LabelPlace("Ferry","Ferry","FERRY",-18,25,96,me,goal);
            LabelPlace(null,"Rail","CROSSING",-106,-84,86,me,goal);
            LabelPlace(null,"Bridge","OVERPASS",-49,-84,85,me,goal);
            LabelPlace(null,"Nile","NILE",216,-38,59,me,goal);
            LabelPlace(null,"Corniche","CORNICHE",80,92,90,me,goal);
        }
        Box(9,9,27,27,ink);Text(9,9,27,27,"N",16,paper,true);
        float metres=zoom>=2?20:50;
        float bar=metres*Ppm;
        Box(9,PlanHeight-36,bar+60,27,ink);
        Box(18,PlanHeight-23,bar,2,paper);
        Box(18,PlanHeight-28,2,8,paper);Box(16+bar,PlanHeight-28,2,8,paper);
        Text(25+bar,PlanHeight-36,42,27,metres==20?"20 m":"50 m",13,paper);
#if FERRY_QA || UNITY_EDITOR
        if(Input.GetKey(KeyCode.F8))foreach(string id in new[]{"CarStart","Market","Mill","VanDoor","Ferry","Payroll"}){
            var p=Plot(Ground(Find(id).position));if(panel.Contains(p)){Box(p.x-7,p.y,14,2,gold);Box(p.x,p.y-7,2,14,gold);}
        }
#endif
        Markers(panel,bounds,false);
        GUI.matrix=screen;
        float line=y+PlanHeight+23;
        Dot("PlanDot",new(x+11,line),11,playerInk);Text(x+24,line-13,53,26,"YOU",12,paper);
        Destination(new(x+82,line),false,.48f);Text(x+97,line-13,70,26,Rescued?"FERRY":"VAN",12,paper);
        Text(x+166,line-13,565,26,"WHEEL  Zoom      DRAG  Pan      C  Center      HOME  Overview      L  Labels",13,paper);
        Text(x+716,line-13,146,26,closing?"Release controls":"M  /  ESC   Close",14,gold,true);
    }
}
}
