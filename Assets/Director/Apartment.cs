using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Harameya.FilmLink;
using static Harameya.Film.Backlot;
using Pad=UnityEngine.InputSystem.Gamepad;
namespace Harameya.Film {
public partial class Director {
 readonly Dictionary<string,Material> surfaces=new();
 Transform flat,phone,gripL,gripR,fan,reels,display,landingLight,tablePhone;
 AudioSource machine,street,fanNoise,deck,ring,roomFx;
 readonly List<AudioClip> localClips=new();
 Material Finish(string hex,int kind=0,string plate=null){
    string id=hex+"/"+kind+"/"+plate;
    if(surfaces.TryGetValue(id,out var m))return m;
    m=new Material(Resources.Load<Shader>("Ferry/Apartment"));
    ColorUtility.TryParseHtmlString("#"+hex,out var c);m.SetColor("_Tint",c);m.SetFloat("_Kind",kind);
    if(plate!=null)m.SetTexture("_Plate",Resources.Load<Texture2D>("Ferry/"+plate));
    return surfaces[id]=m;
 }
 Transform Part(Transform parent,string col,Vector3 at,Vector3 size,int kind=0,string shape="Cube",Vector3 rot=default,string plate=null){
    var t=Node(parent,plate??shape,at);
    var mesh=Resources.GetBuiltinResource<Mesh>(shape+".fbx");
    t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
    var s=mesh.bounds.size;
    t.localScale=new(size.x/s.x,size.y/s.y,s.z<.001f?1:size.z/s.z);t.localEulerAngles=rot;
    var r=t.gameObject.AddComponent<MeshRenderer>();r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
    r.sharedMaterial=Finish(col,kind,plate);return t;
 }
 Transform Print(Transform t,string name,Vector3 at,float w,float h,Vector3 rot=default,int k=0)
    =>Part(t,"FFFFFF",at,new(w,h,1),k,"Quad",rot,name);
 void ClearProps(){
    Stow(true);RestoreInput();
    flatArms=null;
    if(flat){flat.gameObject.SetActive(false);Destroy(flat.gameObject);}
    if(phone){phone.gameObject.SetActive(false);Destroy(phone.gameObject);}
    flat=phone=gripL=gripR=null;messageLeft=ringLeft=requestLeft=0;
    if(lcd)Destroy(lcd);lcd=null;
    foreach(var m in surfaces.Values)Destroy(m);surfaces.Clear();
    foreach(var clip in localClips)Destroy(clip);localClips.Clear();
    if(ring)Destroy(ring.gameObject);ring=null;
    if(beeper)Destroy(beeper.gameObject);beeper=null;
    keyCaps.Clear();points.Clear();
 }
 AudioSource Emitter(Transform t,Vector3 p,AudioClip c,bool loop=false,float min=.8f){
    var a=Node(t,"Emitter",p).gameObject.AddComponent<AudioSource>();
    a.playOnAwake=false;a.loop=loop;a.spatialBlend=.96f;a.dopplerLevel=0;a.minDistance=min;
    a.maxDistance=15;a.clip=c;a.volume=0;if(loop)a.Play();return a;
 }
 AudioClip Local(string id,float len,float hz,float decay,float grit){
    var c=Sound(id,len,hz,decay,grit);localClips.Add(c);return c;
 }
 void Ring(){
    if(!ring)ring=Emitter(cam.transform,new(.25f,-.3f,.25f),Local("Pager",.68f,627,2.9f,.04f));
    ring.volume=weatherGain*.33f;ring.Play();
 }
 void BuildRoom(){
    const string timber="78422A",iron="292C28",wall="BBB08F",lower="55736A",brass="BB9654";
    void B(string c,float x,float y,float z,float w,float h,float d,int k=0)=>Part(flat,c,new(x,y,z),new(w,h,d),k);
    void Bar(float x,float z,float w,float d){
        B(wall,x,1.74f,z,w,2.8f,d,5);B(lower,x,.53f,z,w+.015f,1.07f,d+.015f,5);
        B("423931",x,1.067f,z,w+.03f,.038f,d+.03f);B(iron,x,.065f,z,w+.04f,.13f,d+.04f);
    }
    Part(flat,"CEBFA6",new(0,-.08f,0),new(7.4f,.16f,6),3,plate:"Tiles");B("CEC2A1",0,3.17f,0,7.4f,.14f,6.4f);
    Bar(-3.65f,0,.16f,6.1f);Bar(3.65f,0,.16f,6.1f);
    Bar(-1.68f,3.05f,3.98f,.16f);Bar(2.97f,3.05f,1.42f,.16f);
    Bar(-3.04f,-3.05f,1.26f,.16f);Bar(1.2f,-3.05f,4.86f,.16f);
    B(iron,-1.82f,2.79f,-3.05f,1.25f,.62f,.2f);
    B("85644B",1.28f,2.8f,3.05f,2,.59f,.18f);
    for(int i=0;i<2;i++){
        float x=i==0?.31f:2.25f;
        B(timber,x,1.26f,3,.12f,2.52f,.19f);
        B(timber,i==0?-2.4f:-1.24f,1.25f,-3,.105f,2.52f,.19f);
        for(int j=0;j<5;j++)B(j%2==0?"925237":"B3774A",x+(i==0?-1:1)*j*.038f,1.55f,2.76f+j%2*.05f,.052f,2.22f,.06f,5);
    }
    Print(flat,"Kilim",new(0,.007f,-.33f),3.91f,2.6f,new(90,0,0));
    B("3B372B",1.29f,-.085f,3.85f,3.13f,.17f,1.78f);
    for(int i=0;i<=18;i++)B(iron,-.2f+.166f*i,.47f,4.69f,.029f,.94f,.029f);
    for(float x=-.2f;x<3;x+=3){
        B(iron,x,.94f,3.86f,.055f,.056f,1.75f);
        for(int i=0;i<11;i++)B(iron,x,.48f,3+.164f*i,.026f,.96f,.026f);
    }
    B(iron,1.3f,.94f,4.69f,3.1f,.062f,.05f);
    B("86684D",1.3f,.12f,4.69f,3.1f,.25f,.1f);
    for(int i=-2;i<3;i++){
        float x=i*7.3f,z=16+3*Abs(i%2),h=4+i%3*1.5f;

        B("904D34",x,h-5,z-1,6.7f,13,5,5);
        for(int k=0;k<3;k++){
            B("BD9771",x,h-1.7f-k*2.3f,z-4,7,.15f,.92f);
            for(int j=-1;j<=1;j++){
                B("232A30",x+j*2,h-.9f-k*2.3f,z-3.58f,1.18f,1.61f,.17f);
                B((j+i+k)%3==0?"E9B664":"364753",x+j*2,h-.85f-k*2.3f,z-3.69f,.81f,1.28f,.03f,1);
                B("282622",x+j*2,h-.85f-k*2.3f,z-3.72f,.056f,1.29f,.04f);
            }
            B(iron,x,h-1-k*2.3f,z-4.38f,7,.054f,.042f);
            for(int j=-9;j<=9;j++)B(iron,x+j*.365f,h-1.36f-k*2.3f,z-4.38f,.025f,.72f,.025f);
        }
        Part(flat,"7A8886",new(x+1,h+2.13f,z-2),new(1.15f,.94f,.18f),0,"Sphere",new(28,21,0));
        B(iron,x+1,h+1.5f,z-2,.09f,1.2f,.09f);
        Part(flat,"4D5757",new(x-1,h+2,z-2),new(1.3f,1.9f,1.3f),0,"Cylinder");
    }
    for(int i=0;i<4;i++)Part(flat,iron,new(0,3+i*.23f,8),new(33,.021f,.019f),0,"Cube",new(0,7,3));
    for(int i=0;i<7;i++)B("8D795E",-1.82f,-.09f-i*.165f,-3.15f-i*.31f,1.31f,.18f,.32f);
    B("75614D",-1.82f,-1.08f,-5.82f,1.31f,.18f,1.44f);
    B("726756",-1.82f,2.04f,-6.51f,1.49f,1.69f,.15f);
    B("807461",-1.82f,.57f,-6.51f,1.49f,3.2f,.15f);
    B("3B443A",-1.82f,.08f,-6.39f,1.13f,2.15f,.09f);
    for(int i=0;i<16;i++)B("647065",-1.82f,-.82f+.12f*i,-6.32f,1.04f,.065f,.04f);
    for(int i=0;i<2;i++){
        B("8B7859",-2.54f+i*1.44f,.99f,-4.75f,.15f,4.4f,3.61f,5);
        Part(flat,iron,new(-2.38f+i*1.12f,.52f,-4.02f),new(.056f,.06f,2.52f),0,"Cube",new(-28,0,0));
    }
    B("A99378",-1.82f,2.65f,-4.8f,1.4f,.2f,3.42f);
    landingLight=Part(flat,"FFCF6B",new(-1.8f,2.43f,-3.6f),new(.21f,.18f,.2f),1,"Sphere");
    B("CCB683",-1.03f,1.28f,-2.94f,.14f,.19f,.054f);B(iron,-1.03f,1.28f,-2.89f,.071f,.098f,.052f);
    B(timber,-1.57f,.786f,2.34f,2.84f,.098f,1.06f,4);
    for(int i=0;i<4;i++)B("482A21",-2.85f+2.56f*(i%2),.37f,1.94f+.76f*(i/2),.103f,.74f,.105f);
    for(int i=0;i<3;i++){
        B("502E22",-2.53f,.24f+i*.19f,2.28f,.65f,.18f,.81f,4);
        B(brass,-2.53f,.24f+i*.19f,1.84f,.18f,.026f,.062f);
    }
    // Pin board and two incompatible copies of last night's manifest.
    B("42362B",-1.16f,1.82f,2.898f,1.75f,1.27f,.066f);
    B("93704C",-1.16f,1.82f,2.85f,1.65f,1.17f,.042f,5);
    Print(flat,"LoadNote",new(-1.61f,1.82f,2.81f),.48f,.77f,new(0,0,7));
    Print(flat,"Contact36",new(-.85f,2.07f,2.81f),.73f,.37f,new(0,0,-4));
    Print(flat,"GateNote",new(-.88f,1.59f,2.79f),.8f,.38f,new(0,0,3));
    for(int i=0;i<3;i++)Part(flat,"9D301B",new(i==0?-1.59f:-.83f,i==2?1.76f:2.2f,2.78f),new(.036f,.036f,.038f),0,"Sphere");
    Print(flat,"December",new(-2.67f,1.94f,2.94f),.724f,.91f);
    Print(flat,"Contact33",new(-1.92f,.838f,2.24f),.485f,.272f,new(90,17,0));
    Print(flat,"Docket",new(-1.33f,.843f,2.195f),.621f,.368f,new(90,-6,0));
    Part(flat,"213D81",new(-1.61f,.857f,1.955f),new(.017f,.19f,.017f),0,"Cylinder",new(0,15,90));
    Part(flat,iron,new(-2.31f,.865f,2.54f),new(.32f,.066f,.32f),0,"Cylinder");
    B(brass,-2.31f,1.18f,2.54f,.038f,.61f,.035f);
    Part(flat,"205144",new(-2.25f,1.54f,2.4f),new(.46f,.23f,.33f),0,"Sphere");
    Part(flat,"FFE999",new(-2.25f,1.48f,2.4f),new(.405f,.165f,.302f),1,"Sphere");
    art.Glow(flat,new(-2.23f,1.414f,2.205f),"FFAE4C",1.24f);
    // Cassette deck with separate rotating spools and six piano switches.
    var stereo=Node(flat,"Two track",new(-2.61f,.84f,2.08f),13);
    Part(stereo,iron,new(0,.17f,0),new(.63f,.34f,.24f));
    for(int i=0;i<11;i++)Part(stereo,"706B5B",new(-.289f+i*.021f,.17f,-.123f),new(.009f,.26f,.01f));
    Part(stereo,"918676",new(.11f,.18f,-.126f),new(.34f,.19f,.018f));
    Part(stereo,"302B25",new(.11f,.18f,-.14f),new(.32f,.16f,.014f));
    for(int i=0;i<2;i++){
        Part(stereo,"E9D59B",new(.035f+i*.15f,.18f,-.152f),new(.068f,.068f,.014f),0,"Sphere");
    }
    reels=Part(stereo,iron,new(.185f,.18f,-.163f),new(.015f,.058f,.01f));
    for(int i=0;i<6;i++)Part(stereo,i==5?"B13221":"D4CBB3",new(-.01f+i*.05f,.353f,-.068f),new(.044f,.052f,.074f));
    // Shadows from the lamp, schoolbooks and the coffee stain define the work surface.
    for(int i=0;i<4;i++){
        var file=Node(flat,"Ledger",new(-.56f,.861f+.046f*i,2.58f),i*5-6);
        Part(file,i%2==0?"50412E":"354B43",default,new(.42f,.043f,.24f));
        Part(file,"CBBC96",new(.01f,0,-.01f),new(.395f,.029f,.232f));
    }
    for(int i=0;i<23;i++){
        float a=i*.259f;
        Part(flat,"52301E",new(-.946f+Cos(a)*.066f,.837f,2.44f+Sin(a)*.067f),new(.017f,.002f,.005f),0,"Cube",new(0,90-a*Rad2Deg,0));
    }
    {
        var leg=Node(flat,"Chair",new(-2.68f,0,.72f),-38);
        Part(leg,"58412C",new(0,.5f,0),new(.5f,.067f,.48f),4);
        for(int j=0;j<4;j++)Part(leg,"503828",new(j%2*.42f-.21f,j<2?.52f:.25f,j<2?-.21f:.195f),new(.045f,j<2?1.04f:.5f,.045f));
        for(int j=0;j<3;j++)Part(leg,"735139",new(0,.76f+.097f*j,-.21f),new(.42f,.068f,.047f));

    }
    tablePhone=Node(flat,"Nile 4",new(-.63f,.846f,2.04f),-17);
    Part(tablePhone,iron,new(0,.015f,0),new(.096f,.03f,.21f));
    Part(tablePhone,"ABCB8F",new(0,.033f,.04f),new(.074f,.009f,.062f),1);
    for(int i=0;i<12;i++)Part(tablePhone,"D0C9AF",new(.025f*(i%3-1),.033f,-.012f-.023f*(i/3)),new(.02f,.008f,.012f));
    B(timber,2.87f,.36f,2.17f,1.19f,.72f,.71f,4);
    var tv=Node(flat,"Nile CRT",new(2.78f,1.17f,2.09f),28);
    Part(tv,iron,default,new(1.07f,.84f,.72f));
    Part(tv,"141918",new(-.065f,0,-.354f),new(.856f,.69f,.08f));
    display=Print(tv,"LocalTV0",new(-.064f,0,-.401f),.801f,.614f,default,7);
    for(int i=0;i<11;i++)Part(tv,"767566",new(.45f,.24f-.029f*i,-.363f),new(.09f,.009f,.02f));
    for(int i=0;i<2;i++){
        Part(tv,"B0A389",new(.45f,-.13f-.125f*i,-.376f),new(.085f,.085f,.04f),0,"Sphere");
        Part(tv,iron,new(i==0?-.17f:.17f,.72f,.02f),new(.011f,.69f,.014f),0,"Cube",new(0,0,i==0?29:-29));
    }
    B("4B332C",2.94f,.21f,-.56f,1.21f,.38f,2.95f);
    for(int i=-1;i<=1;i++){
        B("834D36",2.84f,.477f,-.56f+i*.91f,.97f,.213f,.892f,5);
        Part(flat,"7E4939",new(3.27f,.88f,-.56f+i*.91f),new(.324f,.814f,.883f),5,"Cube",new(0,0,-9));
        B("C09362",2.346f,.49f,-.56f+i*.91f,.008f,.017f,.879f);
    }
    foreach(int s in new[]{-1,1})B("633C31",2.88f,.53f,-.56f+s*1.41f,1.19f,.64f,.22f,5);
    Print(flat,"Scarf",new(3.52f,1.99f,-.42f),1.77f,.42f,new(0,90,4));
    B(timber,1.19f,.46f,-.64f,.91f,.087f,1.45f,4);
    for(int i=0;i<4;i++)B(iron,.82f+i%2*.73f,.21f,-1.21f+i/2*1.1f,.066f,.42f,.056f);
    Part(flat,"D1C5A7",new(1.1f,.522f,-.59f),new(.66f,.03f,.66f),0,"Cylinder");
    for(int i=0;i<3;i++){
        var tea=new Vector3(1.02f+.157f*(i%2),.54f,-.7f+.165f*(i/2));
        Part(flat,"815236",tea,new(.113f,.006f,.113f),0,"Cylinder");
        Part(flat,"D3C8A5",tea+Vector3.up*.004f,new(.105f,.006f,.105f),0,"Cylinder");
        if(i<2){
            Part(flat,"B7905C",tea+Vector3.up*.071f,new(.092f,.132f,.092f),0,"Cylinder");
            Part(flat,"5E290D",tea+Vector3.up*.14f,new(.083f,.009f,.083f),0,"Cylinder");
        }
    }
    B("634331",-3.18f,.39f,-.69f,.7f,.78f,2.06f,4);
    B("C4A474",-3.07f,1,-.72f,.26f,.42f,.62f);B(iron,-2.92f,1,-.72f,.058f,.34f,.55f);
    for(int i=0;i<8;i++)B(i%2==0?"A4502C":"657465",-2.881f,.97f,-.95f+i*.063f,.044f,.075f+i%3*.06f,.033f);
    for(int i=0;i<4;i++)B(timber,-3.41f,1.89f+i*.29f,-.55f,.31f,.043f,2.35f);
    for(int i=0;i<35;i++)B(i%3==0?"884423":i%4==0?"B69362":"31454B",-3.37f,2.02f+(i%3)*.29f,-1.6f+.074f*(i*5%27),.186f,.2f,.06f);
    B(timber,-.46f,.85f,-2.73f,1.23f,.052f,.44f,4);
    Part(flat,"717870",new(-.6f,.93f,-2.64f),new(.25f,.11f,.25f),0,"Cylinder");
    for(int i=0;i<4;i++)Part(flat,brass,new(-.63f+i*.028f,1,-2.65f),new(.02f,.11f,.026f),0,"Cube",new(31,0,15-i*6));
    B(iron,0,2.91f,0,.052f,.44f,.06f);
    fan=Node(flat,"Fan",new(0,2.67f,0));
    for(int i=0;i<3;i++){
        var blade=Node(fan,"Blade",default,120*i);
        Part(blade,"65533D",new(.48f,0,0),new(.89f,.032f,.204f),4,"Cube",new(8,0,0));
    }
    Part(fan,"FED795",new(0,-.112f,0),new(.32f,.19f,.32f),1,"Sphere");
    foreach(var id in new[]{"Gomaa","Seif"}){
        var a=Resources.Load<GameObject>("Film/Peers/"+id);if(!a)continue;
        var peer=Instantiate(a,flat);peer.transform.localPosition=id=="Gomaa"?new(2.87f,.04f,-.55f):new(-2.83f,0,-1.93f);
        peer.transform.localEulerAngles=new(0,id=="Gomaa"?-90:38,0);peer.SetActive(true);
        peer.SendMessage("SetPeerPose",id=="Gomaa"?"Seated":"Idle",SendMessageOptions.DontRequireReceiver);
    }
    hinge=Local("Motor",.63f,103,1.86f,.82f);
    machine=Emitter(flat,new(-1.8f,-.45f,-6.1f),Workshop("Belt",0,8),true,1.65f);
    street=Emitter(flat,new(1.2f,.16f,4.64f),Workshop("Axle",1,11),true,1.24f);
    fanNoise=Emitter(flat,fan.position,Workshop("Fan",2,4),true);
    roomFx=Emitter(flat,new(0,2.5f,0),latch);
    deck=Emitter(stereo,default,Workshop("Tape hiss",3,7));
    needle=Part(flat,"E33910",new(-2.838f,1.157f,-.93f),new(.02f,.069f,.019f),1);
    B("E3BF6D",-2.865f,1.155f,-.72f,.014f,.081f,.51f);
    for(int i=0;i<11;i++)B("251B19",-2.851f,1.173f,-.93f+i*.042f,.012f,.028f,.007f);
    dial=0;walked=0;
    receiver=Emitter(flat,new(-2.87f,1.2f,-.74f),deck.clip,true);
    sole=Local("Shoe",.168f,93,38,2.4f);steps=Emitter(flat,default,sole,false,1.34f);
    // Brass service bell, marked fuse carrier and enameled landing sign.
    B(iron,-1.82f,.55f,-6.256f,.89f,.41f,.06f);
    Print(flat,"GateNote",new(-1.82f,.55f,-6.216f),.77f,.345f,new(0,180,0));
    B(iron,-1.42f,.054f,-6.216f,.14f,.17f,.04f);
    Part(flat,brass,new(-1.42f,.054f,-6.183f),new(.081f,.077f,.039f),1,"Sphere");
    B("53504B",-.68f,1.89f,-2.86f,.53f,.62f,.21f);
    B(iron,-.68f,1.89f,-2.74f,.48f,.55f,.06f);
    for(int i=0;i<3;i++){
        B("D5BA89",-.83f+i*.147f,1.87f,-2.696f,.111f,.27f,.09f);
        B(i==1?"A53817":"2F322D",-.83f+i*.147f,1.86f,-2.643f,.078f,.092f,.064f);
    }
    for(int i=0;i<3;i++){
        B("2C3024",-.78f+i*.098f,2.66f,-2.897f,.018f,.99f,.02f);
        B("2C3024",-1.25f,2.5f+i*.062f,-2.901f,1.29f,.017f,.017f);
    }
    // The opposite rooftops are silhouettes, with laundry pinned above the lane.
    for(int j=-5;j<6;j++){
        float h=2.7f+(j*7+44)%5;
        B("53453A",j*5.24f,h-6,25,5.1f,15,4,5);
        B("604D3D",j*5.24f,h+1.7f,25,5.24f,.17f,4.18f);
        for(int n=0;n<3;n++)B("383934",j*5.24f-1.55f+1.47f*n,h+.75f,22.94f,.85f,1.17f,.13f);
        Part(flat,"595546",new(j*5.24f+1,h+2.4f,24),new(1.4f,.86f,.11f),0,"Sphere",new(-18,35,12));
    }
    for(int j=0;j<7;j++){
        float x=-4.7f+j*.99f;
        Part(flat,j%3==0?"D7CAAE":j%3==1?"465459":"8E5646",new(x,2.99f+j*.068f,8.09f-x*.12f),new(.83f,.79f+(j%3)*.14f,.039f),5,"Cube",new(4,7,3));
    }
    AddPoint("Weigh slip",new(-1.49f,.87f,2.18f),new(-1.52f,1.54f,1.84f));
    AddPoint("Freight board",new(-1.16f,1.83f,2.8f),new(-1.16f,1.77f,1.17f));
    AddPoint("Play cassette",new(-2.61f,1.01f,1.94f),new(-2.33f,1.22f,1.23f));
    AddPoint("Pick up mobile",new(-.63f,.87f,2.04f),new(-.64f,1.33f,1.53f));
    AddPoint("Local news",display.position,new(1.96f,1.18f,.48f));
    AddPoint("Stair light",new(-1.03f,1.28f,-2.89f),new(-.87f,1.37f,-2));
    AddPoint("Leave for the crossing",new(-1.82f,.53f,-6.27f),new(-1.82f,.66f,-5.2f));
    AddPoint("Open radio",new(-2.88f,1,-.73f),new(-2.21f,1.15f,-.74f));
    AddPoint("Key tin",new(-.6f,1,-2.64f),new(-.58f,1.29f,-2));
 }
 readonly List<(string label,Vector3 target,Vector3 view)> points=new();
 void AddPoint(string label,Vector3 pos,Vector3 view)=>points.Add((label,pos,view));
 Vector3 foot;float flatYaw,flatPitch,houseTime,inspectAge,stairTime,balconyAt,drama;
 int focus=-1,inspect=-1,news;
 bool prepared,calledUp;
 Harameya.Cast.FirstPersonArmsController flatArms;
 void FlatHands(){
    if(!phone||!phone.gameObject.activeSelf){if(flatArms)flatArms.SetVisible(false);return;}
    if(!flatArms){
        var template=Resources.Load<GameObject>("Film/Cast");
        var arms=template?template.GetComponentInChildren<Harameya.Cast.FirstPersonArmsController>(true):null;
        if(!arms)return;
        var grip=Node(flat,"Flat wrist anchors");Register("HandsRoot",grip);
        Node(grip,"TargetL");Node(grip,"TargetR");
        flatArms=Instantiate(arms,flat);flatArms.ResolveActionTargets();
    }
    var h=Find("HandsRoot");
    h.SetPositionAndRotation(cam.transform.position,cam.transform.rotation);
    h.GetChild(0).SetPositionAndRotation(gripL.position,gripL.rotation);
    h.GetChild(1).SetPositionAndRotation(gripR.position,gripR.rotation);
    if(phoning&&!flatArms.HandsetHeld)flatArms.OpenHandset();
    flatArms.SetVisible(true);flatArms.UpdatePlayHands(Time.deltaTime,Time.time);
 }
 void EnterFlat(){
    menu.gameObject.SetActive(false);rainGlass.SetActive(false);CursorMode(true);
    lead=0;foot=new(-1.72f,0,-2.63f);flatYaw=12;flatPitch=6;
    inspect=focus=-1;houseTime=balconyAt=0;calledUp=false;drama=6;stairTime=23;
    flat=Node(null,"Above the garage");BuildRoom();cam.fieldOfView=64;
    cam.backgroundColor=new(.24f,.35f,.45f);cam.transform.SetPositionAndRotation(foot+Vector3.up*1.6f,Quaternion.Euler(flatPitch,flatYaw,0));
    news=PlayerPrefs.GetInt(saveKey+".last",0);news=news==0?0:(news&2)==0?1:2;
    ShowNews();Shader.SetGlobalFloat("_Landing",1);row=panel=0;
 }
 void ShowNews()=>display.GetComponent<MeshRenderer>().sharedMaterial=Finish("FFFFFF",7,"LocalTV"+news);
 void LeaveFlat(bool launch){
    prepared=launch;
    if(launch)Load();else{
        ClearProps();CursorMode(false);menu.gameObject.SetActive(true);rainGlass.SetActive(true);
        TitleCamera();lead=0;row=0;
    }
 }
 void Observe(int i){
    if(i<0||i>=points.Count)return;
    Click();inspectAge=0;messageLeft=0;
    switch(i){
      case 0:Mark(Lead.Slip);Say(14);break;
      case 1:Mark(Lead.Board);Say(1);break;
      case 2:Mark(Lead.Tape);deck.volume=.35f*weatherGain;deck.Play();Say(2,3);break;
      case 3:Raise();return;
      case 4:ShowNews();break;
      case 5:stairTime=29;return;
      case 7:Tune(0);roomFx.transform.position=points[i].target;roomFx.PlayOneShot(hinge,.47f);break;
      case 8:roomFx.transform.position=points[i].target;roomFx.PlayOneShot(bell,.25f);break;
    }
    inspect=i;
 }
 void Dismiss(){receiver.volume=0;deck.Stop();inspect=-1;messageLeft=0;Click();}
 AudioClip hinge;
 void FlatUpdate(bool cancel){
    float dt=Time.deltaTime;float age=houseTime;houseTime+=dt;
    fan.Rotate(0,dt*76,0);
    stairTime-=dt;Shader.SetGlobalFloat("_Landing",stairTime>0?1:.04f);
    landingLight.gameObject.SetActive(stairTime>0);
    if(messageLeft>0)messageLeft-=dt;
    machine.volume=weatherGain*Lerp(.23f,.79f,InverseLerp(0,-4,foot.z))*(.88f+.09f*Sin(houseTime*2));
    fanNoise.volume=weatherGain*.23f;
    street.volume=weatherGain*Lerp(.061f,.43f,InverseLerp(.6f,3.85f,foot.z));
    roomFx.volume=weatherGain;
    if(houseTime>drama){
        drama+=17.1f+6*Sin(houseTime);
        roomFx.transform.position=fan.position;roomFx.PlayOneShot(latch,.35f);
    }
    if(!phoning&&houseTime>5&&houseTime<5.8f){
        tablePhone.localPosition=new(-.63f+.004f*Sin(houseTime*100),.846f,2.04f);
        if(age<=5){roomFx.transform.position=tablePhone.position;roomFx.PlayOneShot(hinge,.7f);}
    }
    if(foot.z>2.97f&&!calledUp&&(balconyAt+=dt)>1.1f){
        calledUp=true;roomFx.transform.position=street.transform.position;roomFx.PlayOneShot(horn,.21f);Say(7,3);
    }
    if(inspect==2){
        if(inspectAge<3&&inspectAge+dt>=3)Say(3);
        for(int n=0;n<3;n++){float hit=4.3f+n*.8f;if(inspectAge<hit&&inspectAge+dt>=hit)deck.PlayOneShot(knock,2);}
        if(inspectAge<7)reels.Rotate(0,0,dt*132);
        else if(inspectAge-dt<7)Click();
    }
    inspectAge+=dt;
    if(review){if(phoning)PhoneInput(false);return;}
    var pad=Pad.current;
    bool accept=Input.GetKeyDown(KeyCode.E)||pad?.buttonSouth.wasPressedThisFrame==true;
    cancel|=pad?.buttonEast.wasPressedThisFrame==true;
    if(phoning){PhoneInput(cancel);return;}
    if(inspect>=0){
        if(cancel){Dismiss();return;}
        if(inspect==7){
            if(Input.GetKeyDown(KeyCode.RightArrow)||pad?.dpad.right.wasPressedThisFrame==true)Tune(1);
            if(Input.GetKeyDown(KeyCode.LeftArrow)||pad?.dpad.left.wasPressedThisFrame==true)Tune(-1);
        }
        if(accept&&inspectAge>.32f){
            if(inspect==6){LeaveFlat(true);return;}
            if(inspect==4){news=(news+1)%3;ShowNews();Click();}
            else Dismiss();
        }
        return;
    }
    if(cancel){LeaveFlat(false);return;}
    if(Input.GetKeyDown(KeyCode.P)||pad?.rightStickButton.wasPressedThisFrame==true){Raise();return;}
    if(accept&&focus>=0){Observe(focus);return;}
    Vector2 aim=pad?.rightStick.ReadValue()??Vector2.zero;
    flatYaw+=Input.GetAxisRaw("Mouse X")*1.75f+aim.x*130*dt;
    flatPitch=Clamp(flatPitch-Input.GetAxisRaw("Mouse Y")*1.75f-aim.y*110*dt,-76,79);
    var walk=pad?.leftStick.ReadValue()??Vector2.zero;
    Vector3 step=Quaternion.Euler(0,flatYaw,0)*Vector3.ClampMagnitude(new(Input.GetAxisRaw("Horizontal")+walk.x,0,Input.GetAxisRaw("Vertical")+walk.y),1);
    MoveInFlat(step*Min(.06f,dt)*2.36f);
 }
 void MoveInFlat(Vector3 v){
    bool Can(float x,float z){
        if(z< -2.69f)return x> -2.14f&&x< -1.49f&&z> -5.88f;
        if(z>2.7f)return x>.59f&&x<1.98f&&z<4.4f;
        if(x< -2.03f&&z>.21f&&z<1.29f)return false;
        if(Abs(x)>3.24f||x<.11f&&z>1.56f||x>2.04f&&z>1.21f)return false;
        if(x>2.04f&&z> -2.37f||x>.51f&&x<1.87f&&z> -1.61f&&z<.34f)return false;
        if(x< -2.58f&&z> -1.92f&&z<.59f||x> -1.27f&&x<.37f&&z< -2.19f)return false;
        return true;
    }
    Vector3 before=foot;
    if(Can(foot.x+v.x,foot.z))foot.x+=v.x;
    if(Can(foot.x,foot.z+v.z))foot.z+=v.z;
    foot.y=-.99f*InverseLerp(-3.14f,-5.03f,foot.z);FootSound(Vector3.Distance(foot,before));
 }
 void FlatView(){
    var c=cam.transform;
    var g=Quaternion.Euler(flatPitch,flatYaw,0);Vector3 eye=foot+Vector3.up*1.6f;
    if(inspect>=0){var p=points[inspect];eye=p.view;g=Quaternion.LookRotation(p.target-eye);}
    float u=1-Exp(-Time.deltaTime*(motion==0?36:11));
    c.SetPositionAndRotation(Vector3.Lerp(c.position,eye,u),Quaternion.Slerp(c.rotation,g,u));
    cam.fieldOfView=Lerp(cam.fieldOfView,inspect>=0?45:64,u);
    focus=-1;float best=.946f;
    for(int i=0;i<points.Count;i++){
        var delta=points[i].target-c.position;
        var dot=Vector3.Dot(delta.normalized,c.forward);
        if(delta.magnitude<(i==6?3.1f:2.48f)&&dot>best){focus=i;best=dot;}
    }
    PhonePose();FlatHands();
 }
 void FlatHud(){
    if(houseTime<6&&!phoning&&inspect<0){
        Box(44,49,338,68,ink);Box(44,49,3,68,gold);
        Text(63,55,313,26,"THE LAST DELIVERY     /     05 : 09",15,gold);
        Text(63,80,311,30,"Above the garage     •     El Marsa",17,paper);
    }
    if(inspect<0&&!phoning){
        Box(638,358,4,4,paper);
        if(focus>=0){
            Box(478,404,324,39,ink);Text(478,404,324,39,"E     "+points[focus].label,17,gold,true);
        }
    }
    if(messageLeft>0)MessageBox(message,phoning?79:554);
    string h=phoning?"↑ ↓   Browse      ENTER   OK      BACKSPACE   Back      L   Size      P   Stow":
        inspect==7?"LEFT / RIGHT    Tune    "+(91+1.3f*dial).ToString("F1")+" MHz       /       ESC    Back":
        inspect==8?"Workshop keys     /     A freight tag is missing.        E    Put down":
        inspect==6?"E    Start a new mission     /     ESC    Stay upstairs":
        inspect==4?"E    Change channel     /     ESC    Back":
        inspect>=0?"E    Put down     /     ESC    Back":
        foot.z< -3?"Workshop door     /     E    Leave":"WASD    Walk     E    Inspect     P    Phone     ESC    Menu         /         Leave via the stairs";
    Box(267,650,746,37,ink);Text(267,650,746,37,h,15,paper,true);
 }
}
}
