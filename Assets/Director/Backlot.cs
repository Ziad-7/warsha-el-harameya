using UnityEngine;
using System.Collections.Generic;
namespace Harameya.Film {
 public class Backlot {
    readonly Dictionary<string,Material> paints=new();
    readonly Shader solid=Resources.Load<Shader>("Ferry/Print"),glass=Resources.Load<Shader>("Ferry/Glass");
    public void Dispose(){foreach(var m in paints.Values)Object.Destroy(m);paints.Clear();}
    public static Transform Node(Transform parent,string name,Vector3 p=default,float yaw=0){
        var t=new GameObject(name).transform;t.SetParent(parent,false);t.localPosition=p;t.localEulerAngles=new(0,yaw,0);return t;
    }
    public Transform Part(Transform parent,string color,Vector3 at,Vector3 size,string form="Cube",int mode=0,Vector3 angle=default){
        var t=Node(parent,form,at);
        var mesh=Resources.GetBuiltinResource<Mesh>(form+".fbx");
        t.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
        var b=mesh.bounds.size;
        t.localScale=new(size.x/b.x,size.y/b.y,b.z<.001f?1:size.z/b.z);
        t.localEulerAngles=angle;
        var key=color+"."+mode;
        if(!paints.TryGetValue(key,out var m)){
            m=new Material(mode>3?glass:solid);
            ColorUtility.TryParseHtmlString("#"+color,out var tint);
            m.SetColor("_Tint",tint);m.SetFloat("_Mode",mode>3?mode-4:mode);
            paints.Add(key,m);
        }
        var r=t.gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=m;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        return t;
    }
    public Transform Glow(Transform t,Vector3 p,string c,float w)=>Part(t,c,p,new(w,w,1),"Quad",4);
    // Finished pieces from the district stand in the painted street. Without them the painted version below still works.
    public static GameObject Piece(Transform parent,string name,Vector3 p,float yaw){
        var source=Resources.Load<GameObject>("Film/Set/"+name);if(!source)return null;
        var g=Object.Instantiate(source,parent);g.name=name;g.transform.localPosition=p;g.transform.localEulerAngles=new(0,yaw,0);return g;
    }
    public static Light Bulb(Transform parent,Vector3 p,string c,float power,float range,float cone=0){
        var l=Node(parent,"Bulb",p).gameObject.AddComponent<Light>();ColorUtility.TryParseHtmlString("#"+c,out var tint);l.color=tint;l.intensity=power;l.range=range;l.shadows=LightShadows.None;
        if(cone>0){l.type=LightType.Spot;l.spotAngle=cone;l.innerSpotAngle=cone*.5f;l.transform.localEulerAngles=new(90,0,0);}
        return l;
    }
    public void Lamp(Transform parent,float x,float z,float h=6){
        var real=Piece(parent,"Lamp",new(x,0,z),-90);
        if(real){real.transform.localScale=Vector3.one*.86f;Glow(parent,new(x-1.8f,5.85f,z-.2f),"FFAE4C",2.6f);Bulb(parent,new(x-1.8f,5.7f,z),"FFB060",70,17,125);return;}
        var t=Node(parent,"Lantern",new(x,0,z));
        Part(t,"263037",new(0,h/2,0),new(.14f,h,.14f),"Cylinder");
        Part(t,"53605C",new(-.78f,h,0),new(1.72f,.1f,.12f));
        Part(t,"121D25",new(-1.5f,h,0),new(.84f,.23f,.48f));
        Part(t,"FFD080",new(-1.5f,h-.14f,0),new(.7f,.12f,.46f),"Cube",1);
        Glow(t,new(-1.5f,h-.16f,-.28f),"FFAE4C",4);
    }
    public void Block(Transform parent,float x,float z,int floors,float yaw=0){
        var t=Node(parent,"Customs",new(x,0,z),yaw);
        float h=floors*3;
        Part(t,"5B5147",new(0,h/2,0),new(10,h,8));
        for(int i=0;i<floors;i++){
            Part(t,"2D3334",new(0,3*i+2.93f,0),new(10.3f,.19f,8.36f));
            for(int j=-2;j<=2;j++){
                var p=new Vector3(j*1.87f,3*i+1.55f,-4.04f);
                bool lit=(i*6+j+20)%5==0;
                Part(t,lit?"E8A657":"14242B",p,new(1.17f,1.55f,.095f),"Cube",lit?1:0);
                Part(t,"252725",p+new Vector3(0,0,-.062f),new(.09f,1.62f,.05f));
            }
        }
        for(int j=-1;j<=1;j++){
            Part(t,"27272B",new(j*3,1.24f,-4.22f),new(2.77f,2.47f,.15f));
            for(int k=0;k<4;k++)Part(t,"534B44",new(j*3,.4f+k*.52f,-4.33f),new(2.77f,.045f,.1f));
            Part(t,"53352C",new(j*3,2.65f,-4.5f),new(2.92f,.18f,.94f),"Cube",0,new(-12,0,0));
        }
        Part(t,"26302F",new(2,h+1,1),new(2.2f,2,2.2f),"Cylinder");
        Part(t,"212A2D",new(-2,h+2,0),new(.08f,4,.08f));
        Part(t,"252D2B",new(-2,h+3,0),new(2,.07f,.07f));
    }
    public Transform Sedan(Transform root,bool taxi){
        var t=Node(root,"136 Cairo");
        if(Piece(t,taxi?"Taxi":"Sedan",default,0)){
            for(int a=-1;a<=1;a+=2){Glow(t,new(a*.645f,.64f,-2.30f),"FF3910",1.1f);Bulb(t,new(a*.55f,.62f,-2.75f),"FF3A18",3.2f,4.5f);}
            Bulb(t,new(0,2.6f,-3.4f),"FFC890",5,7);Bulb(t,new(-2.6f,1.7f,.4f),"8FB4D8",4,7);
            return t;
        }
        string c=taxi?"D79329":"32635F";
        void B(string col,float x,float y,float z,float w,float h,float l,int mode=0,float pitch=0){
            Part(t,col,new(x,y,z),new(w,h,l),"Cube",mode,new(pitch,0,0));
        }
        B("080D12",0,.026f,0,1.89f,.037f,4.25f);
        B("141A20",0,.26f,0,1.71f,.21f,4.04f);
        B(c,0,.614f,0,1.78f,.52f,4.35f);
        B(c,0,.91f,-1.57f,1.75f,.12f,1.17f,0,-4);
        B(c,0,.866f,1.58f,1.75f,.126f,1.19f,0,4);
        B("10161B",0,.878f,-.1f,1.65f,.07f,2.24f);
        B("222628",0,1.45f,-.14f,1.54f,.084f,1.94f);
        B(c,0,1.49f,-.14f,1.51f,.04f,1.89f);
        if(taxi){
            B("F7B342",0,1.62f,-.1f,.6f,.2f,.23f,1);
            for(int i=0;i<7;i++)B("231F1D",-.21f+i*.069f,1.62f,-.22f,.036f,.1f,.02f);
            B("17303A",0,1.16f,-1.16f,1.48f,.58f,.02f,3,24);
        }
        for(int a=-1;a<=1;a+=2){
            B("191F23",0,.434f,2.19f*a,1.85f,.126f,.14f);
            B("92968A",0,.49f,2.24f*a,1.84f,.035f,.05f);
            B("161B20",a*.9f,.61f,0,.02f,.074f,4.34f);
            B("B3AD91",a*.9f,.86f,0,.025f,.018f,4.13f);
            B("302725",a*.776f,1.16f,-.225f,.084f,.55f,.087f);
            B(c,a*.762f,1.18f,-1.155f,.105f,.59f,.146f,0,24);
            B(c,a*.764f,1.16f,.946f,.075f,.65f,.087f,0,-31);
            B("141B1D",a*.97f,.98f,.69f,.24f,.126f,.13f);
            B("211F1F",a*.61f,.713f,-2.18f,.5f,.19f,.07f);
            B("FF3415",a*.63f,.715f,-2.23f,.405f,.128f,.033f,1);
            B("FF9526",a*.788f,.715f,-2.25f,.083f,.122f,.02f,1);
            B("FFE0A1",a*.652f,.71f,2.195f,.36f,.19f,.068f,1);
            Glow(t,new(a*.65f,.7f,-2.3f),"FF3910",1.35f);
            for(int j=-1;j<=1;j+=2){
                var pos=new Vector3(a*.833f,.34f,j*1.42f);
                Part(t,"0B1114",pos,new(.68f,.248f,.68f),"Cylinder",0,new(0,0,90));
                Part(t,"878479",pos+Vector3.right*a*.134f,new(.39f,.038f,.39f),"Cylinder",0,new(0,0,90));
                B("15191C",a*.9f,.78f,j*.52f,.042f,.044f,.17f);
            }
            B("201F1E",a*.4f,.822f,-.047f,.62f,.59f,.12f);
        }
        if(taxi)for(int i=-7;i<8;i++)B("171F20",-.894f,.718f,i*.24f,.025f,.108f,.12f);
        B("DDD6A7",0,.65f,-2.19f,.51f,.144f,.02f);
        for(int i=0;i<7;i++)B("1D2826",-.19f+i*.061f,.647f,-2.205f,.03f,.084f,.015f);
        B("232222",0,.87f,1.02f,1.43f,.21f,.29f);
        B("1B2025",0,1.354f,.75f,.29f,.099f,.051f);
        B("28353E",0,1.354f,.716f,.26f,.074f,.018f,3);
        return t;
    }
 }
}
