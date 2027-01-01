using UnityEngine;
using Harameya.Gameplay;
using System.Collections.Generic;
using static Harameya.FilmLink;
using static Harameya.Film.Backlot;
using static UnityEngine.Mathf;
using Pad=UnityEngine.InputSystem.Gamepad;
namespace Harameya.Film {
public partial class Director {
 enum Page {Home,Contacts,Inbox,Sent,Missed,Photo,Game,Talk,Incoming,Read}
 Page page;
 int choice,caller,lastMinute,tile,pointsWon,pressed;
 float slide,buttonAge,callTime,pulse,healthAtRaise,holdOff;
 bool big,releasing,answered;
 AudioSource beeper;
 Texture2D lcd;
 Transform photo;
 readonly List<Transform> keyCaps=new();
 readonly Color32[] pixels=new Color32[320*224];
 byte[] glyph;
 readonly Color32 dark=new(26,54,40,255),pale=new(191,215,151,255);
 readonly string[] titles={"Contacts","Inbox","Sent","Missed calls","Evidence","Night shift"};
 readonly string[] names={"Seif","Gomaa","Hesham","Freight 417"};
 readonly List<Renderer> hidden=new();
 readonly List<Light> darkened=new();
 sealed class Hold : IControls {
    public IControls prior;
    public bool Held(KeyCode key)=>key==KeyCode.LeftControl&&(prior?.Held(key)??Input.GetKey(key));
    public bool Down(KeyCode key)=>false;
    public float Axis(string a){
        if(prior!=null)return prior.Axis(a);
        if(a=="Horizontal")return (Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0);
        if(a=="Vertical")return (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0);
        return a=="Mouse X"||a=="Mouse Y"?Input.GetAxisRaw(a):0;
    }
 }
 readonly Hold blocked=new();
 void RestoreInput(){
    if(action&&action.Controls==blocked)action.Controls=blocked.prior;
    blocked.prior=null;releasing=false;
    foreach(var r in hidden)if(r)r.forceRenderingOff=false;
    foreach(var a in darkened)if(a)a.enabled=true;
    hidden.Clear();darkened.Clear();
 }
 void BuildPhone(){
    phone=Node(cam.transform,"Nile / 4");
    gripL=Node(phone,"PhoneGripL",new(-.04f,-.058f,.002f));gripR=Node(phone,"PhoneGripR",new(.047f,-.059f,.002f));
    if(!flat){Register("PhoneGripL",gripL);Register("PhoneGripR",gripR);}
    const string rubber="242C30",cover="536669",bone="D0CBB3";
    Transform Piece(string c,float x,float y,float z,float w,float h,float d,string shape="Cube",int k=8)
        =>Part(phone,c,new Vector3(x,y,z)*.001f,new Vector3(w,h,d)*.001f,k,shape);
    // Raised nickel rim, rounded shoulders, battery cover and recessed glass.
    Piece(rubber,0,-2,3,90,168,23);
    Piece(cover,0,0,-6,88,166,15);
    Piece(rubber,0,0,16,78,149,4);
    for(int i=-1;i<=1;i+=2){
        Piece(rubber,44*i,0,0,8,162,24,"Cylinder");
        Piece(cover,0,81*i,-4,89,21,21,"Sphere");
        Piece(bone,43*i,2,-12,2,141,4);
    }
    Piece(rubber,0,76,-14,34,5,3);
    for(int j=-4;j<=4;j++)Piece(cover,j*3,76,-16,.91f,5,2);
    Piece("C5BFA6",0,33,-14,83,69,3);
    Piece("15231B",0,33,-16,79,61,3);
    lcd=new Texture2D(320,224,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};
    glyph=Resources.Load<TextAsset>("Ferry/Glyphs").bytes;
    var pane=Piece("FFFEFA",0,33,-18,75,54,1,"Quad",7);
    pane.GetComponent<MeshRenderer>().sharedMaterial.SetTexture("_Plate",lcd);
    photo=Print(phone,"Contact36",new(0,.033f,-.0188f),.072f,.035f,default,1);
    for(int j=0;j<12;j++){
        float x=24*(j%3-1),y=-31-14*(j/3);
        keyCaps.Add(Piece("DFDABF",x,y,-15,22,12,8,"Sphere"));
        Part(phone,"FFFFFF",new(x*.001f,y*.001f,-.0194f),new(.008f,.009f,1),1,"Quad",default,"Key"+j);
    }
    for(int j=-1;j<=1;j+=2){
        keyCaps.Add(Piece(bone,27*j,-10,-15,26,16,9,"Sphere"));
        Piece(j<0?"49C785":"CD493B",27*j,-10,-20,12,2,1,"Cube",1);
    }
    keyCaps.Add(Piece(rubber,0,-10,-16,23,21,9,"Sphere"));
    Piece("ACB8A5",0,-10,-21,14,12,4,"Sphere");
    beeper=Emitter(cam.transform,new(.08f,-.07f,.23f),Local("LCD key",.074f,924,33,.06f),false,.5f);
    phone.gameObject.AddComponent<HandsetPose>().owner=this;
 }
 void Raise(){
    if(phoning||releasing||(!flat&&(!action||action.Seated||warning>0||Paused||failed||Stage!=Phase.Play)))return;
    if(!phone)BuildPhone();
    phoning=true;slide=.01f;buttonAge=0;page=ringLeft>0?Page.Incoming:Page.Home;choice=0;caller=0;
    phone.gameObject.SetActive(true);if(tablePhone)tablePhone.gameObject.SetActive(false);
    big=PlayerPrefs.GetInt(profile+"Handset",captionSize==2?1:0)>0;
    PhonePose();
    if(!flat){
        healthAtRaise=action.Health;
        blocked.prior=action.Controls;action.Controls=blocked;
        Send("HandsetOpen",phone.position);
        var hands=Find("HandsRoot");
        if(hands)foreach(var r in hands.GetComponentsInChildren<Renderer>(true)){
            if(!r.forceRenderingOff){r.forceRenderingOff=true;hidden.Add(r);}
        }
        if(hands)foreach(var a in hands.GetComponentsInChildren<Light>(true)){
            if(a.enabled){a.enabled=false;darkened.Add(a);}
        }
    }
    Click();LCD();
 }
 void Stow(bool instant=false){
    if(!phoning){if(instant&&phone){phone.gameObject.SetActive(false);slide=0;}return;}
    phoning=false;page=Page.Home;
    if(!flat){
        Send("HandsetClosed",phone.position);releasing=true;holdOff=.1f;
    }
    if(tablePhone)tablePhone.gameObject.SetActive(true);
    if(instant){slide=0;if(phone)phone.gameObject.SetActive(false);}
    if(!busy&&fx)Click();
 }
 // Baseline grip bridge after Action writes TargetL/R, before Cast samples them.
 internal void PhonePose(){
    if(!phone||!phone.gameObject.activeSelf||Paused)return;
    slide=MoveTowards(slide,phoning?1:0,Time.deltaTime*5.4f);
    if(slide<=0&&!phoning){phone.gameObject.SetActive(false);return;}
    float t=SmoothStep(0,1,slide),wave=motion*Sin(Time.time*3);
    float depth=(big?.126f:.153f)/Tan(cam.fieldOfView*.5f*Deg2Rad);
    phone.localPosition=new Vector3(.055f+wave*.0014f+(buttonAge>0?.0009f*Sin(Time.time*137):0),-.012f-(1-t)*.236f+wave*.0014f,depth);
    phone.localRotation=Quaternion.Euler(9+32*(1-t),7,3+wave*.48f);
    for(int i=0;i<keyCaps.Count;i++){
        var k=keyCaps[i];var pos=k.localPosition;pos.z=(i==14?-.016f:-.015f)+(pressed==i&&buttonAge>0?.002f:0);k.localPosition=pos;
    }
    if(flat||!phoning)return;
    var h=Find("HandsRoot");
    if(h){
        var a=h.Find("TargetL");var b=h.Find("TargetR");
        if(a)a.SetPositionAndRotation(gripL.position,gripL.rotation);
        if(b)b.SetPositionAndRotation(gripR.position,gripR.rotation);
    }
    foreach(var a in darkened)if(a)a.enabled=false;
 }
 bool PhoneInput(bool cancel){
    bool key(KeyCode k)=>!review&&Input.GetKeyDown(k);
    if(releasing){
        holdOff-=Time.deltaTime;
        if(holdOff<=0&&!Input.GetMouseButton(0)&&!Input.GetMouseButton(1)&&!Input.GetKey(KeyCode.E)&&!Input.GetKey(KeyCode.F)&&!Input.GetKey(KeyCode.Q)&&!Input.GetKey(KeyCode.Space)&&!Input.GetKey(KeyCode.Return))RestoreInput();
        return false;
    }
    if(!phoning){if(key(KeyCode.P)||(!review&&Pad.current?.rightStickButton.wasPressedThisFrame==true))Raise();return false;}
    if(!flat&&(action.Seated||action.Health<healthAtRaise||warning>0||key(KeyCode.E)||key(KeyCode.F)||key(KeyCode.Q)||key(KeyCode.G)||key(KeyCode.Space)||key(KeyCode.Mouse0)||key(KeyCode.Mouse1))){Stow(true);return true;}
    if(cancel||key(KeyCode.P)||(!review&&Pad.current?.rightStickButton.wasPressedThisFrame==true)){Stow();return true;}
    float dt=Time.deltaTime;buttonAge-=dt;
    if(page==Page.Game&&(pulse-=dt)<=0){pointsWon=0;NextTile();}
    if(ringLeft>0&&page==Page.Home){page=Page.Incoming;LCD();}
    if(page==Page.Incoming&&ringLeft<=0){page=Page.Missed;LCD();}
    if(page==Page.Talk){
        float prev=callTime;callTime+=dt;
        if(prev<1&&callTime>=1)Connect();
        if(callTime>=5.5f){page=Page.Home;choice=0;LCD();}
    }
    if(Minute!=lastMinute)LCD();
    if(review)return true;
    var pad=Pad.current;
    if(key(KeyCode.L)){big=!big;PlayerPrefs.SetInt(profile+"Handset",big?1:0);PlayerPrefs.Save();}
    if(key(KeyCode.Return)||key(KeyCode.KeypadEnter)||pad?.buttonSouth.wasPressedThisFrame==true)PressPhone(12);
    else if(key(KeyCode.Backspace)||pad?.buttonEast.wasPressedThisFrame==true)PressPhone(13);
    else if(key(KeyCode.UpArrow)||key(KeyCode.LeftArrow)||pad?.dpad.up.wasPressedThisFrame==true)PressPhone(14);
    else if(key(KeyCode.DownArrow)||key(KeyCode.RightArrow)||pad?.dpad.down.wasPressedThisFrame==true)PressPhone(15);
    else for(int j=1;j<=9;j++)if(key((KeyCode)((int)KeyCode.Alpha0+j))||key((KeyCode)((int)KeyCode.Keypad0+j)))PressPhone(j-1);
    return true;
 }
 int Minute=>((flat?309:317)+FloorToInt((flat?houseTime:elapsed)/60))%1440;
 int Contacts=>Has(Lead.Board)||Has(Lead.Slip)?4:3;
 void NextTile(){tile=(tile+4+pointsWon*3)%9;pulse=Max(.65f,2.3f-pointsWon*.099f);LCD();}
 void Connect(){
    answered=caller!=2;
    if(caller==3){Say(8);Mark(Lead.Log);}
    if(caller==1){
        if(flat){Mark(Lead.Called|Lead.Booked);Say(6);}
        else CallRide();
    }
    if(caller==0){Say(13);ringLeft=0;Mark(Lead.Answered);}
    LCD();
 }
 void PressPhone(int key){
    pressed=Min(key,14);buttonAge=.092f;
    beeper.volume=weatherGain*.32f;beeper.pitch=.82f+key*.018f;beeper.Play();
    int count=page==Page.Home?titles.Length:page==Page.Contacts?Contacts:page==Page.Inbox?2:1;
    if(key==13){
        if(page==Page.Incoming){ringLeft=0;Mark(Lead.Missed);}
        if(page==Page.Home){Stow();return;}
        page=Page.Home;choice=0;
    }else if(page==Page.Game){
        if(key<9){pointsWon=key==tile?pointsWon+1:0;NextTile();}
    }else if(key>=14)choice=(choice+count+(key==14?-1:1))%count;
    else{
        if(key<9){if(key>=count)return;choice=key;}
        switch(page){
          case Page.Home:page=(Page)(choice+1);choice=0;if(page==Page.Game){pointsWon=0;NextTile();}break;
          case Page.Inbox:page=Page.Read;break;
          case Page.Incoming:case Page.Contacts:case Page.Missed:
            if(page==Page.Missed&&!Has(Lead.Missed)){page=Page.Home;break;}
            caller=page==Page.Contacts?choice:0;
            if(page==Page.Incoming){ringLeft=0;Mark(Lead.Answered);}
            callTime=0;answered=false;page=Page.Talk;break;
          case Page.Read:if(choice==0){Mark(Lead.Text);page=Page.Sent;}else{choice=0;page=Page.Home;}break;
          default:page=Page.Home;choice=0;break;
        }
    }
    LCD();
 }
 void LCD(){
    if(!phoning||!lcd)return;
    lastMinute=Minute;
    System.Array.Fill(pixels,pale);
    void Fill(int x,int y,int w,int h,Color32 col){
        for(int j=y;j<y+h;j++)System.Array.Fill(pixels,col,(223-j)*320+x,w);
    }
    void Label(string s,int y,bool inverse=false,int x=8){
        int count=Min(s.Length,(320-x)/18);
        for(int j=0;j<count;j++){
            int k=s[j]-32;
            if(k<0||k>=96)continue;
            int a=k%16*20+k/16*28*320;
            for(int b=0;b<28;b++)for(int u=1;u<19;u++)
                if(glyph[a+b*320+u]>86)pixels[(223-b-y)*320+x+j*18+u-1]=inverse?pale:dark;
        }
    }
    for(int j=0;j<4;j++)Fill(8+j*10,24-5*j,7,5+j*5,dark);
    Label($"{lastMinute/60:00}:{lastMinute%60:00}",1,false,115);
    Fill(260,7,46,20,dark);Fill(306,12,5,10,dark);Fill(263,10,39,14,pale);
    for(int j=0;j<3;j++)Fill(265+12*j,12,10,10,dark);
    Fill(0,33,320,2,dark);Fill(0,191,320,2,dark);
    string left="OK";photo.gameObject.SetActive(page==Page.Photo&&(Has(Lead.Board)||Has(Lead.Slip)));
    void Note(string a,string b="",string c=""){Label(a,49);Label(b,94);Label(c,139);}
    switch(page){
      case Page.Home:case Page.Contacts:case Page.Inbox:
        var items=page==Page.Home?titles:page==Page.Contacts?names:new[]{"Gomaa","Office 417"};
        int n=page==Page.Contacts?Contacts:items.Length;
        int top=Clamp(choice-1,0,Max(0,n-4));
        for(int j=top;j<Min(top+4,n);j++){
            int y=39+37*(j-top);
            if(choice==j)Fill(2,y,315,36,dark);
            Label((j+1)+" "+items[j],y+4,j==choice);
        }
        if(page==Page.Contacts)left="Call";
        break;
      case Page.Incoming:Note("Incoming","Seif");left="Answer";break;
      case Page.Talk:Note(names[caller],callTime<1?"Dialling...":!answered?"No answer":Has(Lead.Confirmed)&&caller==1?"Car waiting":"Connected",
            callTime>=1&&answered?"00:0"+(int)(callTime-1):"");left="End";break;
      case Page.Read:
        if(choice==0){Note("Gomaa","At the crossing.","Text: On my way");left="Send";}
        else if(PlayerPrefs.HasKey(DeliveryKey+".ending")){
            int id=EndingNote(PlayerPrefs.GetInt(DeliveryKey+".ending"));
            if(id==9)Note("Office 417","Did Seif mention","the empty van?");
            else if(id==16)Note("Office 417","Gomaa's call","was logged.");
            else Note("Office 417","Who was with","Seif at 23:17?");
        }else Note("Office 417",Has(Lead.Log)?"Caller: Seif":"Log locked",(Has(Lead.Witness)||Has(Lead.Tuned))?"Rear gate":"Ext. 417");break;
      case Page.Sent:Note("Sent",Has(Lead.Text)?"To Gomaa":"No messages",Has(Lead.Text)?"On my way":"");break;
      case Page.Missed:Note("Missed calls",Has(Lead.Missed)?"Seif   05:17":"None");left=Has(Lead.Missed)?"Call":"Back";break;
      case Page.Photo:if(!photo.gameObject.activeSelf)Note("No evidence","Check the desk.");else Label("VAN 02   23:17",157);break;
      case Page.Game:
        for(int j=0;j<9;j++){
            int x=22+51*(j%3),y=43+j/3*48;
            if(j==tile)Fill(x,y,40,40,dark);
            Label((j+1).ToString(),y+6,j==tile,x+11);
        }
        Label("MATCH",56,false,192);Label("1 - 9",91,false,192);Label("x"+pointsWon,131,false,192);left="Play";break;
    }
    Label(left,194);Label(page==Page.Home?"Stow":"Back",194,false,238);
    lcd.SetPixels32(pixels);lcd.Apply(false);
 }
}
}
