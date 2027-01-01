using System.Collections;
using System.IO;
using UnityEngine;
using static Harameya.FilmLink;

namespace Harameya.Film {
public partial class Director {
#if FERRY_QA
 sealed class Pilot:Gameplay.IControls {
    public KeyCode tap,hold;
    public float advance;
    public bool Down(KeyCode k)=>tap==k;
    public bool Held(KeyCode k)=>hold==k;
    public float Axis(string s)=>s=="Vertical"?advance:0;
 }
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
        File.WriteAllBytes(id+".jpg",shot.EncodeToJPG(94));Destroy(shot);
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
        Test(streets.Count>0&&blocks.Count>0,"plan geometry");
        foreach(var f in new[]{Vector3.forward,Vector3.right,Vector3.back,Vector3.left}){
            var direction=Azimuth(f,-42);
            Test(Mathf.Abs(Mathf.DeltaAngle(direction,Vector3.SignedAngle(Vector3.forward,f,Vector3.up)))<.01f,"heading "+direction);
        }
        Test(Azimuth(Vector3.up,87)==87,"vertical");
        yield return Snap(id);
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
    yield return new WaitForSecondsRealtime(1.5f);
    yield return Snap("Menu");
    panel=2;yield return Snap("Options");panel=0;
    Load();while(busy)yield return null;
    Test(Stage==Phase.Intro&&!OpenPlan(),"load");
    var pilot=new Pilot();action.Controls=pilot;
    foreach(var a in new[]{actors.Ziad,actors.Seif,actors.Gomaa,actors.Hesham,actors.Wageeh,actors.Fathallah,actors.Essmat})
        Test(a&&a.HeadRenderer&&a.HeadRenderer.sharedMesh&&a.HeadRenderer.sharedMesh.vertexCount>2000,a.name+" scan");
    if(Flag("-rushes")){
        Time.captureFramerate=24;
        int n=0;
        while(Stage==Phase.Intro&&n<1470)yield return Snap("Take"+(n++).ToString("D4"));
        Test(Stage==Phase.Play,"continuous handoff");
        for(int i=0;i<145;i++){
            pilot.tap=i==18?KeyCode.E:KeyCode.None;pilot.advance=i>29?1:0;
            yield return Snap("Take"+(n++).ToString("D4"));
        }
        pilot.advance=0;Time.captureFramerate=0;
    }else{
        foreach(int t in new[]{3,8,12,16,18,20,23,24,27,29,30,33,36,37,38,40,42,45,49,51,54,56,58,59}){
            StopLine();ShotTime=t-.03f;TickShot(t);
            for(int i=1;i<=6;i++)if(t>=starts[i]&&t<starts[i]+dur[i])Speak(i,dur[i]);
            yield return null;yield return Snap("T"+t);
        }
        StopLine();seekEnd=true;yield return null;yield return end;
        var pose=cam.transform.position;var rot=cam.transform.rotation;
        yield return null;yield return end;
        Debug.Log("MATCH m "+Vector3.Distance(pose,cam.transform.position)+" deg "+Quaternion.Angle(rot,cam.transform.rotation)+" fov "+cam.fieldOfView);
        Test(Stage==Phase.Play&&action.Seated,"passenger");
        yield return Snap("Seat");yield return MapCheck("SeatPlan");
        pilot.tap=KeyCode.E;yield return null;pilot.tap=KeyCode.None;
        yield return new WaitForSeconds(.5f);
    }
    Test(exited&&!action.Seated,"exit");
    yield return Snap("Road");yield return MapCheck("FootPlan");
    pilot.tap=KeyCode.Mouse0;pilot.hold=KeyCode.Mouse0;yield return null;
    pilot.tap=pilot.hold=KeyCode.None;yield return Snap("Fire");
    void Place(Vector3 p){
        var cc=action.Player.GetComponent<CharacterController>();
        if(cc)cc.enabled=false;
        action.Player.position=p+Vector3.up*.08f;
        if(cc)cc.enabled=true;
        Physics.SyncTransforms();
    }
    IEnumerator Tap(KeyCode key){pilot.tap=key;yield return null;pilot.tap=KeyCode.None;yield return null;}
    Place(Find("Payroll").position+Vector3.left);
    yield return Tap(KeyCode.E);yield return Snap("Payroll");
    Test(CaseTaken,"case pickup");
    Place(Find("VanDoor").position+Vector3.left*1.35f);
    pilot.hold=KeyCode.E;
    yield return new WaitForSeconds(.5f);yield return Snap("Van");
    for(int i=0;i<200&&!Rescued&&!failed;i++)yield return null;
    pilot.hold=KeyCode.None;
    Test(Rescued,"rescue");
    yield return Snap("Free");yield return MapCheck("RescuePlan");
    Pause(true);yield return Snap("Paused");Pause(false);
    Send("PlayerDown",action.Player.position);
    Test(failed&&HaveSave&&!OpenPlan(),"checkpoint");
    Load(true);while(busy)yield return null;
    yield return null;yield return null;yield return null;
    action.Controls=pilot;
    Test(Rescued&&CaseTaken&&Stage==Phase.Play,"restore");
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
    if(action.Seated){
        yield return Snap("Car");yield return MapCheck("CarPlan");
        for(int i=0;i<240&&!action.CompanionAboard&&!failed;i++)yield return null;
        Debug.Log("CAR aboard "+action.CompanionAboard);
        yield return Tap(KeyCode.E);
    }else Debug.LogWarning("CAR failed to enter");
    Place(Find("Ferry").position);
    Find("EscortTarget").position=action.Player.position+Vector3.right;
    yield return null;yield return null;
    Test(Stage==Phase.Finale,"departure");
    foreach(int t in new[]{2,4,6,8,11,12,13}){
        StopLine();if(t==8)Speak(7,2);ShotTime=t+.2f;yield return null;yield return Snap("F"+t);
    }
    ShotTime=15.999f;yield return null;yield return null;
    Test(Stage==Phase.Results&&!OpenPlan(),"results");yield return Snap("Result");
    Load();while(busy)yield return null;
    action.Controls=pilot;
    ShotTime=28;seekEnd=true;yield return null;yield return null;yield return null;
    Test(action.Seated&&Stage==Phase.Play&&!CaseTaken,"replay");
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
    Test(Stage==Phase.Results&&!HaveSave,"second ending");
    Load(false,true);while(busy)yield return null;
    yield return Snap("Home");
    Debug.Log("PASS complete");Application.Quit();
#else
    yield break;
#endif
 }
}
}
