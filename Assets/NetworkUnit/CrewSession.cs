using UnityEngine;
using UnityEngine.Rendering.Universal;
using System.Collections.Generic;

namespace Harameya.Online {
 public sealed partial class CrewSession {
  bool map,panel,showCode;
  void CursorMode(){
   bool free=!Playing||panel||chatOpen||map;
   Cursor.lockState=free?CursorLockMode.None:CursorLockMode.Locked;
   Cursor.visible=free;
  }
  partial void ReadAlternate(ref Vector2 axes,ref bool sprint);
  void Update(){
   if(!opened||closed)return;
   Poll();
   if(Input.GetKeyDown(KeyCode.Escape)){
    if(chatOpen){chatOpen=false;entry="";}
    else if(map)map=false;
    else if(Playing)panel=!panel;
    else {Leave();return;}
    FlushVoice();
   }
   if(Playing&&!chatOpen&&!panel&&Input.GetKeyDown(KeyCode.M)){map=!map;FlushVoice();}
   if(Playing&&!panel&&!map&&!chatOpen&&(Input.GetKeyDown(KeyCode.Y)||Input.GetKeyDown(KeyCode.P))){
    chatOpen=focusChat=true;direct=Input.GetKeyDown(KeyCode.P);entry="";recipient=0;
    if(direct)NextPerson();monitor=false;StopMic();
   }
   if(!inside&&!pending){
    if(Input.GetKeyDown(KeyCode.F1))Connect(true);
    if(Input.GetKeyDown(KeyCode.F2))Connect(false);
    if(Input.GetKeyDown(KeyCode.PageUp))selected=(selected+6)%7;
    if(Input.GetKeyDown(KeyCode.PageDown))selected=(selected+1)%7;
   }
   bool active=Playing&&Me!=null&&!chatOpen&&!map&&!panel&&Application.isFocused;
   CursorMode();
   Vector2 axis=default;bool running=false;
   if(active){
    Me.yaw=Mathf.Repeat(Me.yaw+Input.GetAxisRaw("Mouse X")*2,360);
    pitch=Mathf.Clamp(pitch-Input.GetAxisRaw("Mouse Y")*2,-82,82);
    axis=Vector2.ClampMagnitude(new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical")),1);
    running=Input.GetKey(KeyCode.LeftShift);
    if(Input.GetKeyDown(KeyCode.E))Request(Order.Use);
    if(Input.GetKeyDown(KeyCode.G))Request(Order.Drop);
   }
   if(!Playing&&inside&&Me!=null&&Input.GetKeyDown(KeyCode.Return))Request(host?Order.Start:Order.Ready);
   ReadAlternate(ref axis,ref running);
   accum=Mathf.Min(.15f,accum+Time.unscaledDeltaTime);
   while(accum>=Step){accum-=Step;Sim(axis,running);}
   Show();
   if(Playing&&Me!=null){
    try{Capture();Listen();}
    catch(System.Exception){FlushVoice();enabledMic=false;notice="Audio unavailable. Text mode active.";noticeEnd=Now+4;}
   }
  }
  void ResetRoom(string reason){
   if(host&&net!=null)All(Pack(Message.End));
   net?.Stop();net=null;server=null;
   FlushVoice();
   foreach(var m in members.Values)if(m.motor)Destroy(m.motor.gameObject);
   members.Clear();links.Clear();lastActions.Clear();recent.Clear();ClearHistory();
   if(host||reason==""){ticket=secret="";}
   inside=pending=host=panel=chatOpen=map=showCode=enabledMic=false;
   round=Round.Lobby;epoch=tick=latest=local=nextId=reader=carrier=0;known=-1;
   error=reason;failure=null;entry=notice="";noticeEnd=0;
  }
  public void Leave(){if(closed)return;Close();Destroy(gameObject);}
  void OnDisable(){if(opened&&!closed)Close();}
  void Close(){
   closed=true;ResetRoom("");ticket=secret="";
   if(district)district.SetActive(false);
   if(view){
    view.transform.SetPositionAndRotation(oldPos,oldRot);view.fieldOfView=oldFov;
    view.clearFlags=oldClear;view.GetUniversalAdditionalCameraData().renderPostProcessing=oldPost;
   }
   Cursor.lockState=oldLock;Cursor.visible=oldCursor;Application.runInBackground=oldFocus;
   foreach(var mat in paint.Values)Destroy(mat);
   if(step)Destroy(step);if(alarmClip)Destroy(alarmClip);if(font)Destroy(font);
  }
 }
}
