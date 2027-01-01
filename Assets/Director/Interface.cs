using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;
using static Harameya.FilmLink;
using Pad=UnityEngine.InputSystem.Gamepad;
namespace Harameya.Film {
public partial class Director {
 readonly Color paper=new Color32(247,237,206,255),gold=new Color32(254,180,65,255),ink=new Color32(7,14,16,244);
 readonly Dictionary<string,Texture2D> images=new();
 GUIStyle type; Vector3 mouse;
 string[] Rows(){
    if(panel==1)return new[]{"01    THE LAST FERRY","BACK"};
    if(panel==2)return new[]{"SUBTITLES","FIELD OF VIEW","CAMERA MOTION","LIGHT PULSES","SCORE","ATMOSPHERE","DIALOGUE","WORLD DETAIL","BACK"};
    if(panel==3)return new[]{"BACK"};
    if(failed)return new[]{"RETRY CHECKPOINT","MAIN MENU"};
    if(Paused)return HaveSave?new[]{"RESUME","RETRY CHECKPOINT","SETTINGS","MAIN MENU"}:new[]{"RESUME","SETTINGS","MAIN MENU"};
    if(Stage==Phase.Results)return new[]{"PLAY AGAIN","MAIN MENU"};
    return HaveSave?new[]{"NEW GAME","CONTINUE","MISSION SELECT","SETTINGS","CREDITS","QUIT"}:new[]{"NEW GAME","MISSION SELECT","SETTINGS","CREDITS","QUIT"};
 }
 void ReadSettings(){
    quality=Clamp(PlayerPrefs.GetInt(profile+"Detail",1),0,2);
    subtitles=Clamp(PlayerPrefs.GetInt(profile+"Sub",0),0,2);
    fov=PlayerPrefs.GetFloat(profile+"Fov",70);
    motion=PlayerPrefs.GetFloat(profile+"Motion",1);flashes=PlayerPrefs.GetFloat(profile+"Light",1);
    scoreGain=PlayerPrefs.GetFloat(profile+"Score",.72f);weatherGain=PlayerPrefs.GetFloat(profile+"Rain",.62f);voiceGain=PlayerPrefs.GetFloat(profile+"Voice",1);
 }
 void Pick(int d=1){
    Click();var key=Rows()[row];
    switch(key){
        case "RESUME":Pause(false);return;
        case "01    THE LAST FERRY":case "NEW GAME":case "PLAY AGAIN":Load();return;
        case "CONTINUE":case "RETRY CHECKPOINT":Load(true);return;
        case "MAIN MENU":Load(false,true);return;
        case "MISSION SELECT":if(!prints[0])ContactPrints();panel=1;break;
        case "SETTINGS":panel=2;break;
        case "CREDITS":panel=3;break;
        case "BACK":panel=0;break;
        case "QUIT":Application.Quit();return;
        default:
            float Cycle(float x)=>Clamp01(Round(x*10+d)*.1f);
            switch(row){
                case 0:subtitles=(subtitles+3+d)%3;break;
                case 1:fov=Clamp(fov+5*d,55,95);break;
                case 2:motion=1-motion;break;
                case 3:flashes=1-flashes;break;
                case 4:scoreGain=Cycle(scoreGain);break;
                case 5:weatherGain=Cycle(weatherGain);break;
                case 6:voiceGain=Cycle(voiceGain);break;
                case 7:quality=(quality+d+3)%3;break;
            }
            ApplyOptions();PlayerPrefs.SetInt(profile+"Detail",quality);
            PlayerPrefs.SetInt(profile+"Sub",subtitles);PlayerPrefs.SetFloat(profile+"Fov",fov);
            PlayerPrefs.SetFloat(profile+"Motion",motion);PlayerPrefs.SetFloat(profile+"Light",flashes);
            PlayerPrefs.SetFloat(profile+"Score",scoreGain);PlayerPrefs.SetFloat(profile+"Rain",weatherGain);
            PlayerPrefs.SetFloat(profile+"Voice",voiceGain);PlayerPrefs.Save();return;
    }
    row=0;
 }
 float Scale=>Min(Screen.width/1280f,Screen.height/720f);
 float Left=>(Screen.width/Scale-1280)*.5f;
 float Top=>(Screen.height/Scale-720)*.5f;
 int StartY=>panel==2?196:panel==1?451:panel==3?523:failed?380:Stage==Phase.Results?455:Paused?275:300;
 void Navigate(){
    if(review)return;
    var p=Pad.current;
    var n=Rows().Length;
    bool Key(KeyCode k)=>Input.GetKeyDown(k);
    if(Key(KeyCode.DownArrow)||Key(KeyCode.S)||p?.dpad.down.wasPressedThisFrame==true)row=(row+1)%n;
    if(Key(KeyCode.UpArrow)||Key(KeyCode.W)||p?.dpad.up.wasPressedThisFrame==true)row=(row+n-1)%n;
    var m=Input.mousePosition;
    if(m!=mouse||Input.GetMouseButtonDown(0)){
        mouse=m;float x=m.x/Scale-Left,y=(Screen.height-m.y)/Scale-Top;
        var i=FloorToInt((y-StartY)/48);
        if(x>=85&&x<548&&i>=0&&i<n){row=i;if(Input.GetMouseButtonDown(0)){Pick(x<435&&panel==2&&row<8?-1:1);return;}}
    }
    if(panel==2&&row<8&&(Key(KeyCode.LeftArrow)||p?.dpad.left.wasPressedThisFrame==true)){Pick(-1);return;}
    if(Key(KeyCode.Return)||p?.buttonSouth.wasPressedThisFrame==true||panel==2&&row<8&&(Key(KeyCode.RightArrow)||p?.dpad.right.wasPressedThisFrame==true))Pick();
    if(p?.buttonEast.wasPressedThisFrame==true){if(panel!=0)panel=row=0;else if(Paused&&!failed)Pause(false);}
 }
 void Box(float x,float y,float w,float h,Color c){
    GUI.color=c;GUI.DrawTexture(new(x,y,w,h),Texture2D.whiteTexture);GUI.color=Color.white;
 }
 void Text(float x,float y,float w,float h,string s,int size,Color c,bool center=false){
    type??=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,padding=new RectOffset(),clipping=TextClipping.Clip};
    type.fontSize=size;type.alignment=center?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft;
    type.normal.textColor=c;GUI.Label(new Rect(x,y,w,h),s,type);
 }
 void Logo(string id,float x,float y,float w,float h,Color tint){
    if(!images.TryGetValue(id,out var tex))images[id]=tex=Resources.Load<Texture2D>("Ferry/"+id);
    if(tex){GUI.color=tint;GUI.DrawTexture(new Rect(x,y,w,h),tex,ScaleMode.ScaleToFit);GUI.color=Color.white;}
 }
 void OnGUI(){
    if(Event.current.type!=EventType.Repaint)return;
    var old=GUI.matrix;
    GUI.matrix=Matrix4x4.TRS(new Vector3(Left,Top)*Scale,Quaternion.identity,Vector3.one*Scale);
    if(busy){Box(-Left,-Top,1280+Left*2,720+Top*2,ink);Text(92,594,800,45,"LOADING     /     THE LAST FERRY",17,gold);}
    else if(Paused||Stage==Phase.Menu||Stage==Phase.Results)DrawMenu();
    else DrawStory();
    GUI.matrix=old;
 }
 void DrawMenu(){
    bool home=Stage==Phase.Menu&&!Paused;
    if(!home)Box(-Left,-Top,1280+2*Left,720+2*Top,new Color(0,.026f,.04f,.73f));
    for(int i=0;i<100;i++){
        float w=(925+Left)/100;
        Box(-Left+w*i,-Top,w+.01f,720+Top*2,new Color(.012f,.041f,.049f,.94f*(1-SmoothStep(0,1,InverseLerp(25,100,i)))));
    }
    Box(96,55,24,4,gold);
    Text(132,44,660,26,"EL  MARSA     /     DECEMBER  2006                                      05 : 17",13,paper);
    if(panel==0&&home){
        float h=SmoothStep(0,1,Time.unscaledTime*1.6f);
        Logo("Title",90,84,448,100,new Color(1,.947f,.808f,h));
        Logo("Latin",97,186,439,62,new Color(1,.69f,.24f,h));
    }else{
        string title=panel==1?"MISSION SELECT":panel==2?"SETTINGS":panel==3?"CREDITS":failed?(timer<=0&&Rescued?"FERRY DEPARTED":"ZIAD DOWN"):Paused?"PAUSED":"ACROSS THE RIVER";
        Text(93,92,880,70,title,42,paper);
        if(panel==1){
            Logo("Job",90,185,300,76,gold);
            Text(96,288,620,40,"Intercept the convoy at the railway crossing.",21,paper);
            int past=PlayerPrefs.GetInt(saveKey+".last");
            Text(96,329,620,38,past==0?"A payroll case. Three thieves. One last crossing.":((past&2)>0?"LAST RUN    /    HESHAM AND THE CASE":"LAST RUN    /    HESHAM ONLY")+((past&4)>0?"    /    ALARM":"    /    QUIET"),16,gold);
            for(int i=0;i<3;i++){
                var tex=prints[i];
                if(tex){Box(96+i*162,365,156,79,paper);GUI.DrawTexture(new(99+i*162,368,150,73),tex,ScaleMode.ScaleAndCrop);}
            }
        }else if(panel==3){
            Text(96,200,640,230,"WARSHA    /    THE LAST FERRY\n\nZIAD    •    SEIF    •    GOMAA    •    HESHAM\n\nDIRECTION    /    TEAM WARSHA\nORIGINAL SCORE    /    SOUND\n"+(rehearsal?"BLOCKING REHEARSAL    /    TEMPORARY CAST":""),19,paper);
        }else if(Paused&&panel==0&&!failed&&Stage==Phase.Play){
            Text(96,166,780,42,Rescued?"Get Hesham to the ferry. Head east along the river.":"Find Hesham at the customs yard. Hold E at the rear doors.",18,gold);
            Text(96,212,800,32,CaseTaken?"Payroll secured. Press X to stow it.":"Optional payroll case at the customs scale by the river.",16,paper);
            var destination=Find(Rescued?"Ferry":"VanDoor");
            if(destination&&Find("Player")){
                var delta=destination.position-Find("Player").position;
                float angle=Vector3.SignedAngle(Vector3.ProjectOnPlane(cam.transform.forward,Vector3.up),Vector3.ProjectOnPlane(delta,Vector3.up),Vector3.up);
                string side=Abs(angle)<13?"AHEAD":Abs(angle)>160?"BEHIND":angle>0?"RIGHT":"LEFT";
                Text(540,277,620,41,$"{(Rescued?"FERRY":"VAN")}     /     {RoundToInt(delta.magnitude)} m    {side}",19,gold);
            }
            Text(96,490,860,39,"SHIFT   Run      CTRL   Crouch      SPACE   Vault      E   Use / Drive      Q   Tools      F   Use tool",16,paper);
            Text(96,538,860,39,"1–3   Weapons      R   Reload      H   Lights      B   Wipers      SPACE   Handbrake",16,paper);
        }else if(Stage==Phase.Results&&panel==0){
            Text(96,196,840,96,CaseTaken?"You brought Hesham home with the money.\nSeif counts it twice. Gomaa won't look at him.":"You left the money for Hesham.\nSeif rides home in silence.",23,paper);
            Text(96,312,730,48,$"{FloorToInt(elapsed/60):00}:{(int)elapsed%60:00}     /     {(Alarm?"ALARM RAISED":"UNDETECTED")}     /     {(CaseTaken?"PAYROLL TAKEN":"CASE LEFT BEHIND")}",17,gold);
        }
    }
    string[] choices=Rows();
    for(int i=0;i<choices.Length;i++){
        bool active=i==row;int y=StartY+i*48;
        if(active){Box(95,y+6,4,32,gold);Box(101,y+6,445,32,new Color(1,.67f,.21f,.085f));}
        Text(112,y,38,44,(i+1).ToString("00"),12,active?gold:new Color(.59f,.63f,.61f));
        Text(154,y,395,44,choices[i],19,active?gold:paper);
        if(panel==2&&i<8){
            var value=i switch{0=>new[]{"ARABIC","ENGLISH","OFF"}[subtitles],1=>fov.ToString(),2=>motion>0?"FULL":"LOW",3=>flashes>0?"FULL":"LOW",7=>new[]{"LOW","MEDIUM","HIGH"}[quality],_=>Round((i==4?scoreGain:i==5?weatherGain:voiceGain)*100)+"%"};
            Text(345,y,182,44,"<    "+value+"    >",15,active?gold:paper,true);
        }
    }
    Box(96,633,445,1,new Color(1,.9f,.69f,.34f));
    Text(96,644,540,26,panel==2?"LEFT / RIGHT    ADJUST             ESC    BACK":"UP / DOWN    BROWSE             ENTER    SELECT",13,paper);
    Text(973,644,260,26,rehearsal?"01    /    DIRECTOR REHEARSAL":"01    /    THE LAST FERRY",13,gold);
 }
 void DrawStory(){
    if(Stage==Phase.Play){
        string goal=Rescued?"Reach the ferry with Hesham":exited?"Find Hesham in the customs yard":rehearsal?"E    Open the passenger door":"Get out at the crossing";
        Box(42,41,415,74,ink);Box(42,41,4,74,gold);
        Text(62,48,395,23,"01    /    THE LAST FERRY",13,gold);
        Text(62,72,395,35,goal,19,paper);
        if(Rescued){
            Box(1015,41,225,48,ink);
            Text(1015,41,225,48,warning>0?"LAST CALL":$"FERRY      {(int)timer/60:00}:{(int)timer%60:00}",19,timer<30?Color.red:gold,true);
        }
        if(noticeAge>0)Text(0,134,1280,40,notice,18,gold,true);
    }else{
        float bar=Stage==Phase.Intro?76*(1-SmoothStep(0,1,InverseLerp(54,59,ShotTime))):76;
        Box(-Left,-Top,1280+Left*2,Top+bar,Color.black);Box(-Left,720-bar,1280+Left*2,Top+bar,Color.black);
        if(fade>0)Box(-Left,-Top,1280+Left*2,720+Top*2,new Color(0,0,0,fade));
        if(Stage==Phase.Intro){
            if(ShotTime>7&&ShotTime<12)Text(73,542,600,59,"FREIGHT OFFICE     /     SIX HOURS EARLIER",16,paper);
            if(ShotTime>15&&ShotTime<18)Text(73,542,610,59,"EL MARSA     /     05 : 17",19,paper);
            if(ShotTime<4||skip>0){Text(1066,654,200,38,"HOLD SPACE     SKIP",13,paper);Box(1066,694,149*Clamp01(skip/.75f),3,gold);}
        }
    }
    if(line>0&&subtitles!=2){
        Box(285,554,710,83,new Color(0,0,0,.74f));Text(290,557,700,24,cast[line],14,gold,true);
        if(subtitles==0)Logo("Line"+line.ToString("00"),318,583,644,43,paper);
        else Text(288,580,704,48,words[line],23,paper,true);
    }
 }
}
}
