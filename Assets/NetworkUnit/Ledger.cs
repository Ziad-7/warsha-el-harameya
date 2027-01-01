using UnityEngine;
using System;
namespace Harameya.Online{
 public sealed partial class CrewSession{
  static readonly Color Ivory=new(1,.91f,.69f), Ink=new(.05f,.108f,.11f,.96f),Teal=new(.11f,.31f,.3f),Gold=new(.97f,.63f,.26f);
  Font font;
  GUIStyle text,button,field;
  float width,height;
  void Fill(Rect box,Color c){GUI.color=c;GUI.DrawTexture(box,Texture2D.whiteTexture);GUI.color=Color.white;}
  void Label(float x,float y,string value,int size=17,bool gold=false,float w=500){
   text.fontSize=size;text.normal.textColor=gold?Gold:Ivory;
   GUI.Label(new Rect(x,y,w,size+14),value,text);
  }
  bool Btn(float x,float y,float w,string value,bool active=false){
   var box=new Rect(x,y,w,36);
   Fill(box,active?Gold:Teal);
   button.normal.textColor=active?Ink:Ivory;
   return GUI.Button(box,value,button);
  }
  void Card(float x,float y,float w,float h){
   Fill(new Rect(x,y,w,h),Ink);Fill(new Rect(x,y,5,h),Gold);
  }
  void Menu(){
   float x=48,y=(height-612)/2;
   Card(x,y,526,612);x+=25;y+=17;
   Label(x,y,"EL MARSA    /    PORT AUTHORITY     •     05:17",15,true);
   Label(x,y+29,"The Second Manifest",32);
   Label(x,y+80,"CREW LEDGER     /     "+Names[selected],18,true);
   if(!inside){
    GUI.enabled=!pending;
    for(int i=0;i<7;i++)if(Btn(x+120*(i%4),y+118+42*(i/4),112,Names[i],selected==i)){selected=i;ticket="";}
    Label(x,y+209,"PRIVATE IPv4   /   host binds here, friends join here",15);
    address=GUI.TextField(new Rect(x,y+244,471,36),address,15,field);
    Label(x,y+290,"INVITATION    /    Only needed to join",15);
    secret=GUI.PasswordField(new Rect(x,y+324,471,36),secret,'*',22,field);
    if(Btn(x,y+378,228,"F1    Host room",true))Connect(true);
    if(Btn(x+240,y+378,231,"F2    Join room"))Connect(false);
    GUI.enabled=true;
    Label(x,y+428,pending?"Checking invitation…":error!=""?error:"Use a trusted LAN or encrypted private tunnel.",15,true);
    Label(x,y+468,"PgUp / PgDn    Portrait         Voice starts off.",15);
    if(pending&&Btn(x,y+530,220,"Cancel"))ResetRoom("");
   }else{
    for(int i=0;i<4;i++)Fill(new Rect(x,y+121+42*i,470,36),new Color(.12f,.23f,.22f));
    int row=0;
    foreach(var m in members.Values){
     Label(x+12,y+123+42*row,(m.id==local?"YOU   ":"")+m.Name,17);
     Label(x+326,y+123+42*row++,!m.online?"Reserved":m.ready?"Ready":"Waiting",16,m.ready);
    }
    Label(x,y+293,round==Round.Won?"SIGNED AND RELEASED":round==Round.Lost?"DEPARTURE MISSED":"Read together. Match the seal. Release the ferry.",17,true);
    if(host){
     if(Btn(x,y+337,147,showCode?"Hide invite":"Reveal invite"))showCode=!showCode;
     if(Btn(x+157,y+337,165,"Renew invite")){secret=Token();expiry=Now+900;}
     Label(x+333,y+337,Mathf.Max(0,(int)(expiry-Now))+" s left",15);
     if(showCode)GUI.TextField(new Rect(x,y+384,470,37),secret,field);
     else Label(x,y+388,"Share the private address and invite separately.",15);
     GUI.enabled=Ready;
     if(Btn(x,y+437,470,Ready?"Start operation    /    Enter":"Waiting for two ready clerks",Ready))Request(Order.Start);
     GUI.enabled=true;
    }else if(Me!=null&&Btn(x,y+437,470,Me.ready?"Ready   /   Cancel":"Ready   /   Enter",!Me.ready))Request(Order.Ready);
    if(Btn(x,y+530,220,"Disconnect"))ResetRoom("");
   }
   if(Btn(x+251,y+530,220,"Leave to title"))Leave();
   if(Btn(x+336,y+77,135,"Test bell"))AudioSource.PlayClipAtPoint(alarmClip,view.transform.position,.4f);
  }
  void Options(){
   float x=width/2-245,y=height/2-269;Card(x,y,490,538);x+=18;y+=15;
   Label(x,y,"CREW RADIO    /    live session",21,true);
   if(Btn(x,y+51,214,enabledMic?"Mic armed":"Text only",enabledMic)){
    FlushVoice();devices=Microphone.devices;enabledMic=!enabledMic&&devices.Length>0;
    if(devices.Length==0){notice="No microphone found";noticeEnd=Now+3;}
   }
   if(Btn(x+224,y+51,224,muteAll?"Unmute all":"Mute all")){muteAll=!muteAll;FlushVoice();}
   if(Btn(x,y+98,448,devices.Length==0?"Find input devices":devices[device%devices.Length])){
    devices=Microphone.devices;if(devices.Length>0)device=(device+1)%devices.Length;
   }
   if(Btn(x,y+146,214,"Push to talk    /    "+ptt))ptt=ptt==KeyCode.T?KeyCode.V:KeyCode.T;
   GUI.enabled=enabledMic&&!muteAll;
   if(Btn(x+224,y+146,224,"Local check   /   3 s")){panel=false;monitor=true;micCheck=Now+3;}
   GUI.enabled=true;
   Label(x,y+191,"Incoming volume",16);volume=GUI.HorizontalSlider(new Rect(x+183,y+204,260,19),volume,0,1);
   int i=0;
   foreach(var m in members.Values)if(m!=Me&&m.online){
    if(Btn(x,y+230+i++*41,448,(m.muted?"Unmute   ":"Mute   ")+m.Name)){m.muted=!m.muted;Silence(m);}
   }
   Label(x,y+355,"Time keeps running while this ledger is open.",15);
   if(host&&Btn(x,y+397,448,"Return crew to lobby"))Request(Order.Restart);
   if(Btn(x,y+455,214,"Back   /   Esc"))panel=false;
   if(Btn(x+224,y+455,224,"Leave"))Leave();
  }
  void Tag(Vector3 p,string title,float range){
   if((view.transform.position-p).sqrMagnitude>range*range||Blocked(view.transform.position,p))return;
   var screen=view.WorldToViewportPoint(p);
   if(screen.z<0||screen.x<0||screen.x>1||screen.y<0||screen.y>1)return;
   float x=screen.x*width,y=(1-screen.y)*height;if(y>height-67)return;
   text.fontSize=16;float w=text.CalcSize(new GUIContent(title)).x+20;
   Card(x-w*.5f,y-16,w,32);Label(x-w*.5f+10,y-16,title,16);
  }
  void PlayHud(){
   int at=Target(Me);
   string objective=round==Round.Search?(reader==0?"Read the office copy":reader==local?"Tell your partner the dispatch mark":"Match the shipping copy"):
    carrier==0?"Collect the dropped papers":carrier==local?"Carry the papers onto the ramp":"Operate the release beside the ramp";
   Card(23,22,427,87);Label(42,31,"02    /    THE SECOND MANIFEST",15,true);Label(42,65,Count<2?"Waiting for a second clerk":objective,18);
   Card(width-159,22,135,55);Label(width-142,30,TimeSpan.FromSeconds(Mathf.Max(0,clock)).ToString(@"mm\:ss"),24,true);
   foreach(var m in members.Values)if(m.online&&m!=Me&&m.motor)Tag(m.pos+Vector3.up*2,m.Name+(Speaking(m)?"   )))":""),12);
   if(round==Round.Search){
    Tag(dispatch+Vector3.up*1.96f,"OFFICE COPY",16);
    for(int j=0;j<3;j++)Tag(crates[j]+Vector3.up*1.19f,Marks[j],11);
    if(known>=0&&known<3){
     Fill(new Rect(23,119,269,91),Ivory);text.fontSize=17;text.normal.textColor=Ink;
     GUI.Label(new Rect(39,128,240,30),"DISPATCH   /   05:17",text);text.fontSize=27;GUI.Label(new Rect(39,155,240,48),Marks[known],text);
    }
   }else{
    Tag(lever+Vector3.up*1.74f,"RELEASE",19);Tag(dock+Vector3.up,"RAMP",22);
    if(carrier==0)Tag(paper+Vector3.up,"MANIFEST",20);
    Card(23,115,405,41);Label(38,119,"North to the river, then east   /   M  Bearings",16);
   }
   string hint=at switch{0=>"E   Read dispatch",1 or 2 or 3=>"E   Check "+Marks[at-1],4=>"E   Take papers",5=>"E   Release ferry",_=>carrier==local?"G   Drop for a teammate":""};
   if(Now<noticeEnd)hint=notice;
   if(hint!=""){Card(width/2-245,height-155,490,39);Label(width/2-230,height-153,hint,16,true);}
   Card(22,height-57,680,40);Label(40,height-54,monitor?"LOCAL CHECK   /   Nothing sent":Now<txUntil?"●  TRANSMITTING":"Y   Nearby      P   Private      M   Bearings      Esc   Crew      "+(enabledMic&&!muteAll?ptt+"   Talk":"Mic off"),16,true);
   if(Now<textUntil){
    int i=0;foreach(string line in recent){
     float top=height-230-76*i++;Card(22,top,580,67);text.normal.textColor=Ivory;text.fontSize=16;text.wordWrap=true;GUI.Label(new Rect(34,top+3,565,64),line,text);text.wordWrap=false;
    }
   }
   if(chatOpen){
    Card(22,height-110,795,50);
    if(Btn(32,height-103,172,direct?(members.TryGetValue(recipient,out var target)?"To "+target.Name:"Choose peer"):"Nearby")&&direct)NextPerson();
    GUI.SetNextControlName("crewLine");entry=GUI.TextField(new Rect(214,height-103,468,36),entry,112,field);
    if(focusChat){GUI.FocusControl("crewLine");focusChat=false;}
    if(Btn(691,height-103,111,"Send")||Event.current.rawType==EventType.KeyDown&&Event.current.keyCode==KeyCode.Return){
     if(!direct||recipient!=0)WriteChat(entry,direct?recipient:0);else Tell(Me,"No private recipient");
     chatOpen=false;entry="";
    }
   }
   if(map){
    float x=width/2-260,y=height/2-154;
    Card(x,y,520,308);Label(x+23,y+17,"PORT SURVEY   /   EAST BANK",22,true);
    Label(x+23,y+76,"01    Market    •    office and shipping copies",18);
    Label(x+23,y+117,"02    Go north until the river road at Z 72",18);
    Label(x+23,y+158,"03    Follow it east to the red stacks at X 192",18);
    Label(x+23,y+211,$"Position   {Me.pos.x:F0}, {Me.pos.z:F0}       Bearing   {Me.yaw:F0}°",18,true);
    Label(x+23,y+258,"North 0°      East 90°      M to close",16);
   }
   if(panel){Options();if(Now<noticeEnd)Label(width/2-225,height/2+117,notice,16,true);}
  }
  void OnGUI(){
   if(!opened||closed)return;
   if(text==null){
    font=Font.CreateDynamicFontFromOSFont("Tahoma",18);
    text=new GUIStyle(GUI.skin.label){font=font,richText=false,alignment=TextAnchor.MiddleLeft};
    button=new GUIStyle(text){fontSize=16,alignment=TextAnchor.MiddleCenter};
    field=new GUIStyle(GUI.skin.textField){font=font,richText=false,fontSize=18,alignment=TextAnchor.MiddleLeft};
   }
   float scale=Mathf.Min(Screen.width/1120f,Screen.height/720f);
   width=Screen.width/scale;height=Screen.height/scale;
   var old=GUI.matrix;GUI.matrix=Matrix4x4.Scale(new Vector3(scale,scale,1));
   if(!Playing||Me==null)Menu();else PlayHud();
   GUI.matrix=old;
  }
 }
}
