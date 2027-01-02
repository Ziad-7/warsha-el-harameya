using UnityEngine;
using UnityEngine.Rendering.Universal;
using Harameya.Gameplay;
using Harameya.District;
using Harameya.Cast;
using System.Collections;
using static UnityEngine.Mathf;
using static Harameya.FilmLink;
using static Harameya.Film.Backlot;
namespace Harameya.Film {
[DefaultExecutionOrder(-900)]
public partial class Director : MonoBehaviour {
 public bool rehearsal;
 Camera cam;
 ActionRig action;
 CastDirector actors;
 DistrictLighting lights;
 [SerializeField] ScriptableRendererFeature ambientOcclusion;
 bool originalAO;
 int quality=1;
 void ApplyOptions(){
    if(action){
        action.fieldOfView=fov;action.reducedMotion=motion==0;
        action.reducedFlashes=flashes==0;action.captions=subtitles!=2;
    }
    if(ambientOcclusion)ambientOcclusion.SetActive(quality>0);
    if(lights){
        lights.reducedFlashes=flashes==0;
        lights.ApplyQualityTier((DistrictQualityTier)quality);
    }
 }
 void SetWorldLook(bool active){
    cam.clearFlags=active?CameraClearFlags.Skybox:CameraClearFlags.SolidColor;
    cam.allowHDR=true;
    var data=cam.GetUniversalAdditionalCameraData();
    data.volumeLayerMask=1;
    data.renderPostProcessing=active;
    if(!active){RenderSettings.fog=false;if(ambientOcclusion)ambientOcclusion.SetActive(originalAO);}
 }
 Transform menu,world,green;
 Backlot art;
 bool seekEnd;
 bool busy,failed,exited,handoff,firstFrame;
 bool review=false;
#if FERRY_QA
 bool forceFault;
#endif
 string loadNote="";float loaded;
 float timer,elapsed,skip,warning,noticeAge,fade;
 string notice="";
 int panel,row;
 float motion=1,flashes=1,fov=70;
 int subtitles;
 string profile=>review?"LastFerry.QA.Director3.":"LastFerry.1.";
 string saveKey=>profile+(review?"review":"checkpoint");
 bool HaveSave=>PlayerPrefs.GetInt(saveKey) is 1 or 2 or 6 or 10 or 14;
 public static string[] Modules=>new[]{"District","Cast","Action"};
 public static string[] Anchors=>"Spawn VanDoor Payroll Ferry Mill Market CarStart VanStop HeroCar PrisonVan ZiadEyes GomaaEyes SeifEyes HeshamEyes Tape FlashbackTape FlashbackWrist Player EscortTarget HandsRoot FerryDeck".Split(' ');
 void Awake(){
    originalAO=ambientOcclusion&&ambientOcclusion.isActive;
    cam=GetComponent<Camera>();cam.nearClipPlane=.018f;cam.farClipPlane=500;cam.clearFlags=CameraClearFlags.SolidColor;
#if FERRY_PREVIEW || FERRY_QA
    review=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-ferryCheck")>=0;
#endif
    Application.runInBackground=true;Application.targetFrameRate=60;
    ReadLines();art=new Backlot();ReadSettings();AudioSetup();MakeMenu();FilmLink.View=cam;
    CursorMode(false);Click();
    if(review){
        if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-continueCheck")<0){
            PlayerPrefs.DeleteKey(saveKey);PlayerPrefs.DeleteKey(saveKey+".last");
        }
        StartCoroutine(rehearsal?Review():CheckFilm());}
 }
 void OnDestroy(){ClearProps();if(crewRoot)Destroy(crewRoot);if(ambientOcclusion)ambientOcclusion.SetActive(originalAO);if(rearImage)Destroy(rearImage);if(silver)Destroy(silver);if(rearPane)Destroy(rearPane);Time.timeScale=1;AudioListener.pause=false;art?.Dispose();FilmLink.Signal-=OnSignal;}
 void CursorMode(bool locked){Cursor.lockState=locked&&!review?CursorLockMode.Locked:CursorLockMode.None;Cursor.visible=!locked&&!review;}
 void MakeMenu(){
    menu=Node(null,"El Marsa / railway crossing");
    art.Part(menu,"18232A",new(0,-.08f,0),new(125,.16f,150),"Cube",2);
    bool built=Piece(menu,"Block0",new(-12.2f,0,7),90);
    if(built){
        for(int i=1;i<4;i++)Piece(menu,"Block"+i%4,new(-12.2f,0,7+i*17.4f),90);
        for(int i=0;i<4;i++)Piece(menu,"Block"+(i+2)%4,new(14.6f,0,6+i*17.4f),-90);
        for(int i=-1;i<2;i++)Piece(menu,"Block"+(i+1),new(i*17.4f,0,74),180);
        var moon=Node(menu,"Night sky").gameObject.AddComponent<Light>();moon.type=LightType.Directional;moon.color=new(.42f,.56f,.78f);moon.intensity=.22f;moon.shadows=LightShadows.None;moon.transform.localEulerAngles=new(48,-64,0);
        Bulb(menu,new(4.4f,2.7f,7.2f),"42FFAC",5,6);
    }
    for(int i=0;i<6;i++){
        if(!built){art.Block(menu,-9,4+i*10,3+i%3,-90);art.Block(menu,12,5+i*10,2+i%4,90);}
        art.Lamp(menu,6,11+i*10,4.6f);
        art.Part(menu,"989271",new(-.2f,.009f,2+5*i),new(.117f,.01f,2));
    }
    if(!built)for(int i=-2;i<=2;i++)art.Block(menu,i*10,58,3+Abs(i));
    var cab=art.Sedan(menu,true);cab.localPosition=new(1.43f,0,6.65f);cab.localEulerAngles=new(0,-19,0);
    var signal=Node(menu,"Signal",new(5,0,8));
    art.Part(signal,"252F31",new(0,2,0),new(.13f,4,.13f));
    art.Part(signal,"11191D",new(0,3.24f,0),new(.6f,1.5f,.28f));
    for(int i=0;i<3;i++)art.Part(signal,i==0?"57FFAD":"262427",new(0,2.78f+i*.465f,-.168f),new(.38f,.38f,.084f),"Sphere",i==0?1:0);
    green=art.Glow(signal,new(0,2.78f,-.25f),"42FFAC",3.1f);
    for(int i=0;i<16;i++)art.Part(menu,i%2==0?"E4C996":"9A3623",new(-5+i*.66f,1,15),new(.66f,.18f,.1f));
    for(int j=0;j<3;j++)art.Part(menu,"0F191E",new(0,4.5f+.4f*j,16),new(27,.035f,.04f),"Cube",0,new(0,-8,j*6-4));
    var pane=art.Part(cam.transform,"FFFFFF",new(0,0,.15f),new(.1f,.1f,.1f),"Quad",5);
    rainGlass=pane.gameObject;
 }
 GameObject rainGlass;
 readonly Texture2D[] prints=new Texture2D[3];
 void ContactPrints(){
    // Contact prints photographed from the integrated district, using the production camera.
    prints[0]=Resources.Load<Texture2D>("Ferry/Contact16");
    prints[1]=Resources.Load<Texture2D>("Ferry/Contact33");
    prints[2]=Resources.Load<Texture2D>("Ferry/Contact36");
 }
 void TitleCamera(){
    float t=Time.unscaledTime;
    cam.transform.SetPositionAndRotation(new Vector3(.09f*Sin(t*.25f)*motion,1.16f+.016f*Sin(t)*motion,0),Quaternion.Euler(1,-1.6f+Sin(t*.22f)*motion,-2));
    cam.fieldOfView=48;green.localScale=Vector3.one*(3.6f+flashes*.9f*Sin(t*2));
    cam.backgroundColor=new(.085f,.15f,.20f);
    Shader.SetGlobalVector("_FerryLamp",new(3.4f,3.42f,4,0));
 }
 void Pause(bool value){
    Paused=value;Time.timeScale=value?0:1;AudioListener.pause=value;
    panel=row=0;CursorMode(!value&&Stage==Phase.Play);
 }
 void Checkpoint(){
    PlayerPrefs.SetInt(saveKey,Rescued?2+(CaseTaken?4:0)+(Alarm?8:0):1);StoreLead();PlayerPrefs.Save();
 }
 void Load(bool resume=false,bool home=false){if(!busy)StartCoroutine(GuardLoad(resume,home));}
 IEnumerator Change(bool resume,bool home){
    ClearProps();crewError=null;loaded=.05f;loadNote=home?"Returning to the crossing":resume?"Restoring checkpoint":"The last ferry";
    busy=true;if(inMap)ClosePlan();Pause(false);CursorMode(false);StopLine();
    menu.gameObject.SetActive(false);rainGlass.SetActive(false);
    if(world){world.gameObject.SetActive(false);Destroy(world.gameObject);}
    yield return null;
    FilmLink.Reset();FilmLink.View=cam;FilmLink.Signal+=OnSignal;
    hint=0;bearing=0;seekEnd=false;failed=exited=handoff=false;elapsed=timer=skip=warning=noticeAge=fade=0;panel=row=0;

    bool requestedWorld=!home;
    if(!home){
        world=Node(null,"01 / The Last Ferry");
        if(rehearsal){
#if UNITY_EDITOR || FERRY_PREVIEW
            var type=System.Type.GetType("Harameya.Blocking.Rehearsal, Assembly-CSharp");
            if(type!=null)world.gameObject.AddComponent(type);else home=true;
#else
            home=true;
#endif
        }else{
            foreach(var name in Modules){
                var request=Resources.LoadAsync<GameObject>("Film/"+name);
                yield return request;
                loaded+=.30f;
#if FERRY_QA
                if(forceFault){home=true;break;}
#endif
                if(!request.asset){Debug.LogError("Missing Film/"+name);home=true;break;}
                Instantiate((GameObject)request.asset,world);
            }
        }
    }
    if(!home){
        if(!rehearsal){
            SetWorldLook(true);
            action=world.GetComponentInChildren<ActionRig>();
            actors=world.GetComponentInChildren<CastDirector>();
            lights=world.GetComponentInChildren<DistrictLighting>();
            ApplyOptions();
            if(!action||!actors||!lights){Debug.LogError("Film missing required components");home=true;}
        }
        if(!home)FilmLink.Begin();
        if(!rehearsal)SetRevealGlass();
        if(!rehearsal&&!CheckContract())home=true;
        foreach(var id in Anchors)if(!Find(id)){Debug.LogError("Missing anchor "+id);home=true;}
        if(FindObjectsByType<Camera>().Length!=1||FindObjectsByType<AudioListener>().Length!=1){Debug.LogError("Expected one camera and listener");home=true;}
    }
    if(home){
        if(requestedWorld)crewError="LOAD INTERRUPTED   /   CHECKPOINT KEPT";
        if(world){world.gameObject.SetActive(false);Destroy(world.gameObject);}
        SetWorldLook(false);menu.gameObject.SetActive(true);rainGlass.SetActive(true);TitleCamera();
        FilmLink.Reset();FilmLink.View=cam;SetStage(Phase.Menu);prepared=false;
    }else{
        if(!aerial)aerial=Resources.Load<Texture2D>("Ferry/ElMarsa");
        if(resume){
            var s=PlayerPrefs.GetInt(saveKey);
            Rescued=exited=(s&2)!=0;CaseTaken=(s&4)!=0;Alarm=(s&8)!=0;
        }
        StoryStart(resume);SetStage(Phase.Intro);firstFrame=true;
        if(resume){ShotTime=60;seekEnd=true;}
        else {PlayerPrefs.DeleteKey(saveKey);PlayerPrefs.Save();music.time=0;if(rehearsal)Click();}
    }
    busy=false;
 }
 bool CheckContract(){
    bool good=true;
    void Require(bool value,string reason){if(!value){Debug.LogError("Film contract / "+reason);good=false;}}
    foreach(var id in "FinaleTape LaneNodes Cover Patrol Pedestrians Parking GuardModel CivilianModel LeftGrip RightGrip".Split(' '))
        Require(Find(id),"missing "+id);
    foreach(var key in "SedanModel VanModel TaxiModel PickupModel CoachModel".Split(' ')){
        var model=Find(key);
        Require(model&&!model.gameObject.activeInHierarchy,key+" must exist and be inactive");
        if(!model)continue;
        var parts=model.GetComponentsInChildren<Transform>(true);
        foreach(var socket in ("SeatFL SeatFR SeatRL SeatRR EyeFL EyeFR DoorFL DoorFR DoorRL DoorRR WheelFL WheelFR WheelRL WheelRR Steering WiperL WiperR HeadL HeadR BrakeL BrakeR"+(key=="VanModel"?" RearGlass RearDoor":"")).Split(' '))
            Require(System.Array.Exists(parts,p=>p.name==socket),key+" missing "+socket);
    }
    foreach(var (name,x,z) in new[]{("CarStart",-123,-115),("Spawn",-122,-117),("VanDoor",42,12),("VanStop",45,12),("Payroll",-20,73),("Mill",5,-47),("Market",-110,34)}){
        var p=Find(name);
        Require(p&&Vector3.Distance(p.position,new Vector3(x,0,z))<1.5f,"unexpected location "+name);
    }
    return good;
 }
 void StartPlay(){
    handoff=false;rainGlass.SetActive(false);
    PlayerPrefs.SetFloat(profile+"Fov",fov);
    SetStage(Phase.Play);CursorMode(true);
    if(Rescued){Send("CheckpointRestore",Find("VanDoor").position);Warning();}
    else Checkpoint();
 }
 void Warning(){timer=150;warning=4;Speak(9,4);}
 void OnSignal(string key,Vector3 pos){
    if(Stage!=Phase.Play||failed||Paused||busy)return;
    StorySignal(key);switch(key){
      case "ExitCar":if(!exited){exited=true;hint=8;if(Has(Lead.Board))Say(4);else Speak(8,5);if(Has(Lead.Booked)&&!Has(Lead.Confirmed)){lead&=~Lead.Booked;CallRide();StoreLead();}}break;
      case "Alarm":if(!Alarm){Alarm=true;if(warning<=0)Speak(11,3);}break;
      case "CaseTaken":if(!CaseTaken){CaseTaken=true;if(warning<=0)Speak(10,4);Toast("PAYROLL SECURED");}break;
      case "Rescue":if(!Rescued){Rescued=true;Checkpoint();Warning();Toast("HESHAM FREE   /   CHECKPOINT");}break;
      case "FerryReached":
        if(!Rescued||Vector3.Distance(Find("Player").position,Find("Ferry").position)>14||Vector3.Distance(Find("EscortTarget").position,Find("Ferry").position)>16){Toast("GET BOTH OF YOU ON BOARD");break;}
        StopLine();FinishDelivery();PlayerPrefs.DeleteKey(saveKey);PlayerPrefs.SetInt(saveKey+".last",1+(CaseTaken?2:0)+(Alarm?4:0));PlayerPrefs.Save();SetStage(Phase.Finale);break;
      case "PlayerDown":Defeat();break;
    }
 }
 void Toast(string text){notice=text;noticeAge=3;}
 void Defeat(){Stow(true);failed=true;Pause(true);}
 void Update(){
    if(busy)return;
    if(crewActive){if(!crewRoot)BackFromCrew();return;}
    bool cancel=Input.GetKeyDown(KeyCode.Escape)||UnityEngine.InputSystem.Gamepad.current?.startButton.wasPressedThisFrame==true;
    if(flat){FlatUpdate(cancel);return;}
    if(!review&&PlanInput(cancel))return;
    if(Stage==Phase.Play&&!Paused&&action&&PhoneInput(cancel))cancel=false;
    if(!review&&cancel){
        if(panel!=0){panel=row=0;return;}
        if(!failed&&Stage!=Phase.Menu&&Stage!=Phase.Results){Pause(!Paused);return;}
    }
    if(Stage==Phase.Menu||Paused||Stage==Phase.Results){Navigate();return;}
    float dt=Time.deltaTime;
    if(Stage==Phase.Intro){
        if(handoff){StartPlay();return;}
        if(seekEnd){seekEnd=false;TickShot(60);return;}
        if(firstFrame){firstFrame=false;return;}
        skip=(Input.GetKey(KeyCode.Space)||UnityEngine.InputSystem.Gamepad.current?.buttonSouth.isPressed==true)?skip+dt:0;
        TickShot(skip>=.75f?60:Min(60,ShotTime+dt));
    }else if(Stage==Phase.Finale){
        TickShot(Min(16,ShotTime+dt));
        if(ShotTime>=16){SetStage(Phase.Results);CursorMode(false);row=panel=0;}
    }else if(Stage==Phase.Play){
        StreetTick(dt);elapsed+=dt;noticeAge-=dt;hint-=dt;
        bearing=Azimuth(cam.transform.forward,bearing);
        if(Rescued){
            if(warning>0)warning=Max(0,warning-dt);
            else{
                int previous=CeilToInt(timer);timer=Max(0,timer-dt);
                if(timer<=0)Defeat();
                else if(previous!=CeilToInt(timer)&&(previous==31||previous==16||previous<=6))fx.PlayOneShot(bell,.23f);
            }
        }
    }
 }
 void TickShot(float t){
    AudioBeat(ShotTime,t);ShotTime=t;
    if(Stage==Phase.Intro&&t>=60){handoff=true;skip=0;StopLine();if(mirror)mirror.gameObject.SetActive(false);}
 }
 public void Compose(){
    if(busy||crewActive)return;
    Mix();
    if(flat){FlatView();return;}
    if(Stage==Phase.Menu)TitleCamera();
    else if(Stage==Phase.Intro||Stage==Phase.Finale)FrameShot();
 }
}
}
