using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Concentus;
using Concentus.Enums;
using LiteNetLib;

namespace Harameya.Online {
 public sealed partial class CrewSession {
  const int Rate=16000,Samples=320;
  sealed class Talk:IDisposable{
   public AudioSource source;
   public AudioLowPassFilter filter;
   public VoiceSink sink;
   public float speaking,lastArrival,jitter;
   public int next,peak,lost,decoded;
   public readonly SortedDictionary<int,byte[]> frames=new();
   readonly IOpusDecoder decoder=OpusCodecFactory.CreateDecoder(Rate,1);
   readonly float[] block=new float[Samples];
   bool started;
   public Talk(Transform mouth){
    source=mouth.gameObject.AddComponent<AudioSource>();source.playOnAwake=false;
    sink=mouth.gameObject.AddComponent<VoiceSink>();filter=mouth.gameObject.AddComponent<AudioLowPassFilter>();
    source.loop=true;source.spatialBlend=1;source.dopplerLevel=0;
    source.rolloffMode=AudioRolloffMode.Linear;source.minDistance=2;source.maxDistance=100;source.Play();
   }
   public void Add(int seq,byte[] bytes){
    if(seq<next||frames.ContainsKey(seq))return;
    float delta=Now-lastArrival;
    if(lastArrival==0||delta>.24f||seq-next>12){frames.Clear();next=seq;started=false;}
    else jitter=Mathf.Lerp(jitter,Mathf.Abs(delta-.02f),.12f);
    if(frames.Count>=8){ // Keep the freshest eight frames during a burst.
     using var it=frames.Keys.GetEnumerator();
     if(!it.MoveNext()||seq<it.Current)return;
     next=it.Current+1;frames.Remove(it.Current);
    }
    lastArrival=Now;speaking=Now+.2f;frames.Add(seq,bytes);peak=Mathf.Max(peak,frames.Count);
   }
   public void Pump(){
    if(!started&&frames.Count<Mathf.Clamp(2+Mathf.RoundToInt(jitter*80),2,5)&&Now-lastArrival<.055f)return;
    started=true;
    for(int i=0;i<4&&frames.Count>0;i++){
     if(sink.Buffered>=Samples*4)break;
     if(!frames.TryGetValue(next,out var bytes)){
      if(frames.Count<2&&Now-lastArrival<.04f)return;
      lost++;bytes=Array.Empty<byte>();
     }
     frames.Remove(next++);
     try{
      int length=decoder.Decode(bytes.AsSpan(),block.AsSpan(),Samples,false);
      if(length!=Samples)continue;
      decoded++;
      sink.Enqueue(block);
     }catch(Exception){decoder.ResetState();}
    }
   }
   public void Dispose(){
    if(source)source.Stop();
    if(sink)UnityEngine.Object.Destroy(sink);
    if(filter)UnityEngine.Object.Destroy(filter);
    if(source)UnityEngine.Object.Destroy(source);
    decoder.Dispose();frames.Clear();
   }
  }
  IOpusEncoder encoder;
  int seqNo,micRead,device;
  AudioClip mic;
  string activeDevice;
  readonly float[] input=new float[Samples];
  readonly byte[] compressed=new byte[128];
  float volume=.8f,txUntil;
  bool enabledMic,muteAll,monitor;
  KeyCode ptt=KeyCode.T;
  string[] devices=Array.Empty<string>();
  readonly HashSet<int> hearing=new();
  float micCheck;
  int sentVoice,voiceBytes,receivedVoice,forwardedVoice;
  long encodeTicks;
  void CarveAudio(){
   float[] samples=new float[6000];
   for(int i=0;i<samples.Length;i++)samples[i]=Mathf.Sin(i*.34f)*.29f*Mathf.Sin(Mathf.PI*i/samples.Length);
   alarmClip=AudioClip.Create("Dock bell",samples.Length,1,Rate,false);alarmClip.SetData(samples,0);
  }
  void Alarm(){if(alarmClip)AudioSource.PlayClipAtPoint(alarmClip,depot+Vector3.up,.65f);}
  void Silence(Member m){
   m.talk?.Dispose();m.talk=null;
   hearing.RemoveWhere(k=>(k>>16)==m.id||(k&65535)==m.id);
  }
  bool Speaking(Member m)=>m.talk!=null&&Now<m.talk.speaking;
  void StopMic(){
   if(activeDevice!=null){string old=activeDevice;activeDevice=null;if(Array.IndexOf(Microphone.devices,old)>=0)Microphone.End(old);}
   if(mic)Destroy(mic);mic=null;Array.Clear(input,0,input.Length);micRead=0;txUntil=0;
  }
  void FlushVoice(){
   StopMic();foreach(var m in members.Values)Silence(m);
   encoder?.Dispose();encoder=null;hearing.Clear();monitor=false;
  }
  void OnApplicationFocus(bool focus){if(!focus&&opened)FlushVoice();}
  void Capture(){
   if(!Playing||!enabledMic||!Application.isFocused||panel||chatOpen||map||muteAll||(!Input.GetKey(ptt)&&!monitor)){
    if(mic||activeDevice!=null)StopMic();return;
   }
   if(monitor&&Now>micCheck){monitor=false;StopMic();Silence(Me);return;}
   if(!mic){
    devices=Microphone.devices;
    if(devices.Length==0){enabledMic=false;notice="No input device. Text remains available.";noticeEnd=Now+4;return;}
    activeDevice=devices[device%devices.Length];mic=Microphone.Start(activeDevice,true,1,Rate);
    if(!mic||mic.channels!=1||mic.frequency!=Rate){StopMic();enabledMic=false;notice="Input unavailable. Use text.";noticeEnd=Now+4;}return;
   }
   if(Array.IndexOf(Microphone.devices,activeDevice)<0){StopMic();enabledMic=monitor=false;return;}
   int end=Microphone.GetPosition(activeDevice);
   if(end<0||!Microphone.IsRecording(activeDevice)){StopMic();enabledMic=false;return;}
   int available=(end-micRead+mic.samples)%mic.samples;
   if(available>Samples*4){micRead=end;return;}
   for(;available>=Samples;available-=Samples){
    if(!mic.GetData(input,micRead))break;
    micRead=(micRead+Samples)%mic.samples;Encode(input);
   }
  }
  void Encode(float[] sound){
   if(encoder==null){
    encoder=OpusCodecFactory.CreateEncoder(Rate,1,OpusApplication.OPUS_APPLICATION_VOIP);
    encoder.Bitrate=20000;encoder.Complexity=4;
   }
   long start=System.Diagnostics.Stopwatch.GetTimestamp();
   int size=encoder.Encode(sound.AsSpan(),Samples,compressed.AsSpan(),compressed.Length);
   encodeTicks+=System.Diagnostics.Stopwatch.GetTimestamp()-start;
   if(size<=0)return;
   byte[] payload=new byte[size];Buffer.BlockCopy(compressed,0,payload,0,size);
   int seq=++seqNo;
   if(monitor){Play(Me,seq,payload);return;}
   sentVoice++;voiceBytes+=size;txUntil=Now+.08f;
   if(host)Forward(Me,seq,payload);
   else Send(server,Speech(0,seq,payload),DeliveryMethod.Unreliable);
  }
  byte[] Speech(int id,int seq,byte[] data)=>Pack(Message.Speech,w=>{w.Write(epoch);w.Write(id);w.Write(seq);w.Write(data);});
  void Hear(Member from,BinaryReader r){
   if(!Playing||r.ReadInt32()!=epoch)return;
   int id=r.ReadInt32(),seq=r.ReadInt32();
   int length=(int)(r.BaseStream.Length-r.BaseStream.Position);
   if(length<1||length>128||seq<=0||seq>int.MaxValue-20)return;
   if(host){
    if(Now>from.voiceWindow){from.voiceWindow=Now+1;from.voices=0;}
    if(++from.voices<=56)Forward(from,seq,r.ReadBytes(length));
   }else if(id!=local&&members.TryGetValue(id,out var speaker)&&speaker.online){
    receivedVoice++;Play(speaker,seq,r.ReadBytes(length));
   }
  }
  bool InRange(Member a,Member b){
   var d=a.pos-b.pos;int key=(a.id<<16)|b.id;
   bool valid=b.online&&a!=b&&Mathf.Abs(d.y)<3.25f&&d.sqrMagnitude<(hearing.Contains(key)?324:289);
   if(valid&&d.sqrMagnitude>36&&Blocked(a.pos+Vector3.up*1.5f,b.pos+Vector3.up*1.5f))valid=false;
   if(valid)hearing.Add(key);else hearing.Remove(key);return valid;
  }
  void Forward(Member from,int seq,byte[] data){
   var packet=Speech(from.id,seq,data);
   foreach(var m in members.Values)if(InRange(from,m)){
    if(m.id==local){receivedVoice++;Play(from,seq,data);}
    else{forwardedVoice++;Send(m.link,packet,DeliveryMethod.Unreliable);}
   }
  }
  void Play(Member speaker,int seq,byte[] data){
   if(muteAll||speaker.muted||!speaker.motor||!Playing||panel||map)return;
   if(speaker.talk==null)speaker.talk=new Talk(speaker==Me?speaker.motor.transform:speaker.mouth);
   speaker.talk.Add(seq,data);
  }
  void Listen(){
   foreach(var m in members.Values)if(m.talk!=null){
    var t=m.talk;
    if(m.muted||muteAll||!m.online||m==Me&&!monitor){Silence(m);continue;}
    float range=Vector3.Distance(Me.pos,m.pos);
    bool wall=Blocked(Me.pos+Vector3.up*1.5f,m.pos+Vector3.up*1.5f);
    t.filter.cutoffFrequency=wall?1150:7600;
    t.source.volume=volume*(wall?.31f:1)*Mathf.SmoothStep(1,0,Mathf.InverseLerp(2,18,range));
    t.Pump();
   }
  }
 }
}
