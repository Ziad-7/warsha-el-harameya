using System;
using System.Collections;
using UnityEngine;
using static Harameya.FilmLink;
using static UnityEngine.Mathf;
namespace Harameya.Film {
public partial class Director {
 // Lives alongside the checkpoint. Pending requests never survive a restore.
 [Flags] enum Lead { Slip=1, Board=2, Tape=4, Witness=8, Called=16, Confirmed=32, Log=64, Text=128, Answered=256, Missed=512, Alarmed=1024, Queued=2048, Relay=4096, Booked=8192, Tuned=16384 }
 Lead lead;
 string DeliveryKey=>saveKey+".Delivery.v1";
 bool Has(Lead f)=>(lead&f)==f;
 void StoreLead(){
    if(Stage!=Phase.Play||!HaveSave)return;
    PlayerPrefs.SetInt(DeliveryKey,(int)(lead&~Lead.Queued));
    PlayerPrefs.Save();
 }
 void Mark(Lead f){if(!Has(f)){lead|=f;StoreLead();}}
 float messageLeft,requestLeft,ringLeft,streetAge;
 int message;
 bool phoning,crewActive;
 GameObject crewRoot,crewAsset;
 string crewError;
 string[] speakers,translations;
 void ReadLines(){
    speakers=new string[17];translations=new string[17];
    foreach(var row in Resources.Load<TextAsset>("Ferry/Delivery").text.Split('\n')){
        var fields=row.TrimEnd('\r').Split('\t');
        if(fields.Length==8&&int.TryParse(fields[0],out int i)){
            speakers[i]=fields[4];translations[i]=fields[7];
        }
    }
    crewAsset=Resources.Load<GameObject>("Film/CrewSession");
 }
 void Say(int i,float t=4){message=i;messageLeft=t;}
 void MessageBox(int i,float y){
    if(subtitles==2||i==0)return;
    const int w=710;
    Box(285,y,w,76,new Color(.013f,.022f,.025f,captionBackdrop==0?.66f:captionBackdrop==1?.86f:1));
    Box(285,y,3,76,gold);
    Text(292,y+4,696,19,speakers[i],13,gold,true);
    if(subtitles==0)Logo("Delivery"+i.ToString("00"),299,y+25,682,29+8*captionSize,paper);
    else Text(292,y+22,696,49,translations[i],16+2*captionSize,paper,true);
 }
 void StoryStart(bool resume){
    if(resume){
        lead=(Lead)PlayerPrefs.GetInt(DeliveryKey,0)&~Lead.Queued;
        Alarm|=Has(Lead.Alarmed);
    }else{
        PlayerPrefs.DeleteKey(DeliveryKey);
        lead=prepared?lead:0;
    }
    prepared=false;streetAge=0;requestLeft=messageLeft=ringLeft=0;message=0;
 }
 void StreetTick(float dt){
    if(messageLeft>0)messageLeft-=dt;
    if(!exited)return;
    streetAge+=dt;
    if(!Rescued&&streetAge>9&&!Has(Lead.Missed)&&!Has(Lead.Answered)){
        if(ringLeft==0){ringLeft=8;Ring();}
        ringLeft-=dt;
        if(ringLeft<=0){ringLeft=0;Mark(Lead.Missed);LCD();}
    }
    if(requestLeft>0&&((requestLeft-=dt)<=0||action.PickupStatus=="Blocked")){
        requestLeft=0;
        lead&=~Lead.Queued;StoreLead();if(warning<=0)Say(11,3);LCD();
    }
    if(!Rescued&&Has(Lead.Board)&&!Has(Lead.Witness)&&!Find("MarketLife")&&
       Find("Market")&&Vector3.Distance(Find("Market").position,action.Player.position)<24){
        Mark(Lead.Witness);Say(15);LCD();
    }
 }
 void CallRide(){
    // A checkpoint remembers the conversation, but the old car doesn't survive a level reload.
    if(Has(Lead.Queued))return;
    if(action.PickupStatus=="Ready"){Mark(Lead.Called|Lead.Confirmed);Say(12);return;}
    lead&=~Lead.Confirmed;
    requestLeft=24;lead|=Lead.Queued;Mark(Lead.Called);Say(6);
    Send("CallPickup",action.Player.position);
 }
 int EndingNote(int flags)=>((Lead)flags&Lead.Called)!=0?16:((Lead)flags&Lead.Board)!=0?9:10;
 void StorySignal(string k){
    switch(k){
      case "MarketMet":if(!Has(Lead.Witness)){Mark(Lead.Witness);if(Has(Lead.Board))Say(5,5);}break;
      case "PickupReady":
        if(Has(Lead.Queued)){
            requestLeft=0;lead&=~Lead.Queued;Mark(Lead.Confirmed);Say(12);
        }break;
      case "Rescue":case "PlayerDown":case "VehicleEnter":case "FerryReached":
        ringLeft=messageLeft=0;Stow(true);break;
      case "Alarm":Mark(Lead.Alarmed);break;
      case "MarketGateOpen":case "MarketDistracted":Mark(Lead.Relay);break;
    }
    LCD();
 }
 void FinishDelivery(){
    PlayerPrefs.SetInt(DeliveryKey+".ending",(int)(lead&~Lead.Queued));
    PlayerPrefs.DeleteKey(DeliveryKey);
 }
 void BeginCrew(GameObject prefab){
    if(!prefab||crewActive||flat||busy||Stage!=Phase.Menu)return;
    crewActive=true;crewError=null;
    menu.gameObject.SetActive(false);rainGlass.SetActive(false);
    StopLine();fx.Stop();music.Stop();weather.Stop();FilmLink.Reset();FilmLink.View=cam;
    try{
        crewRoot=Instantiate(prefab);
        if(!crewRoot.activeSelf)crewRoot.SetActive(true);
        bool ready=false;
        foreach(var b in crewRoot.GetComponents<MonoBehaviour>()){
            if(b&&b.GetType().GetMethod("OpenCrew",new[]{typeof(Camera)})!=null)ready=true;
        }
        if(!ready)throw new InvalidOperationException("Crew receiver missing");
        crewRoot.SendMessage("OpenCrew",cam,SendMessageOptions.RequireReceiver);
    }catch(Exception e){
        Debug.LogWarning(e.Message);crewError="CREW UNAVAILABLE";
        if(crewRoot)Destroy(crewRoot);
    }
 }
 void BackFromCrew(){
    FilmLink.Reset();FilmLink.View=cam;
    Time.timeScale=1;AudioListener.pause=false;cam.enabled=true;
    cam.nearClipPlane=.018f;cam.farClipPlane=500;cam.targetTexture=null;
    cam.GetComponent<AudioListener>().enabled=true;
    SetWorldLook(false);menu.gameObject.SetActive(true);rainGlass.SetActive(true);
    TitleCamera();CursorMode(false);panel=row=0;
    music.volume=weather.volume=0;music.Play();weather.Play();crewActive=false;
 }
 // Drive the loader explicitly so failed asynchronous setups also restore the menu.
 IEnumerator GuardLoad(bool resume,bool home){
    var task=Change(resume,home);
    while(true){
        object wait;
        try{if(!task.MoveNext())break;wait=task.Current;}
        catch(Exception ex){Debug.LogException(ex);break;}
        yield return wait;
    }
    if(!busy)yield break;
    yield return Change(false,true);
    crewError="LOAD INTERRUPTED   /   CHECKPOINT KEPT";
 }
}
}
