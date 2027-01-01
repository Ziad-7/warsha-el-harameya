using UnityEngine;
using Harameya.Cast;
using System.Collections.Generic;
using UnityEngine.Rendering.Universal;

namespace Harameya.Online {
 public sealed partial class CrewSession {
  Camera view;
  GameObject district;
  Transform stand,goods,loose,preview;
  Light portrait;AudioClip step;float stride;
  int previewFace=-1;
  AudioClip alarmClip;
  Vector3 oldPos;Quaternion oldRot;
  float oldFov;
  CameraClearFlags oldClear;
  bool oldPost,oldCursor,oldFocus;
  CursorLockMode oldLock;
  readonly Dictionary<int,Material> paint=new();
  readonly Dictionary<int,CastActor> cast=new();

  public void OpenCrew(Camera camera){
   if(opened||!camera)return;
   opened=true;view=camera;oldPos=view.transform.position;oldRot=view.transform.rotation;oldFov=view.fieldOfView;
   oldClear=view.clearFlags;oldPost=view.GetUniversalAdditionalCameraData().renderPostProcessing;
   oldLock=Cursor.lockState;oldCursor=Cursor.visible;oldFocus=Application.runInBackground;
   Application.runInBackground=true;
   view.clearFlags=CameraClearFlags.Skybox;view.GetUniversalAdditionalCameraData().renderPostProcessing=true;
   var source=Resources.Load<GameObject>("Film/Cast");
   if(source)foreach(var actor in source.GetComponentsInChildren<CastActor>(true)){
    int i=System.Array.IndexOf(Names,actor.CharacterName);if(i>=0)cast[i]=actor;
   }
   district=Instantiate(Resources.Load<GameObject>("Film/District"),transform);
   FilmLink.Begin();FilmLink.SetStage(Phase.Play);Physics.SyncTransforms();
   Layout();CarveAudio();CursorMode();
  }
  Vector3 ClearSpot(Vector3 p){
   for(int i=0;i<49;i++){
    Vector3 q=p+Quaternion.Euler(0,i*45,0)*Vector3.forward*((i+7)/8*.65f);
    if(!Physics.Raycast(q+Vector3.up*1.2f,Vector3.down,out var h,2.5f,1,QueryTriggerInteraction.Ignore)||h.normal.y<.72f)continue;
    q=h.point+Vector3.up*.05f;
    if(!Physics.CheckCapsule(q+Vector3.up*.36f,q+Vector3.up*1.53f,.31f,1,QueryTriggerInteraction.Ignore))return q;
   }
   return p;
  }
  Transform Root(string name,Vector3 pos){
   var t=new GameObject(name).transform;t.SetParent(transform,false);t.position=pos;return t;
  }
  Transform Block(Transform parent,Vector3 pos,Vector3 size,int rgb){
   var piece=GameObject.CreatePrimitive(PrimitiveType.Cube);
   piece.GetComponent<Collider>().enabled=false;Destroy(piece.GetComponent<Collider>());
   piece.transform.SetParent(parent,false);piece.transform.localPosition=pos;piece.transform.localScale=size;
   if(!paint.TryGetValue(rgb,out var mat)){
    mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
    mat.color=new Color32((byte)(rgb>>16),(byte)(rgb>>8),(byte)rgb,255);paint[rgb]=mat;
   }
   piece.GetComponent<Renderer>().sharedMaterial=mat;return piece.transform;
  }
  void Sheet(Transform t,float y){
   Block(t,new(0,y,0),new(.52f,.038f,.4f),0xf6dfae);
   for(int j=0;j<5;j++)Block(t,new(-.07f,y+.022f,j*.049f-.085f),new(.27f,.005f,.01f),0x423532);
   Block(t,new(.145f,y+.023f,-.06f),new(.1f,.006f,.1f),0xa93422);
  }
  void Layout(){
   portrait=Root("Ledger lamp",Vector3.zero).gameObject.AddComponent<Light>();
   portrait.range=3;portrait.color=new Color(1,.84f,.66f);portrait.intensity=2.3f;
   var rng=new System.Random(441);var sound=new float[2350];float rumble=0;
   for(int j=0;j<sound.Length;j++){
    rumble=Mathf.Lerp(rumble,(float)rng.NextDouble()-.5f,.22f);
    sound[j]=(rumble+.08f*Mathf.Sin(j*.026f))*Mathf.Exp(-j/545f);
   }
   step=AudioClip.Create("Sole",sound.Length,1,16000,false);step.SetData(sound,0);
   Vector3 m=FilmLink.Find("Market").position;
   var life=FilmLink.Find("MarketLife");
   if(life&&life.Find("Witness") is Transform w)m=ClearSpot(w.position+w.forward*2);
   dispatch=ClearSpot(m+new Vector3(-2,0,-3));depot=ClearSpot(m+Vector3.forward*3);
   if(Vector3.Distance(dispatch,depot)<5){dispatch=ClearSpot(new(-112,0,31));depot=ClearSpot(new(-110,0,37));}
   Vector3 pier=FilmLink.Find("Ferry").position;
   dock=ClearSpot(pier+Vector3.left*16);lever=ClearSpot(pier+new Vector3(-21,0,2));
   stand=Root("Office copy",dispatch);
   Block(stand,new(0,.92f,0),new(1.45f,.11f,.77f),0x734530);
   foreach(int s in new[]{-1,1}){
    Block(stand,new(s*.57f,.45f,0),new(.13f,.9f,.59f),0x414038);
    Block(stand,new(s*.6f,1.32f,.29f),new(.045f,.85f,.045f),0x363834);
   }
   Block(stand,new(0,1.73f,.29f),new(1.31f,.18f,.07f),0x28655f);Sheet(stand,1);
   goods=Root("Shipping copy",depot);Sheet(goods,.945f);
   for(int i=0;i<3;i++){
    crates[i]=ClearSpot(depot+Vector3.right*((i-1)*2.75f));
    var c=Root(Marks[i],crates[i]);c.SetParent(goods,true);
    Block(c,new(0,.47f,0),new(1.18f,.9f,.93f),0x9b6535);
    for(int j=0;j<5;j++)Block(c,new(0,.1f+j*.18f,-.475f),new(1.2f,.16f,.05f),j%2==0?0xb7824b:0xc28f54);
    foreach(int s in new[]{-1,1})Block(c,new(.425f*s,.47f,0),new(.06f,.94f,1.03f),0x363a35);
    Block(c,new(0,.5f,-.516f),new(.66f,.37f,.02f),0xf6dfae);
    Block(c,new(0,.5f,-.532f),new(.52f,.083f,.02f),new[]{0x337665,0x9a3427,0x344d79}[i]);
   }
   loose=Root("Dispatch packet",depot);Sheet(loose,.24f);
   var post=Root("Ferry release",lever);
   Block(post,new(0,.58f,0),new(.25f,1.16f,.25f),0x414743);
   Block(post,new(0,1.18f,0),new(.49f,.42f,.34f),0xbb5528);
   Block(post,new(-.21f,1.23f,0),new(.19f,.24f,.15f),0xf3dfb1);
  }
  Transform Model(int index,Transform parent,out CastActor actor){
   var prefab=Resources.Load<GameObject>("Film/Peers/"+Names[index]);
   actor=null;Transform t;
   if(prefab)t=Instantiate(prefab,parent).transform;
   else if(cast.TryGetValue(index,out var original)){
    actor=Instantiate(original,parent);t=actor.transform;
    actor.SetBodyVisible(true);if(actor.Handcuffs)actor.Handcuffs.SetCuffed(false);
    if(actor.Skeleton){
     actor.Skeleton.ResetToBindPose();
     var collar=GameObject.CreatePrimitive(PrimitiveType.Sphere);
     collar.GetComponent<Collider>().enabled=false;Destroy(collar.GetComponent<Collider>());
     collar.transform.SetParent(actor.Skeleton.Neck,false);collar.transform.localPosition=new(0,.009f,-.007f);
     collar.transform.localScale=new(.121f,.147f,.117f);
     if(!paint.TryGetValue(-1,out var skin)){
      skin=new Material(Shader.Find("Universal Render Pipeline/Lit")){color=new Color(.46f,.27f,.19f)};paint[-1]=skin;
     }
     collar.GetComponent<Renderer>().sharedMaterial=skin;actor.NeckInsert=collar;
    }
   }else{
    t=Root(Names[index]+" stand-in",Vector3.zero);t.SetParent(parent,false);
    Block(t,new(0,.85f,0),new(.44f,1.52f,.28f),0x345050);
    Block(t,new(0,1.65f,0),new(.24f,.26f,.25f),0x976b45);
   }
   t.localPosition=Vector3.zero;t.localRotation=Quaternion.identity;
   foreach(var c in t.GetComponentsInChildren<Collider>(true))c.enabled=false;
   t.gameObject.SetActive(true);return t;
  }
  void SetPosition(Member m,Vector3 p){
   m.motor.enabled=false;m.motor.transform.position=p;m.motor.enabled=true;m.pos=m.target=p;
  }
  void Spawn(Member m,Vector3 p){
   if(!m.motor){
    var t=Root(m.Name,p);t.gameObject.layer=2;
    m.motor=t.gameObject.AddComponent<CharacterController>();
    m.motor.height=1.78f;m.motor.center=Vector3.up*.9f;m.motor.radius=.31f;m.motor.stepOffset=.34f;
    m.motor.detectCollisions=host||m.id==local;
    if(m.id!=local){
     m.visual=Model(m.face,t,out m.actor);
     m.mouth=m.visual.Find("Voice");
     if(!m.mouth){m.mouth=Root("Voice",p);m.mouth.SetParent(t,false);m.mouth.localPosition=Vector3.up*1.57f;}
    }
   }
   m.motor.gameObject.SetActive(true);m.velocity=Vector3.zero;m.stick=default;SetPosition(m,p);
  }
  void Show(){
   stand.gameObject.SetActive(Playing);goods.gameObject.SetActive(round==Round.Search);
   loose.gameObject.SetActive(round==Round.Carry);float dt=Time.unscaledDeltaTime;
   if(!Playing||Me==null||!Me.motor){
    if(previewFace!=selected||!preview){
     if(preview)Destroy(preview.gameObject);
     preview=Model(selected,transform,out _);previewFace=selected;
    }
    portrait.enabled=true;preview.gameObject.SetActive(true);preview.position=dispatch+Vector3.back*4;preview.rotation=Quaternion.Euler(0,189,0);portrait.transform.position=preview.position+new Vector3(-.88f,2.09f,-1.1f);
    view.fieldOfView=33;view.transform.SetPositionAndRotation(preview.position+new Vector3(-.43f,1.48f,-1.52f),Quaternion.identity);return;
   }
   portrait.enabled=false;if(preview)preview.gameObject.SetActive(false);
   view.fieldOfView=71;
   foreach(var m in members.Values)if(m!=Me&&m.online&&m.motor){
    if(!host){
     m.pos=Vector3.Lerp(m.pos,m.target,1-Mathf.Exp(-dt*18));m.motor.transform.position=m.pos;
    }
    m.facing=Mathf.LerpAngle(m.facing,m.yaw,1-Mathf.Exp(-dt*18));
    m.visual.rotation=Quaternion.Euler(0,m.facing,0);
    if(m.actor&&m.actor.Skeleton)m.actor.Skeleton.ApplyLocomotion(Now,m.velocity.magnitude,0);
    else{
     m.visual.SendMessage("SetPeerMotion",m.visual.InverseTransformDirection(m.velocity),SendMessageOptions.DontRequireReceiver);
     m.visual.SendMessage("SetPeerPose",carrier==m.id?"Carry":"Idle",SendMessageOptions.DontRequireReceiver);
     m.visual.SendMessage("SetPeerSpeech",Speaking(m)?1f:0f,SendMessageOptions.DontRequireReceiver);
    }
   }
   stride+=Me.velocity.magnitude*dt;if(stride>2){stride=0;AudioSource.PlayClipAtPoint(step,Me.pos,.44f);}
   var eye=Me.pos+Vector3.up*(1.58f+.019f*Mathf.Sin(Now*12)*Mathf.Clamp01(Me.velocity.magnitude));
   view.transform.SetPositionAndRotation(eye,Quaternion.Euler(pitch,Me.yaw,0));
   if(carrier!=0&&members.TryGetValue(carrier,out var c)){
    loose.position=carrier==local?view.transform.TransformPoint(.24f,-.52f,.59f):c.pos+Vector3.up*.82f+c.motor.transform.forward*.32f;
    loose.rotation=Quaternion.Euler(0,c.yaw,0);
   }else loose.position=paper;
  }
 }
}
