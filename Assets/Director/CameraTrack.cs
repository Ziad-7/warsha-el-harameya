using UnityEngine;
using static UnityEngine.Mathf;
using static Harameya.FilmLink;
namespace Harameya.Film {
public partial class Director {
 RenderTexture rearImage;
 Material silver;
 Material rearPane;
 void SetRevealGlass(){
    // District uses double-sided premultiplied glass. Two bright reflections were
    // masking Hesham. Use a single low-reflectance surface only on this story van.
    var van=Find("PrisonVan");
    if(!van)return;
    foreach(var pane in van.GetComponentsInChildren<Renderer>(true)){
        if(pane.name!="GlassPane"||!pane.transform.parent||pane.transform.parent.name!="RearGlass")continue;
        if(!rearPane){
            rearPane=new Material(Resources.Load<Shader>("Ferry/Glass")){name="Van / recognition"};
            rearPane.SetFloat("_Mode",-1);
            rearPane.SetColor("_Tint",new Color(.38f,.55f,.62f,.14f));
        }
        pane.sharedMaterial=rearPane;
        break;
    }
 }
 Transform mirror;
 void RearView(Transform car,bool backSeat=false){
    if(!mirror){
        mirror=Backlot.Node(car,"Driver insert",new(0,1.337f,.617f));
        mirror.localScale=new(.30f,.10f,1);
        mirror.gameObject.AddComponent<MeshFilter>().sharedMesh=Resources.GetBuiltinResource<Mesh>("Quad.fbx");
        if(!rearImage){
            rearImage=new RenderTexture(768,256,24);
            silver=new Material(Resources.Load<Shader>("Ferry/Mirror"));
            silver.SetTexture("_Image",rearImage);
        }
        mirror.gameObject.AddComponent<MeshRenderer>().sharedMaterial=silver;
    }
    var eyes=Find(backSeat?"SeifEyes":"GomaaEyes").position;
    mirror.gameObject.SetActive(false);
    var prior=cam.targetTexture;
    try{
        cam.targetTexture=rearImage;
        cam.transform.position=eyes+car.rotation*new Vector3(.175f,.058f,.304f);
        cam.transform.LookAt(eyes-Vector3.up*.009f);
        cam.fieldOfView=19;
        cam.Render();
    }finally{cam.targetTexture=prior;}
    mirror.gameObject.SetActive(true);
    if(backSeat){
        cam.transform.position=car.TransformPoint(new Vector3(.032f,1.167f,-.498f));
        cam.transform.rotation=car.rotation*Quaternion.Euler(1,-6,0);
        mirror.rotation=car.rotation;
        cam.fieldOfView=39;
        return;
    }
    cam.transform.position=car.TransformPoint(new Vector3(.105f,1.258f,.282f));
    cam.transform.LookAt(mirror.position);
    mirror.rotation=cam.transform.rotation;
    cam.fieldOfView=31;
 }
 void FrameShot(){
    float t=ShotTime;
    Transform car=Find("HeroCar"),van=Find("PrisonVan"),eyes=Find("ZiadEyes");
    Vector3 P(string key)=>Find(key).position;
    if(actors&&Stage==Phase.Intro&&t>=55)actors.Ziad.HeadRenderer.enabled=false;
    float U(float a,float b)=>SmoothStep(0,1,InverseLerp(a,b,t));
    void Shot(Vector3 p,Vector3 target,float lens,float roll=0){
        Vector3 wobble=new Vector3(Sin(t*2.2f),Cos(t*3.73f),Sin(t*1.2f))*.0018f*motion;
        cam.transform.SetPositionAndRotation(p+wobble,Quaternion.LookRotation(target-p)*Quaternion.Euler(0,0,roll+motion*.09f*Sin(t*3)));
        cam.fieldOfView=lens;
    }
    void Local(Transform root,Vector3 offset,Vector3 look,float lens,float roll=0)=>Shot(root.TransformPoint(offset),root.TransformPoint(look),lens,roll);
    void Face(string id,Vector3 local,float lens,float tilt){
        var focus=P(id)-Vector3.up*.028f;
        Shot(focus+car.rotation*local,focus,lens,tilt);
    }
    if(mirror)mirror.gameObject.SetActive(false);
    fade=0;
    if(Stage==Phase.Finale){
        var deck=P("FerryDeck");
        if(t<5)Shot(deck+new Vector3(2.5f-2*U(0,5),1.59f,-4.7f),deck+Vector3.up*1.08f,35);
        else if(t<7)Shot(P("SeifEyes")+new Vector3(.62f,-.19f,-2.35f),P("SeifEyes")+Vector3.right*.61f-Vector3.up*(CaseTaken?.408f:.385f),48,-1);
        else if(t<11)Shot(P("HeshamEyes")+new Vector3(.115f,.04f,-.79f+.124f*U(7,11)),P("HeshamEyes")-Vector3.up*.046f,39);
        else if(t<11.96f)Shot(P("GomaaEyes")+new Vector3(-.16f,.04f,-.58f),P("GomaaEyes"),36);
        else {
            var recorder=rehearsal?Find("Tape"):Find("FinaleTape");
            Local(recorder,new(.065f,.307f,-.22f),new(-.012f,.04f,0),34,4);
        }
        fade=rehearsal?U(14.7f,15.03f):U(13.12f,13.62f);return;
    }
    rainGlass.SetActive(t>=15&&t<55&&(rehearsal||t<18||t>=26&&t<35.37f||t>=37&&t<43||t>=47.4f&&t<48));
    fade=1-U(.7f,1.8f);
    if(t<6){
        var tape=P("Tape")+(rehearsal?Vector3.zero:new Vector3(-.036f,.05f,.01f));Shot(tape+new Vector3(-.036f+.055f*U(0,6),.155f,-.085f),tape,29,-5);
    }else if(t<15){
        Vector3 a=P("FlashbackWrist"),b=P("FlashbackTape");float e=U(6,14);
        Shot(a+new Vector3(-.082f+.21f*e,.34f+.245f*e,.173f+.145f*e),Vector3.Lerp(a,b,.08f+e*.52f),39,-6+e*5);
        fade=U(14.5f,15);
    }else if(t<16.91f){
        float u=U(15,16.91f);Local(car,new(-4.8f+u,1.16f,-3+u*4),new(0,.85f,0),47,-3);
    }else if(t<18.25f){
        // Seif raises his left wrist before the first line in the car.
        Local(car,new(.013f,1.172f,-.54f),new(-.39f,.945f,-.34f),38,-3);
    }else if(t<22){
        var face=P("SeifEyes");float lift=U(18.6f,20.3f);
        Shot(face+car.rotation*new Vector3(.26f,.062f,.407f),face-Vector3.up*Lerp(.112f,.037f,lift),Lerp(66,49,lift),2);
    }
    else if(t<23.9f)RearView(car);
    else if(t<26)Face("GomaaEyes",new(.369f,.081f,.349f),42,-3);
    else if(t<28.7f)RearView(car,true);
    else if(t<29.5f)Local(car,new(0,1.1f,.26f),new(0,1.35f,25),64+3*U(26,29));
    else if(t<31.4f)Local(car,new(-1.72f,.15f,.8f),new(-.86f,.38f,1.46f),49,5);
    // Hold behind the windshield until the barrier clears the van camera.
    else if(t<35.37f)Local(car,new(.24f,1.1f,.48f),new(0,1.5f,25),39-7*U(31,35));
    else if(t<36.36f)Local(van,new(-2.63f,1.08f,-7.02f+.32f*U(35.37f,36.36f)),new(0,1.29f,-1.78f),39,-4);
    else if(t<37)Face("ZiadEyes",new(-.15f,.042f,.415f),41,0);
    else if(t<43){
        var q=P("HeshamEyes");Shot(q+van.rotation*new Vector3(.084f-.135f*U(37,43),.022f,-1.18f+.54f*U(37,43)),q-Vector3.up*.052f,37,-1);
    }else if(t<47.4f)Face("ZiadEyes",new(-.202f+.14f*U(43,47),.052f,.51f),44,-2);
    else if(t<48)Local(van,new(-2.6f,1.33f,-6.5f),new(0,1.24f,-1.86f),39,2);
    else if(t<50.8f)Face("SeifEyes",new(.26f,.01f,.46f),44,2);
    else if(t<52.6f)Face("ZiadEyes",new(-.31f,.006f,.355f+.04f*U(50.8f,52.6f)),46,-1);
    else if(t<55)Face("GomaaEyes",new(.342f,.058f,.34f),44,-2);
    else{
        var u=U(55,58);
        var q=rehearsal?car.rotation*Quaternion.Euler(3,0,0):Quaternion.Euler(eyes.eulerAngles.x,eyes.eulerAngles.y,0);
        cam.transform.SetPositionAndRotation(eyes.position+car.right*(-.39f*(1-u)),Quaternion.Slerp(car.rotation*Quaternion.Euler(4,-55,1),q,u));
        cam.fieldOfView=Lerp(49,65,u);
    }
 }
}
}
