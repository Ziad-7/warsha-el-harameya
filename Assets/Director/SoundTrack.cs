using UnityEngine;
using static UnityEngine.Mathf;
using static Harameya.FilmLink;
namespace Harameya.Film {
public partial class Director {
 AudioSource music,weather,voice,fx;
 AudioClip latch,knock,horn,bell;
 int line;float lineLeft;
 float scoreGain=.72f,weatherGain=.62f,voiceGain=1;
 readonly string[] cast={"","HESHAM  /  TAPE","SEIF","GOMAA","ZIAD","SEIF","GOMAA","HESHAM","SEIF","HESHAM","SEIF","GOMAA"};
 readonly string[] words={"","I'll wait for you on the other side.","The case is in the second vehicle.","And the first one?","That's Hesham.","We're here for the money.","Ziad, get out!","Wait… I know that voice.","The market's quieter. The mill's quicker.","Last ferry's leaving. Move!","Now we're back in business.","Oh hell… they heard us."};
 readonly float[] starts={0,2,18,22,44,48,56,7},dur={0,3,3,3,2,3,2,3};
 AudioSource Channel(string clip=null){
    var s=gameObject.AddComponent<AudioSource>();s.playOnAwake=false;
    if(clip!=null){s.clip=Resources.Load<AudioClip>("Ferry/"+clip);s.volume=0;s.loop=true;s.Play();}
    return s;
 }
 AudioClip Sound(string key,float seconds,float frequency,float tail,float grit){
    var rng=new System.Random(230);int n=(int)(44100*seconds);
    var samples=new float[n];float air=0;
    for(int i=0;i<n;i++){
        float s=i/44100f,phase=s*frequency*6.28318f;
        air=.86f*air+.14f*((float)rng.NextDouble()*2-1);
        float env=Min(1,s*Min(3000,19/seconds))*Exp(-tail*s)*Min(1,(seconds-s)*18);
        samples[i]=env*(.24f*Sin(phase)+.11f*Sin(phase*1.49f)+.09f*Sin(phase*2.01f)+air*grit);
    }
    var clip=AudioClip.Create(key,n,1,44100,false);clip.SetData(samples,0);return clip;
 }
 void AudioSetup(){
    music=Channel("Score");weather=Channel("Rain");voice=Channel();fx=Channel();
    latch=Sound("Transport",.17f,710,45,1.35f);knock=Sound("Window",.26f,142,21,.63f);
    horn=Sound("Crossing",3.5f,114,.64f,.09f);bell=Sound("Bell",1.18f,773,4,.04f);
 }
 void Click()=>fx.PlayOneShot(latch,.48f);
 void StopLine(){voice.Stop();line=0;lineLeft=0;}
 void Speak(int i,float length){
    StopLine();line=i;lineLeft=length;
    voice.clip=Resources.Load<AudioClip>("Ferry/VO/Line"+i.ToString("00"));
    if(voice.clip)voice.Play();
 }
 void AudioBeat(float prev,float t){
    if(t-prev>1)return;
    bool Cross(float x)=>prev<x&&t>=x;
    if(Stage==Phase.Intro){
        for(int i=1;i<=6;i++)if(Cross(starts[i]))Speak(i,dur[i]);
        if(rehearsal&&Cross(12.2f))Click();
        if(rehearsal){
            if(Cross(13.15f)||Cross(27))fx.PlayOneShot(horn,.55f);
            for(int j=0;j<6;j++)if(Cross(25.7f+j*1.27f))fx.PlayOneShot(bell,.33f);
            if(Cross(39f)||Cross(39.8f)||Cross(40.6f))fx.PlayOneShot(knock);
        }
    }else{
        if(Cross(7))Speak(7,3);
        if(rehearsal&&Cross(14.7f))Click();
    }
 }
 void Mix(){
    float dt=Time.unscaledDeltaTime;
    if(Paused)return;
    if(line>0&&(lineLeft-=Time.deltaTime)<=0)StopLine();
    float t=ShotTime;
    bool silent=Stage==Phase.Intro&&(t<6||t>=33.45f&&t<46)||Stage==Phase.Finale&&t>11.8f;
    float score=silent?0:Stage==Phase.Menu?.76f:Stage==Phase.Play?(Alarm?.65f:.25f):.53f;
    if(flat)score=.087f;
    music.pitch=Stage==Phase.Play&&Alarm?1.06f:1;
    music.volume=MoveTowards(music.volume,scoreGain*score*(line>0||messageLeft>0||phoning?.36f:1),dt*(silent?2.4f:line>0?1.4f:.58f));
    float rain=Stage==Phase.Menu?.61f:rehearsal?(Stage==Phase.Intro&&t<15?.04f:Stage==Phase.Play&&exited?.48f:.31f):0;
    if(flat)rain=.09f+.21f*InverseLerp(0,3,foot.z);
    weather.volume=MoveTowards(weather.volume,rain*weatherGain,dt*.5f);
    voice.volume=voiceGain;fx.volume=weatherGain;
 }
}
}
