using UnityEngine;
using System.Collections;
using System.IO;
using static Harameya.FilmLink;
namespace Harameya.Film {
public interface IBlocking {void Use();void Warp(string id);void Walk(float dt);}
public partial class Director {
 IEnumerator Review(){
#if FERRY_PREVIEW
    var end=new WaitForEndOfFrame();
    void Check(bool ok,string label){
        if(!ok){Debug.LogError("BAD "+label);Application.Quit(3);throw new System.Exception(label);}
        Debug.Log("FERRY OK "+label);
    }
    IEnumerator Snap(string key){
        yield return end;
        var tex=ScreenCapture.CaptureScreenshotAsTexture();
        if(key=="Menu"){
            var pixels=tex.GetPixels32();long brightness=0;
            for(int i=0;i<pixels.Length;i+=79)brightness+=pixels[i].r;
            Check(brightness>pixels.Length/79,"nonblack capture");
        }
        File.WriteAllBytes(key+".jpg",tex.EncodeToJPG(93));Destroy(tex);
    }
    yield return null;yield return null;yield return null;
    float start=Time.realtimeSinceStartup;
    int frames=Time.frameCount;
    yield return new WaitForSecondsRealtime(1.6f);
    Debug.Log("FERRY title fps after warmup "+(Time.frameCount-frames)/(Time.realtimeSinceStartup-start)+" "+Screen.width+"x"+Screen.height);
    Check(Rows()[row]=="NEW GAME"&&Rows()[1]=="MISSION SELECT","initial focus");
    yield return Snap("Menu");
    ContactPrints();panel=1;yield return Snap("Select");panel=2;yield return Snap("Settings");panel=0;
    bool film=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rushes")>=0;
    if(film){
        Time.captureFramerate=15;
        foreach(var clip in new[]{latch,horn,knock,bell}){
            float[] data=new float[clip.samples];clip.GetData(data,0);
            using var file=new BinaryWriter(File.Create(clip.name+".raw"));
            foreach(var sample in data)file.Write(sample);
        }
    }
    Load();while(busy)yield return null;
    Check(Stage==Phase.Intro,"intro loaded");
    if(film){
        int n=0;Vector3 last=default;Quaternion turn=default;
        while(Stage==Phase.Intro&&n<910){
            yield return Snap("Take"+(n++).ToString("D4"));
            if(Stage==Phase.Intro){last=cam.transform.position;turn=cam.transform.rotation;}
        }
        Check(Stage==Phase.Play&&Vector3.Distance(cam.transform.position,last)<.02f&&Quaternion.Angle(turn,cam.transform.rotation)<1,"natural eye match");
        Check(n>=899&&n<=906,"continuous opening "+n);
        for(int k=0;k<99;k++){
            if(k==18)world.GetComponentInChildren<IBlocking>().Use();
            if(k>22)world.GetComponentInChildren<IBlocking>().Walk(1f/15);
            yield return Snap("Take"+(n++).ToString("D4"));
        }
        Time.captureFramerate=0;
    }else{
        foreach(float t in new[]{3f,9,16,18,19,23,24,28,30,33,36,40,45,49,51,54,57,59}){
            ShotTime=t-.02f;TickShot(t);
            yield return null;if(t==19||t==45){line=t==19?2:4;lineLeft=1;}
            yield return Snap("At"+(int)t);StopLine();
        }
    }
    for(int i=0;i<3;i++){
        if(i>0||Stage!=Phase.Intro){Load();while(busy)yield return null;}
        ShotTime=new[]{2,28,52}[i];seekEnd=true;
        yield return null;
        yield return end;var p=cam.transform.position;var q=cam.transform.rotation;
        Check(Vector3.Distance(Find("HeroCar").position,Find("CarStart").position)<.01f&&Vector3.Distance(Find("PrisonVan").position,Find("VanStop").position)<.01f,"vehicle marks "+i);
        yield return null;yield return end;
        Check(Stage==Phase.Play&&cam.fieldOfView==65&&Vector3.Distance(p,cam.transform.position)<.02f&&Quaternion.Angle(q,cam.transform.rotation)<1,"eye match "+i);
    }
    yield return Snap("Passenger");
    Check(Find("HeroCar").position==Find("CarStart").position,"stable handoff");
    var proxy=world.GetComponentInChildren<IBlocking>();
    proxy.Use();yield return null;Check(exited,"left car");
    yield return Snap("Street");
    Send("FerryReached",Vector3.zero);Check(Stage==Phase.Play,"premature boarding refused");
    Send("PlayerDown",Vector3.zero);Check(failed&&HaveSave,"retry available");
    for(int i=0;i<2;i++){
        Load(i==0);while(busy)yield return null;
        if(i!=0)seekEnd=true;
        yield return null;
        yield return end;yield return null;yield return end;
        Check(Stage==Phase.Play&&!Rescued,"fresh checkpoint");
        if(i==0){
            Pause(true);Check(Rows()[row]=="RESUME","pause focus");Pause(false);
        }
        proxy=world.GetComponentInChildren<IBlocking>();
        proxy.Use();
        if(i==1){proxy.Warp("Payroll");proxy.Use();Send("Alarm",Vector3.zero);}
        proxy.Warp("VanDoor");yield return null;proxy.Use();
        Check(Rescued&&CaseTaken==(i==1),"case and rescue "+i);
        yield return null;Check(timer==150&&warning>0,"warning precedes countdown");
        warning=0;Pause(true);var before=timer;yield return null;yield return null;Check(timer==before,"pause");Pause(false);
        timer=.001f;yield return null;yield return end;Check(failed,"timeout");
        Load(true);while(busy)yield return null;yield return null;yield return end;yield return null;yield return end;
        Check(Stage==Phase.Play&&Rescued&&CaseTaken==(i==1)&&Alarm==(i==1)&&timer>149,"restore "+i);
        proxy=world.GetComponentInChildren<IBlocking>();
        proxy.Warp("Ferry");yield return null;proxy.Use();Check(Stage==Phase.Finale,"boarding");
        ShotTime=3;yield return null;yield return Snap("Deck"+i);
        ShotTime=6;yield return null;yield return Snap("Case"+i);
        ShotTime=8;yield return null;yield return Snap("Last"+i);
        ShotTime=15.999f;yield return null;yield return end;
        Check(Stage==Phase.Results&&PlayerPrefs.GetInt(saveKey+".last")==1+6*i&&!HaveSave,"ending "+i);yield return Snap("Result"+i);
    }
    Load(false,true);while(busy)yield return null;Check(Stage==Phase.Menu&&!HaveSave,"menu restored");Debug.Log("FERRY COMPLETE");Application.Quit();
#else
    yield break;
#endif
 }
}
}
