using UnityEngine;
using static UnityEngine.Mathf;
namespace Harameya.Film {
public partial class Director {
 // Mono mechanical beds made from filtered noise and uneven motor cycles.
 // Fade only the noisy edges so loops do not click. No imported recordings.
 AudioClip Workshop(string id,int source,int seconds){
    const int rate=24000;
    var data=new float[rate*seconds];var rng=new System.Random(730+source);
    float deep=0,air=0;
    for(int i=0;i<data.Length;i++){
        float t=i/(float)rate;
        float n=(float)rng.NextDouble()*2-1;
        deep+=.047f*(n-deep);air+=.32f*(n-air);
        float cycle=Sin(2*PI*t/seconds);
        float phi=2*PI*t*(source==0?52:source==1?37:source==2?74:102)+cycle*.95f;
        float edge=Clamp01(Min(t,seconds-t)*48);
        float puff=Pow(Clamp01(.5f+.5f*Sin(2*PI*7*t+cycle)),6);
        float belt=.22f+Clamp01(2.1f*cycle);
        float value=source switch {
            0=>belt*(.144f*Sin(phi)+.089f*Sin(2*phi)+deep*.87f+puff*(air*.27f+.038f*Sin(6*phi))),
            1=>(deep*1.19f+air*.12f+.099f*Sin(phi))*(.32f+Pow(.5f+.5f*cycle,3)),
            2=>(deep+.04f*Sin(phi))*(.51f+.38f*Sin(2*PI*t*3+.33f*cycle))+puff*air*.028f,
            _=>(air-deep)*.39f+.023f*Sin(phi)+.35f*air*(t<.11f||t>seconds-.16f?1:0)
        };
        data[i]=Clamp(value,-.86f,.86f)*edge;
    }
    var a=AudioClip.Create(id,data.Length,1,rate,false);a.SetData(data,0);localClips.Add(a);return a;
 }
 AudioSource receiver,steps;
 AudioClip sole;
 int dial;
 Transform needle;
 float walked;
 void Tune(int delta){
    dial=(dial+delta+11)%11;
    needle.localPosition=new(-2.838f,1.157f,-.93f+dial*.042f);
    receiver.pitch=.83f+dial*.038f;
    receiver.volume=weatherGain*(dial==7?.09f:.61f);
    Click();
    if(dial==7){Say(15);Mark(Lead.Tuned);receiver.PlayOneShot(latch);}
 }
 void FootSound(float metres){
    walked+=metres;
    if(walked<.77f)return;
    walked=0;
    steps.transform.position=foot+Vector3.up*.13f;
    steps.pitch=.85f+.12f*Sin(houseTime*16);
    bool cloth=Abs(foot.x)<1.95f&&Abs(foot.z+.33f)<1.3f;
    steps.volume=weatherGain*(cloth?.11f:foot.z< -3?.36f:.21f);
    steps.PlayOneShot(sole);
 }
}
}
