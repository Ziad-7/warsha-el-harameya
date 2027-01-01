using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Harameya.FilmLink;
using Pad = UnityEngine.InputSystem.Gamepad;

namespace Harameya.Film {
public partial class Director {
    const float PlanWidth=864, PlanHeight=594, MapX=46, MapY=75;
    readonly Color blue=new Color32(23,61,79,255), red=new Color32(163,49,29,255);
    readonly Color stock=new Color32(228,218,182,255);
    readonly List<(Vector2 a,Vector2 b,float width)> streets=new();
    readonly List<(Vector2 center,Vector2 size,float angle)> blocks=new();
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
        oldTime=Time.timeScale;oldAudio=AudioListener.pause;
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

    static bool OnSheet(Vector2 p)=>Abs(p.x)<=250&&Abs(p.y)<=175;
    void TracePlan(){
        streets.Clear();blocks.Clear();
        var roads=Find("MapStreets");
        if(roads)foreach(Transform road in roads){
            // Consecutive vertices only. Never bridge malformed samples or close an open street.
            for(int i=1;i<road.childCount;i++){
                var a=Ground(road.GetChild(i-1).position);var b=Ground(road.GetChild(i).position);
                if(OnSheet(a)&&OnSheet(b)&&(a-b).sqrMagnitude>.04f)streets.Add((a,b,10));
            }
        }
        if(streets.Count==0){
            streets.Add((new(-234,-115),new(186,-115),12));
            streets.Add((new(-225,72),new(189,72),12));
            foreach(int x in new[]{-152,76,148})streets.Add((new(x,-121),new(x,78),12));
            streets.Add((new(44,35),new(44,69),14));
            streets.Add((new(-110,-36),new(-110,72),26));
            streets.Add((new(5,-109),new(5,-41),36));
            streets.Add((new(18,18),new(70,18),44));
        }
        var lots=Find("MapBlocks");
        if(lots)foreach(Transform t in lots){
            var p=Ground(t.position);var size=Ground(t.localScale);
            if(OnSheet(p)&&size.x>.1f&&size.y>.1f&&size.x<=480&&size.y<=330&&float.IsFinite(t.eulerAngles.y))
                blocks.Add((p,size,t.eulerAngles.y));
        }
        if(blocks.Count!=0)return;
        void Lot(float x,float z,float w,float d)=>blocks.Add((new(x,z),new(w,d),0));
        for(int x=-195;x<=145;x+=19)if(x<=-104||x>=-84)Lot(x,-136,17,12);
        foreach(int x in new[]{-195,-177,-134,94,112,130})Lot(x,-96,16,12);
        Lot(-64,-72,18,16);Lot(-40,-72,16,14);Lot(-62,18,18,20);Lot(-38,26,14,16);
        Lot(112,-66,28,18);Lot(112,-34,26,20);Lot(112,4,24,18);Lot(112,38,28,16);
        Lot(172,18,14,22);Lot(172,-24,14,24);Lot(172,102,14,18);
    }

