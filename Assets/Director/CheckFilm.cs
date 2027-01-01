using System.Collections;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using static Harameya.FilmLink;

namespace Harameya.Film {
public partial class Director {
#if FERRY_QA
 // Offline only. Use the district's colliders to shade the aerial capture even for
 // unlit rooftop materials. Sweep a shadow horizon diagonally across the height field.
 static void ShadeRelief(Texture2D plate){
    int w=plate.width/2,h=plate.height/2;
    var heights=new float[w*h];var shade=new float[w*h];
    var horizon=new float[w*h];var colors=plate.GetPixels32();
    Physics.SyncTransforms();
    for(int y=h-1;y>=0;y--)for(int x=0;x<w;x++){
        int i=x+w*y;
        Vector3 origin=new((x+.5f)/3-240,80,(y+.5f)/3-165);
        float z=Physics.Raycast(origin,Vector3.down,out var hit,84,~0,QueryTriggerInteraction.Ignore)?Mathf.Clamp(hit.point.y,0,26):0;
        heights[i]=z;
        float shadow=x>0&&y<h-1?horizon[i+w-1]-.48f:0;
        horizon[i]=Mathf.Max(z,shadow);
        shade[i]=Mathf.Clamp01((shadow-z)*.65f)*.34f;
    }
    for(int y=0;y<h;y++)for(int x=0;x<w;x++){
        int i=x+w*y;
        float ao=0,cast=0;
        for(int j=-1;j<=1;j++)for(int k=-1;k<=1;k++){
            int near=Mathf.Clamp(x+k,0,w-1)+Mathf.Clamp(y+j,0,h-1)*w;
            cast+=shade[near]/9;
            int far=Mathf.Clamp(x+k*5,0,w-1)+Mathf.Clamp(y+j*5,0,h-1)*w;
            ao+=Mathf.Clamp01((heights[far]-heights[i])*.4f)*.036f;
        }
        float d=cast+ao;
        for(int j=0;j<2;j++)for(int k=0;k<2;k++){
            int pixel=(y*2+j)*plate.width+x*2+k;
            Color col=colors[pixel];
            float l=col.grayscale;
            col=Color.LerpUnclamped(new Color(l,l,l,1),col,1.22f);
            col*=new Color(1.06f-d,1.045f-d*.91f,1.035f-d*.75f,1);
            colors[pixel]=col;
        }
    }
    plate.SetPixels32(colors);plate.Apply();
 }
 sealed class Pilot:Gameplay.IControls {
    public KeyCode tap,hold;
    public float advance;
    public bool Down(KeyCode k)=>tap==k;
    public bool Held(KeyCode k)=>hold==k;
    public float Axis(string s)=>s=="Vertical"?advance:0;
 }
#endif
#if FERRY_QA
 partial void ApartmentReview(ref IEnumerator check,bool film);
#endif
 IEnumerator CheckFilm(){
#if FERRY_QA
    var end=new WaitForEndOfFrame();
    bool Flag(string arg)=>System.Array.IndexOf(System.Environment.GetCommandLineArgs(),arg)>=0;
    void Test(bool ok,string s){
        Debug.Log((ok?"PASS ":"FAIL ")+s);
        if(!ok){Application.Quit(2);throw new System.Exception(s);}
    }
    IEnumerator Snap(string id){
        yield return end;
        var shot=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(id+".jpg",shot.EncodeToJPG(94));
        if(id=="T40"){
            float dark=1,bright=0;
            for(int x=40;x<60;x++)for(int y=39;y<67;y++){
                float light=shot.GetPixel(x*shot.width/100,y*shot.height/100).grayscale;
                bright=Mathf.Max(bright,light);dark=Mathf.Min(dark,light);
            }
            Test(bright-dark>.11f,"rear glass contrast");
        }
        Destroy(shot);
    }
    IEnumerator MapCheck(string id){
        var player=Find("Player").position;
        var cameraPose=cam.transform.position;
        var rotation=cam.transform.rotation;
        var prior=Cursor.lockState;
        var left=timer;var wait=warning;
        bool seat=action.Seated;
        Test(OpenPlan()&&Paused&&Time.timeScale==0&&AudioListener.pause,id+" open");
        Test(Objective==Find(Rescued?"Ferry":"VanDoor"),id+" objective");
        Test(Plot(new(-240,165))==Vector2.zero&&Plot(new(240,-165))==new Vector2(864,594),"plan limits");
        Test(aerial&&aerial.width*330==aerial.height*480,"district aerial ratio");
        foreach(var pos in new[]{Ground(player),new Vector2(-218,-152),new Vector2(208,72)}){
            var bounds=Coverage(pos,124,100);
            var uv=UV(bounds);
            var screen=Pin(new Rect(0,0,248,200),bounds,pos);
            var sampled=uv.min+Vector2.Scale(uv.size,new Vector2(screen.x/248,1-screen.y/200));
            Test(Vector2.Distance(sampled,new Vector2((pos.x+240)/480,(pos.y+165)/330))<.0001f,"minimap alignment");
        }
        foreach(var f in new[]{Vector3.forward,Vector3.right,Vector3.back,Vector3.left}){
            var direction=Azimuth(f,-42);
            Test(Mathf.Abs(Mathf.DeltaAngle(direction,Vector3.SignedAngle(Vector3.forward,f,Vector3.up)))<.01f,"heading "+direction);
        }
        Test(Azimuth(Vector3.up,87)==87,"vertical");
        yield return Snap(id);
        if(id=="FootPlan"){
            float heading=bearing;
            for(int angle=0;angle<360;angle+=90){
                bearing=angle;yield return Snap("Bearing"+angle);
            }
            bearing=heading;
        }
        FramePlan(Ground(player),2);
        foreach(string key in new[]{"Player","VanDoor","Mill","Market","Ferry"})
            Test(Vector2.Distance(Ground(Find(key).position),WorldPoint(Plot(Ground(Find(key).position))))<.001f,"round trip "+key);
        yield return Snap(id+"Zoom");
        yield return new WaitForSecondsRealtime(.2f);
        Test(left==timer&&wait==warning&&player==Find("Player").position&&seat==action.Seated,id+" freeze");
        Test(Vector3.Distance(cameraPose,cam.transform.position)<.02f&&Quaternion.Angle(rotation,cam.transform.rotation)<1,id+" view");
        ClosePlan();
        Test(!Paused&&!AudioListener.pause&&Time.timeScale==1&&Cursor.lockState==prior,id+" closed");
    }
    IEnumerator Meter(){
        var data=new float[1024];
        float peak=0;double power=0;int samples=0;
        int previous=-1;
        while(review){
            yield return null;
            if(Paused||busy)continue;
            int part=flat?(phoning?55:foot.z< -3?53:foot.z>3?52:inspect==2?54:51):Stage==Phase.Intro?(int)(ShotTime/5):Stage==Phase.Play?(Rescued?22:exited?21:20):Stage==Phase.Finale?30:40;
            if(previous!=part){
                if(samples>0)Debug.Log($"LEVEL bin={previous} peak={20*Mathf.Log10(Mathf.Max(1e-7f,peak)):F1} rms={10*Mathf.Log10(Mathf.Max(1e-14f,(float)(power/samples))):F1} n={samples}");
                peak=0;power=0;samples=0;previous=part;
            }
            for(int channel=0;channel<2;channel++){
                AudioListener.GetOutputData(data,channel);
                foreach(var v in data){peak=Mathf.Max(peak,Mathf.Abs(v));power+=v*v;}
                samples+=data.Length;
            }
        }
    }
    if(Flag("-meter"))StartCoroutine(Meter());
    IEnumerator Cost(string area){
        for(int i=0;i<12;i++)yield return null;
        var samples=new float[90];
        var timings=new FrameTiming[1];
        float cpu=0,gpu=0;int count=0;
        using var draws=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render,"Draw Calls Count");
        using var alloc=Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory,"GC Allocated In Frame");
        for(int i=0;i<samples.Length;i++){
            FrameTimingManager.CaptureFrameTimings();
            yield return null;
            samples[i]=Time.unscaledDeltaTime*1000;
            if(FrameTimingManager.GetLatestTimings(1,timings)>0){
                cpu+=(float)timings[0].cpuFrameTime;gpu+=(float)timings[0].gpuFrameTime;count++;
            }
        }
        System.Array.Sort(samples);
        Debug.Log($"SURVEY {area} {Screen.width}x{Screen.height} ms p50={samples[45]:F2} p95={samples[85]:F2} max={samples[89]:F2} cpu={cpu/Mathf.Max(1,count):F2} gpu={gpu/Mathf.Max(1,count):F2} draws={(draws.Valid?draws.LastValue:-1)} alloc={(alloc.Valid?alloc.LastValue:-1)} MB={Profiler.GetTotalAllocatedMemoryLong()/1048576}");
    }
    IEnumerator Compare(string id){
        Test(ambientOcclusion,"PC renderer SSAO reference");
        bool active=ambientOcclusion.isActive;
        Time.timeScale=0;
        foreach(bool value in new[]{false,true}){
            ambientOcclusion.SetActive(value);
            yield return null;yield return null;yield return Snap(id+(value?"On":"Off"));
        }
        ambientOcclusion.SetActive(active);Time.timeScale=1;
    }
    void Print(int frame){
        var rt=RenderTexture.GetTemporary(600,300,24,RenderTextureFormat.ARGB32);
        var saved=cam.targetTexture;var active=RenderTexture.active;
        var photo=new Texture2D(600,300,TextureFormat.RGB24,false);
        try{
            cam.targetTexture=rt;cam.Render();RenderTexture.active=rt;
            photo.ReadPixels(new Rect(0,0,600,300),0,0);photo.Apply();
            File.WriteAllBytes("Contact"+frame+".jpg",photo.EncodeToJPG(95));
        }finally{
            cam.targetTexture=saved;RenderTexture.active=active;RenderTexture.ReleaseTemporary(rt);Destroy(photo);
        }
    }
    yield return new WaitForSecondsRealtime(1.5f);
    if(Flag("-fault")){
        forceFault=true;Load();while(busy)yield return null;
        Test(Stage==Phase.Menu&&menu.gameObject.activeSelf&&!Paused,"failed async return");
        forceFault=false;crewError=null;
    }
    if(Flag("-flat")||Flag("-flatFilm")){
        IEnumerator check=null;
        ApartmentReview(ref check,Flag("-flatFilm"));
        Test(check!=null,"local apartment runner installed");
        yield return check;
        if(Flag("-flatFilm")){Application.Quit();yield break;}
    }
    if(Flag("-continueCheck")){
        Test(HaveSave,"saved across process");
        Load(true);while(busy)yield return null;
        for(int i=0;i<4;i++)yield return null;
        Test(Stage==Phase.Play&&CaseTaken&&Rescued&&Alarm,"continue flags");
        if(Flag("-handset"))Test(Has(Lead.Confirmed|Lead.Called)&&!Has(Lead.Queued),"continued delivery");
        yield return Snap("Continue");yield return MapCheck("ContinuePlan");
        Debug.Log("PASS continue complete");Application.Quit();yield break;
    }
    if(Flag("-low")){quality=0;motion=flashes=0;subtitles=1;captionSize=2;}
    if(Stage==Phase.Menu){
    yield return Snap("Menu");
    panel=2;yield return Snap("Options");
    int size=captionSize;captionSize=2;yield return Snap("Large");captionSize=size;panel=0;
    if(Flag("-prints")){ContactPrints();panel=1;yield return Snap("Select");panel=0;
        row=System.Array.IndexOf(Rows(),"SAFEHOUSE");yield return Snap("Safehouse");row=0;}}
    if(Stage==Phase.Menu){Load();while(busy)yield return null;}
    Test(Stage==Phase.Intro&&!OpenPlan(),"load");
    if(Flag("-atlas")){
        yield return end;
        var district=world.GetComponentInChildren<District.DistrictDirector>();
        foreach(Transform unit in world)if(unit!=district.transform)unit.gameObject.SetActive(false);
        foreach(var mobile in new[]{district.yellowTrain,district.convoyTruck,district.convoyEscortCar})
            if(mobile)mobile.gameObject.SetActive(false);
        foreach(var fx in district.GetComponentsInChildren<ParticleSystem>())fx.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
        foreach(var l in district.GetComponentsInChildren<Light>())l.enabled=l==lights.keyLight;
        var sun=lights.keyLight;
        sun.transform.rotation=Quaternion.Euler(55,-43,0);sun.color=new Color(1,.92f,.79f);sun.intensity=1.62f;
        RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.68f,.74f,.8f);
        RenderSettings.fog=false;
        var pipeline=(UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline;
        pipeline.shadowDistance=350;
        cam.transform.SetPositionAndRotation(new(0,90,0),Quaternion.Euler(90,0,0));
        cam.orthographic=true;cam.orthographicSize=165;cam.aspect=480f/330;
        cam.nearClipPlane=1;cam.farClipPlane=150;
        cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>().renderPostProcessing=false;
        var tile=RenderTexture.GetTemporary(2880,1980,24,RenderTextureFormat.ARGB32);
        var previous=RenderTexture.active;
        var atlas=new Texture2D(2880,1980,TextureFormat.RGB24,false);
        cam.targetTexture=tile;
        cam.Render();RenderTexture.active=tile;
        atlas.ReadPixels(new Rect(0,0,2880,1980),0,0);atlas.Apply();
        ShadeRelief(atlas);
        File.WriteAllBytes("ElMarsa.png",atlas.EncodeToPNG());
        cam.targetTexture=null;RenderTexture.active=previous;RenderTexture.ReleaseTemporary(tile);
        Destroy(atlas);
        Debug.Log("PASS aerial");Application.Quit();yield break;
    }
    int oldQuality=quality;
    foreach(int tier in new[]{0,1,2}){
        quality=tier;ApplyOptions();
        Test(ambientOcclusion&&ambientOcclusion.isActive==(tier>0)&&cam.allowHDR&&lights.reducedFlashes==(flashes==0),"quality "+tier);
    }
    quality=oldQuality;ApplyOptions();
    Test(Find("MapStreets")&&Find("MapBlocks")&&Find("StreetStops")&&Find("DriverPose"),"integrated district and driver anchors");
    var cues=new System.Collections.Generic.HashSet<string>();
    void Collect(string cue,Vector3 position)=>cues.Add(cue);
    var pilot=new Pilot();action.Controls=pilot;
    foreach(var a in new[]{actors.Ziad,actors.Seif,actors.Gomaa,actors.Hesham,actors.Wageeh,actors.Fathallah,actors.Essmat})
        Test(a&&a.HeadRenderer&&a.HeadRenderer.sharedMesh&&a.HeadRenderer.sharedMesh.vertexCount>2000,a.name+" scan");
    if(Flag("-survey")){
        foreach(int start in new[]{2,28,52}){
            ShotTime=start;seekEnd=true;yield return null;yield return end;
            var eye=cam.transform.position;var look=cam.transform.rotation;
            yield return null;yield return end;
            Test(Stage==Phase.Play&&action.Seated&&Vector3.Distance(eye,cam.transform.position)<.02f&&Quaternion.Angle(look,cam.transform.rotation)<1&&Mathf.Abs(cam.fieldOfView-65)<.01f,"skip "+start);
            Load();while(busy)yield return null;
            action.Controls=pilot;
        }
    }
    if(Flag("-rushes")||Flag("-natural")){
        if(Flag("-natural")){
            while(Stage==Phase.Intro&&!handoff)yield return null;
            yield return end;
            var eye=cam.transform.position;var look=cam.transform.rotation;
            yield return null;yield return end;
            Test(Stage==Phase.Play&&action.Seated&&Vector3.Distance(eye,cam.transform.position)<.02f&&Quaternion.Angle(look,cam.transform.rotation)<1&&Mathf.Abs(cam.fieldOfView-65)<.01f,"normal speed handoff");
            pilot.tap=KeyCode.E;yield return null;pilot.tap=KeyCode.None;
            yield return new WaitForSeconds(.5f);
        }else{
        Time.captureFramerate=24;
        int n=0;
        while(Stage==Phase.Intro&&n<1470)yield return Snap("Take"+(n++).ToString("D4"));
        Test(Stage==Phase.Play,"continuous handoff");
        for(int i=0;i<145;i++){
            pilot.tap=i==18?KeyCode.E:KeyCode.None;pilot.advance=i>29?1:0;
            yield return Snap("Take"+(n++).ToString("D4"));
        }
        pilot.advance=0;Time.captureFramerate=0;
        }
    }else{
        foreach(int t in new[]{3,8,12,16,18,20,23,24,27,29,30,33,36,37,38,40,42,45,49,51,54,56,58,59}){
            StopLine();ShotTime=t-.03f;TickShot(t);
            for(int i=1;i<=6;i++)if(t>=starts[i]&&t<starts[i]+dur[i])Speak(i,dur[i]);
            yield return null;yield return Snap("T"+t);
            if(t==16||t==33||t==36)Print(t);
            if(Flag("-survey")&&(t==16||t==45))yield return Compare("AO"+t);
        }
        StopLine();seekEnd=true;yield return null;yield return end;
        var pose=cam.transform.position;var rot=cam.transform.rotation;
        yield return null;yield return end;
        Debug.Log("MATCH m "+Vector3.Distance(pose,cam.transform.position)+" deg "+Quaternion.Angle(rot,cam.transform.rotation)+" fov "+cam.fieldOfView);
        Test(Stage==Phase.Play&&action.Seated,"passenger");
        Test(Vector3.Distance(pose,cam.transform.position)<.02f&&Quaternion.Angle(rot,cam.transform.rotation)<1&&Mathf.Abs(cam.fieldOfView-65)<.01f,"eye match");
        yield return Snap("Seat");yield return MapCheck("SeatPlan");
        pilot.tap=KeyCode.E;yield return null;pilot.tap=KeyCode.None;
        yield return new WaitForSeconds(.5f);
    }
    Test(exited&&!action.Seated,"exit");
    if(Flag("-driveWalk")){
        var from=action.Player.position;
        pilot.advance=1;
        yield return new WaitForSeconds(1.2f);
        yield return MapCheck("Walking");
        pilot.advance=0;
        Debug.Log("WALK m "+Vector3.Distance(from,action.Player.position));
    }
    if(Flag("-rolling")){
        pilot.advance=1;
        for(int j=0;j<96;j++){yield return Snap("Walk"+j.ToString("D3"));}
        pilot.advance=0;
    }
    yield return Snap("Road");yield return MapCheck("FootPlan");
    if(Flag("-survey")){
        yield return Compare("Curb");
        yield return Cost("Crossing");
    }
    if(!Flag("-district")&&!Flag("-handset")){pilot.tap=KeyCode.Mouse0;pilot.hold=KeyCode.Mouse0;}yield return null;
    pilot.tap=pilot.hold=KeyCode.None;yield return Snap("Fire");
    void Place(Vector3 p){
        var cc=action.Player.GetComponent<CharacterController>();
        if(cc)cc.enabled=false;
        action.Player.position=p+Vector3.up*.08f;
        if(cc)cc.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Tap(KeyCode key){pilot.tap=key;yield return null;pilot.tap=KeyCode.None;yield return null;}
    if(Flag("-district")){
        var life=Find("MarketLife");
        Test(life&&life.childCount>=11,"registered MarketLife");
        foreach(var anchorName in "BreadQueue UnloadStart UnloadEnd Witness Lookout FuseBox GateLeaf GateUse PickupStop RoofWatch StairDoor".Split(' '))
            Test(life.Find(anchorName),"market "+anchorName);
        var key=life.Find("FuseBox");
        Place(key.position+Vector3.back*.82f);
        yield return null;yield return Tap(KeyCode.E);
        Test(action.HasWorkshopKey,"workshop key");
        var door=life.Find("GateLeaf");
        var closed=door.localRotation;
        Place(life.Find("GateUse").position);
        yield return Tap(KeyCode.E);yield return new WaitForSeconds(.72f);
        Test(action.MarketGateOpenDone&&Has(Lead.Relay)&&Quaternion.Angle(door.localRotation,closed*Quaternion.Euler(0,90,0))<.15f,"service gate opened");
        yield return Snap("Gate");
        var w=life.Find("Witness");
        Place(w.position+w.forward*1.1f);yield return null;yield return Tap(KeyCode.E);
        Test(action.MarketMetDone&&Has(Lead.Witness),"market witness");
        yield return Snap("Witness");
        yield return Tap(KeyCode.K);yield return new WaitForSeconds(.32f);yield return Snap("Binoculars");
        yield return Tap(KeyCode.K);yield return new WaitForSeconds(.3f);
    }
    if(Flag("-survey")){
        foreach(string place in new[]{"Market","Mill","Ferry"}){
            Place(Find(place).position);
            yield return Cost(place);yield return Snap(place);
        }
        Test(!failed,"survey alive");
    }
    if(Flag("-kit")){
        Signal+=Collect;
        foreach(var name in new[]{"ToolTorch","ToolRadio","ToolBandage","ToolCrowbar"}){
            yield return Tap(KeyCode.Q);yield return new WaitForSeconds(.35f);
            Test(cues.Contains(name),name);
            yield return Snap(name);
            if(name=="ToolTorch"){
                yield return Tap(KeyCode.F);yield return new WaitForSeconds(.4f);
                Test(cues.Contains("ToolUse"),"torch use");
            }
        }
        yield return Tap(KeyCode.G);Test(cues.Contains("ToolStowed"),"tool stowed");
        Signal-=Collect;
    }
    if(Flag("-handset")){
        // Call from inside the grocer, out of the patrol's sight. Damage cancellation is tested separately.
        Place(new Vector3(-129,0,-35));
        yield return Tap(KeyCode.Q);
        ringLeft=.02f;streetAge=10;yield return new WaitForSeconds(.11f);
        Test(Has(Lead.Missed),"missed call");Raise();
        yield return new WaitForSeconds(.45f);yield return Snap("Hand");
        Debug.Log("Call health "+healthAtRaise+" -> "+action.Health);
        Test(phoning&&Find("PhoneGripL")&&Find("PhoneGripR")&&action.Controls==blocked&&action.HandsetActive&&actors.FirstPersonArms.HandsetHeld,"phone grips");
        PressPhone(3);yield return Snap("Missed");PressPhone(13);
        PressPhone(0);PressPhone(1);yield return new WaitForSeconds(1.4f);
        Test(Has(Lead.Queued)||Has(Lead.Confirmed),"request queued");yield return Snap("GomaaCall");
        float until=Time.time+25;
        while(!Has(Lead.Confirmed)&&!failed&&Time.time<until&&action.PickupStatus!="Blocked")yield return null;
        Test(action.PickupReadyDone&&Has(Lead.Confirmed)&&!Has(Lead.Queued),"physical pickup "+action.PickupStatus);
        yield return Snap("Ready");
        yield return MapCheck("HandPlan");
        yield return new WaitForSeconds(.2f);
        Test(!phoning&&action.Controls==pilot&&!action.HandsetActive&&!actors.FirstPersonArms.HandsetHeld,"equipment input restored");
        yield return Snap("Restored");
        ringLeft=6;Raise();Test(phoning&&page==Page.Incoming,"incoming call");
        PressPhone(12);yield return new WaitForSeconds(1.35f);
        Test(Has(Lead.Answered)&&!releasing&&phoning,"seif answered");
        big=true;yield return null;yield return Snap("Answered");
        OnApplicationFocus(false);yield return new WaitForSeconds(.22f);
        Test(!phoning&&action.Controls==pilot,"focus stows");
        Raise();yield return null;healthAtRaise+=3;yield return null;yield return new WaitForSeconds(.2f);
        Test(!phoning&&action.Controls==pilot,"damage stows");
        yield return Tap(KeyCode.G);
        Debug.Log("PASS market");
    }
    Place(Find("Payroll").position+Vector3.left);
    yield return Tap(KeyCode.E);yield return Snap("Payroll");
    Test(CaseTaken,"case pickup");
    Place(Find("VanDoor").position+Vector3.left*1.35f);
    if(Flag("-survey")){yield return Compare("Door");yield return Cost("Customs");}
    Send("Alarm",action.Player.position);
    pilot.hold=KeyCode.E;
    yield return new WaitForSeconds(.5f);yield return Snap("Van");
    for(int i=0;i<200&&!Rescued&&!failed;i++)yield return null;
    pilot.hold=KeyCode.None;
    Test(Rescued,"rescue");
    yield return Snap("Free");yield return MapCheck("RescuePlan");
    if(Flag("-saveCheck")){Debug.Log("PASS saved");Application.Quit();yield break;}
    warning=0;timer=29;
    yield return null;yield return Snap("Urgent");yield return MapCheck("TimerPlan");
    Pause(true);yield return Snap("Paused");Pause(false);
    if(Flag("-expire")){
        timer=.01f;yield return null;yield return null;yield return Snap("Expired");
    }else Send("PlayerDown",action.Player.position);
    Test(failed&&HaveSave&&!OpenPlan(),"checkpoint");
    Load(true);while(busy)yield return null;
    yield return null;yield return null;yield return null;
    action.Controls=pilot;
    Test(Rescued&&CaseTaken&&Alarm&&Stage==Phase.Play,"restore");
    yield return Snap("Retry");
    var parking=Find("Parking");
    float nearest=999; Transform spot=null;
    for(int i=0;i<Mathf.Min(action.parkedBudget,parking.childCount);i++){
        var t=parking.GetChild(i);
        float dist=Vector3.Distance(t.position,action.Player.position);
        if(dist<nearest){nearest=dist;spot=t;}
    }
    Debug.Log("CAR nearest "+nearest+" "+spot.position);
    Place(spot.position-spot.right*1.35f);
    yield return Tap(KeyCode.E);
    Test(action.Seated,"enter getaway vehicle");
    if(action.Seated){
        Signal+=Collect;
        yield return Snap("Car");
        yield return Tap(KeyCode.V);
        Test(cues.Contains("DriverViewExternal")&&actors.Ziad.HeadRenderer.enabled,"chase view with Ziad");
        yield return Snap("Chase");yield return MapCheck("ChasePlan");
        yield return Tap(KeyCode.V);
        Test(cues.Contains("DriverViewCabin"),"return to cabin");
        yield return Snap("CabinAgain");
        Signal-=Collect;
        if(Flag("-driveWalk")){pilot.advance=1;yield return new WaitForSeconds(.45f);}
        yield return MapCheck("CarPlan");pilot.advance=0;
        for(int i=0;i<240&&!action.CompanionAboard&&!failed;i++)yield return null;
        Test(action.CompanionAboard,"Hesham boarded");
        if(Flag("-trip")){
            var parked=action.Player.position;
            yield return Tap(KeyCode.V);
            pilot.advance=1;yield return new WaitForSeconds(1.7f);
            pilot.advance=0;
            yield return Snap("Driving");
            Debug.Log("Trip distance "+Vector3.Distance(parked,action.Player.position));
            Test(Vector3.Distance(parked,action.Player.position)>1,"driving displacement");
            yield return MapCheck("MovingCarPlan");
            pilot.hold=KeyCode.Space;yield return new WaitForSeconds(2);
            pilot.hold=KeyCode.None;
            yield return Tap(KeyCode.V);
        }
        yield return Tap(KeyCode.E);
        Test(!action.Seated,"exit after V");
    }
    Place(Find("Ferry").position);
    Find("EscortTarget").position=action.Player.position+Vector3.right;
    yield return null;yield return null;
    Test(Stage==Phase.Finale,"departure");
    foreach(int t in new[]{2,4,6,8,11,12,13,14}){
        StopLine();if(t==8)Speak(7,2);ShotTime=t+.2f;yield return null;yield return Snap("F"+t);
    }
    ShotTime=15.999f;yield return null;yield return null;
    Test(Stage==Phase.Results&&!OpenPlan(),"results");yield return Snap("Result");
    Load();while(busy)yield return null;
    action.Controls=pilot;
    ShotTime=28;seekEnd=true;yield return null;yield return null;yield return null;
    Test(action.Seated&&Stage==Phase.Play&&!CaseTaken&&PlayerPrefs.GetInt(saveKey+".last")==7,"replay");
    yield return Tap(KeyCode.E);
    Place(Find("VanDoor").position+Vector3.left*1.3f);
    pilot.hold=KeyCode.E;
    for(int i=0;i<250&&!Rescued&&!failed;i++)yield return null;
    pilot.hold=KeyCode.None;
    Test(Rescued&&!CaseTaken,"rescue without payroll");
    Place(Find("Ferry").position);
    Find("EscortTarget").position=action.Player.position+Vector3.right;
    yield return null;yield return null;
    Test(Stage==Phase.Finale&&!CaseTaken,"second departure");
    ShotTime=6;yield return null;yield return Snap("NoCase");
    ShotTime=15.999f;yield return null;yield return null;
    Test(Stage==Phase.Results&&!HaveSave&&!PlayerPrefs.HasKey(DeliveryKey),"second ending");yield return Snap("OtherResult");
    Load(false,true);while(busy)yield return null;
    yield return Snap("Home");
    Debug.Log("PASS complete");Application.Quit();
#else
    yield break;
#endif
 }
}
}
