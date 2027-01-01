using UnityEngine;
namespace Harameya.Online {
 // Feed exactly the number of source samples consumed by each DSP block.
 // Never call gameplay, devices or the codec on Unity's audio thread.
 [RequireComponent(typeof(AudioSource))]
 public sealed class VoiceSink:MonoBehaviour {
  readonly float[] samples=new float[320*8];
  int read,write;
  double phase,ratio;
  public int Played {get; private set;}
  public int Buffered{get{lock(samples)return write-read;}}
  void Awake(){ratio=16000.0/Mathf.Max(1,AudioSettings.outputSampleRate);}
  public void Enqueue(float[] block){
   lock(samples){
    if(write-read+block.Length>samples.Length)read=write;
    foreach(float v in block)samples[write++%samples.Length]=v;
   }
  }
  void OnAudioFilterRead(float[] data,int channels){
   lock(samples){
    for(int i=0;i<data.Length;i+=channels){
     float v=0;
     if(read<write){
      float a=samples[read%samples.Length],b=read+1<write?samples[(read+1)%samples.Length]:a;
      v=a+(b-a)*(float)phase;phase+=ratio;
      while(phase>=1){phase--;if(read<write){read++;Played++;}}
     }
     for(int c=0;c<channels;c++)data[i+c]=v;
    }
    if(read==write)read=write=0;
   }
  }
 }
}