    static Matrix4x4 RotateLocal(Vector2 pivot,float degrees){
        Vector3 p=pivot;
        return GUI.matrix*Matrix4x4.TRS(p,Quaternion.Euler(0,0,degrees),Vector3.one)*Matrix4x4.Translate(-p);
    }
    void Patch(Vector2 p,float w,float h,Color c,float angle=0){
        var matrix=GUI.matrix;
        if(angle!=0)GUI.matrix=RotateLocal(p,angle);
        Box(p.x-w/2,p.y-h/2,w,h,c);
        GUI.matrix=matrix;
    }
    void Stroke(Vector2 a,Vector2 b,float width,Color color){
        var d=b-a;
        if(Abs(d.x)<.001f)Patch((a+b)/2,width,Abs(d.y),color);
        else if(Abs(d.y)<.001f)Patch((a+b)/2,Abs(d.x),width,color);
        else Patch((a+b)/2,d.magnitude,width,color,Atan2(d.y,d.x)*Rad2Deg);
    }
    void Tag(string ar,string en,float x,float z,float width){
        var p=Plot(new(x,z));
        if(p.x<-width||p.x>PlanWidth+width||p.y<-25||p.y>PlanHeight+25)return;
        Patch(p,width,44,stock);
        Logo("Plan"+ar,p.x-width/2+4,p.y-21,width-8,22,blue);
        Text(p.x-width/2,p.y+1,width,20,en,12,blue,true);
    }
    void You(Vector2 p,float angle){
        var matrix=GUI.matrix;
        GUI.matrix=RotateLocal(p,angle);
        Logo("PlanTip",p.x-10,p.y-24,20,18,Color.white);
        Logo("PlanTip",p.x-8,p.y-22,16,16,blue);
        GUI.matrix=matrix;
        Logo("PlanDot",p.x-10,p.y-10,20,20,Color.white);
        Logo("PlanDot",p.x-7,p.y-7,14,14,blue);
    }
    void Destination(Vector2 p,bool near){
        int r=near?29:18;
        Logo("PlanRing",p.x-r-1,p.y-r-1,2*r+2,2*r+2,stock);
        Logo("PlanRing",p.x-r,p.y-r,2*r,2*r,red);
        if(!near)Logo("PlanDot",p.x-4,p.y-4,8,8,red);
    }
    void SolidSurround(){
        Color border=new Color32(7,14,16,255);
        Box(-Left,-Top,1280+Left*2,20+Top,border);Box(-Left,700,1280+Left*2,20+Top,border);
        Box(-Left,20,24+Left,680,border);Box(1256,20,24+Left,680,border);
        Box(24,20,1232,55,stock);Box(24,669,1232,31,stock);
        Box(24,75,22,594,stock);Box(910,75,346,594,stock);
    }
    void DrawPlan(){
        Box(MapX,MapY,PlanWidth,PlanHeight,stock);
        // Keep everything, including the heading pivot, in sheet coordinates until final scaling.
        var screenMatrix=GUI.matrix;
        GUI.matrix=screenMatrix*Matrix4x4.Translate(new Vector3(MapX,MapY,0));
        var faint=new Color32(31,68,82,38);
        for(int i=-200;i<=200;i+=50)Stroke(Plot(new(i,-165)),Plot(new(i,165)),1,faint);
        for(int i=-150;i<=150;i+=50)Stroke(Plot(new(-240,i)),Plot(new(240,i)),1,faint);
        Patch(Plot(new(216,0)),48*Ppm,330*Ppm,new Color32(137,180,182,255));
        Stroke(Plot(new(192,-165)),Plot(new(192,165)),2,blue);
        foreach(var lot in blocks)Patch(Plot(lot.center),lot.size.x*Ppm,lot.size.y*Ppm,new Color32(144,151,133,255),lot.angle);
        foreach(var road in streets)Stroke(Plot(road.a),Plot(road.b),road.width*Ppm+3,blue);
        foreach(var road in streets)Stroke(Plot(road.a),Plot(road.b),road.width*Ppm,new Color32(251,244,214,255));
        Stroke(Plot(new(184,72)),Plot(new(218,72)),13*Ppm,blue);
        Stroke(Plot(new(184,72)),Plot(new(218,72)),11*Ppm,stock);
        for(int i=-165;i<=165;i+=5)Stroke(Plot(new(-98,i)),Plot(new(-90,i)),2,blue);
        foreach(int x in new[]{-96,-92})Stroke(Plot(new(x,-165)),Plot(new(x,165)),2,blue);
        Patch(Plot(new(-56,-115)),6*Ppm,26*Ppm,blue);
        void PlaceName(string key,string ar,string en,float dx,float dz,float w){
            var anchor=Ground(Find(key).position);
            Tag(ar,en,anchor.x+dx,anchor.y+dz,w);
        }
        PlaceName("Market","Market","MARKET",-11,-11,104);
        PlaceName("Mill","Mill","SPINNING MILL",0,0,120);
        PlaceName("Payroll","Scale","WEIGH STATION",0,21,130);
        PlaceName("VanDoor","Yard","CUSTOMS",-7,-28,111);
        PlaceName("Ferry","Ferry","FERRY",-28,25,102);
        Tag("Nile","NILE",216,-38,61);
        Tag("Rail","CROSSING",-111,-85,104);Tag("Bridge","OVERPASS",-49,-85,92);
        Tag("Corniche","CORNICHE",88,94,106);
        foreach(float x in new[]{288,576}){
            Box(x-6,0,6,594,new Color(0,0,0,.042f));Box(x,0,3,594,new Color(1,1,1,.18f));
        }
        Text(13,10,50,21,"N",17,blue,true);Box(37,33,2,29,blue);Box(32,33,12,2,blue);
        float bar=50*Ppm;Patch(new(42+bar/2,566),bar+40,42,stock);
        Box(42,563,bar,4,blue);Box(42,558,2,10,blue);Box(42+bar-2,558,2,10,blue);
        Text(42,566,105,18,"50 m",13,blue);
#if FERRY_QA || UNITY_EDITOR
        if(Input.GetKey(KeyCode.F8))foreach(string id in new[]{"CarStart","Market","Mill","VanDoor","Ferry","Payroll"}){
            var p=Plot(Ground(Find(id).position));Patch(p,13,2,red);Patch(p,2,13,red);
        }
#endif
        var me=Plot(Ground(Find("Player").position));var target=Plot(Ground(Objective.position));
        Destination(target,Vector2.Distance(me,target)<34);You(me,bearing);
        GUI.matrix=screenMatrix;
        // Rotated IMGUI primitives clip in local space, so mask the four margins last.
        SolidSurround();
        Box(MapX-3,MapY-3,870,2,blue);Box(MapX-3,MapY+595,870,2,blue);
        Box(MapX-3,MapY-1,2,596,blue);Box(MapX+865,MapY-1,2,596,blue);
        Box(35,30,1210,2,blue);Box(35,688,1210,1,blue);
        Text(47,33,655,38,"EL MARSA     /     PORT & RAILWAYS                                     DEC   2006",16,blue);
        Text(781,33,140,38,"SHEET   01   B",14,red);
        Logo("PlanTitle",933,63,275,54,blue);
        Text(944,125,285,27,"MUNICIPAL STREET PLAN",18,blue);
        Box(944,170,267,2,blue);
        You(new(966,217),30);Text(1001,194,221,42,"Your position",18,blue);
        Destination(new(966,266),false);Text(1001,244,231,44,Rescued?"Ferry landing":"Prison van",18,red);
        Text(944,304,285,66,Rescued?"Get Hesham aboard\nthe last ferry.":"Free Hesham from the van\nin the customs yard.",18,blue);
        Box(944,393,267,1,blue);
        Text(944,412,146,131,"WHEEL   /   +  −\nDRAG   /   WASD\nC\nHOME",16,blue);
        Text(1100,412,137,131,"Zoom\nPan\nLocate me\nWhole sheet",16,blue);
        Logo("PlanStamp",1110,546,107,107,new Color(red.r,red.g,red.b,.78f));
        Text(944,599,172,69,closing?"Release controls":"M   /   ESC\nFold map",16,blue);
    }
}
}
