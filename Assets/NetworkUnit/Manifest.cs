using UnityEngine;
using System.IO;
using System.Collections.Generic;
using LiteNetLib;

namespace Harameya.Online {
 public sealed partial class CrewSession {
  const float Step=1f/30;
  Round round;
  bool Playing=>round==Round.Search||round==Round.Carry;
  int reader,carrier,solution,known=-1,wrong;
  float clock,accum,pitch;
  Vector3 dispatch,depot,lever,dock,paper;
  readonly Vector3[] crates=new Vector3[3];
  static readonly string[] Marks={"PALM  17","MOON  42","BOAT  86"};
  int Count {get{int n=0;foreach(var m in members.Values)if(m.online)n++;return n;}}
  bool Ready{get{foreach(var m in members.Values)if(m.online&&!m.ready)return false;return Count>=2;}}
  Vector3 TeamStart(){
   if(Me!=null&&Me.motor)return ClearSpot(Me.pos+Vector3.right*1.2f);
   return dispatch+Vector3.back*3;
  }
  void Clue(Member m){
   if(m.id==local)known=solution;
   else Send(m.link,Pack(Message.Clue,w=>w.Write(solution)));
  }
  void Request(Order action){
   if(Me==null)return;
   if(host)Apply(Me,epoch,action,++actionId);
   else Send(server,Pack(Message.Act,w=>{w.Write(epoch);w.Write((byte)action);w.Write(++actionId);}));
  }
  readonly Dictionary<int,int> lastActions=new();
  void Apply(Member m,int revision,Order order,int serial){
   if(!host||!m.online||revision!=epoch||serial<=0||lastActions.TryGetValue(m.id,out int prior)&&serial<=prior)return;
   lastActions[m.id]=serial;
   if(order==Order.Ready&&!Playing&&m.id!=local){m.ready=!m.ready;Publish();return;}
   if(order==Order.Restart&&m.id==local){Finish(Round.Lobby);return;}
   if(order==Order.Start&&m.id==local&&!Playing&&Ready){
    epoch++;round=Round.Search;clock=195;carrier=reader=wrong=0;known=-1;solution=Random.Range(0,3);
    FlushVoice();paper=depot;map=panel=chatOpen=false;ClearHistory();
    int seat=0;
    foreach(var person in members.Values)if(person.online){
     Spawn(person,ClearSpot(dispatch+new Vector3(.65f+seat++*1.05f,0,-3.1f)));
     person.yaw=person.facing=0;person.inputNo=0;
    }
    Publish();return;
   }
   if(!Playing||Count<2||Now<m.useAt)return;
   m.useAt=Now+.25f;
   if(order==Order.Drop&&carrier==m.id){
    carrier=0;paper=m.pos;Publish();return;
   }
   if(order!=Order.Use)return;
   int at=Target(m);
   if(at==0){
    if(reader!=0&&reader!=m.id){Tell(m,"Ask the dispatcher for the mark");return;}
    reader=m.id;Publish();Clue(m);return;
   }
   if(at>=1&&at<=3){
    if(reader==0||reader==m.id){Tell(m,"The other clerk must check the crate");return;}
    if(at-1!=solution){
     wrong++;clock=Mathf.Max(0,clock-15);Everyone("Wrong seal   /   15 seconds lost. Try again.");Alarm();Publish();return;
    }
    carrier=m.id;round=Round.Carry;Everyone("Matched. Head north to the river, then east.");Publish();return;
   }
   if(at==4){carrier=m.id;Publish();return;}
   if(at==5){
    if(carrier==0||carrier==m.id||!Near(members[carrier],dock,4.5f)){Tell(m,"A teammate must hold the manifest on the ramp");return;}
    Finish(Round.Won);
   }
  }
  void Finish(Round outcome){
   round=outcome;epoch++;known=-1;carrier=reader=0;FlushVoice();map=panel=chatOpen=false;
   foreach(var m in members.Values){m.ready=m.id==local;if(m.motor)m.motor.gameObject.SetActive(false);}
   Publish();
  }
  static bool Blocked(Vector3 a,Vector3 b)=>Physics.Linecast(a,b,1,QueryTriggerInteraction.Ignore);
  bool Near(Member m,Vector3 p,float reach=2.1f)=>m.online&&Vector3.Distance(m.pos,p)<reach&&!Blocked(m.pos+Vector3.up*1.48f,p+Vector3.up);
  int Target(Member m){
   if(round==Round.Search){
    if(Near(m,dispatch))return 0;
    float best=2.15f;int result=-1;
    for(int i=0;i<3;i++)if(Near(m,crates[i],best)){best=Vector3.Distance(m.pos,crates[i]);result=i+1;}
    return result;
   }
   if(carrier==0&&Near(m,paper))return 4;
   return Near(m,lever)?5:-1;
  }
  struct Command {public int seq;public Vector2 axis;public float yaw;public bool sprint;}
  readonly Queue<Command> history=new();
  void ClearHistory(){history.Clear();pitch=0;}
  void Intent(Member m,BinaryReader r){
   int rev=r.ReadInt32(),seq=r.ReadInt32();float x=r.ReadSingle(),y=r.ReadSingle(),yaw=r.ReadSingle();bool run=r.ReadBoolean();
   if(!Playing||rev!=epoch||seq<=m.inputNo||!(Mathf.Abs(x)<=1&&Mathf.Abs(y)<=1&&Mathf.Abs(yaw)<=361))return;
   m.stick=Vector2.ClampMagnitude(new Vector2(x,y),1);m.yaw=yaw;m.running=run;m.inputNo=seq;m.lastMove=Now;
  }
  static void Move(Member m,Vector2 axis,float angle,bool sprint){
   var delta=Quaternion.Euler(0,angle,0)*new Vector3(axis.x,0,axis.y)*(sprint?6.4f:4.3f);
   m.motor.Move((delta+Vector3.down*4)*Step);
   m.pos=m.motor.transform.position;
   m.velocity=delta;
  }
  void Sim(Vector2 input,bool sprint){
   var me=Me;
   if(!Playing||me==null||!me.motor)return;
   if(!host){
    int n=++inputNo;float y=me.yaw;
    Send(server,Pack(Message.Move,w=>{w.Write(epoch);w.Write(n);w.Write(input.x);w.Write(input.y);w.Write(y);w.Write(sprint);}),DeliveryMethod.Sequenced);
    Move(me,input,y,sprint);
    if(history.Count>=40)history.Dequeue();
    history.Enqueue(new Command{seq=n,axis=input,yaw=y,sprint=sprint});return;
   }
   tick++;
   if(Count>=2)clock-=Step;
   if(clock<=0){Finish(Round.Lost);return;}
   foreach(var m in members.Values)if(m.online){
    if(m==me)Move(me,input,me.yaw,sprint);
    else Move(m,Now-m.lastMove>.25f?Vector2.zero:m.stick,m.yaw,m.running);
    if(m.pos.y< -2||Mathf.Abs(m.pos.x)>232||Mathf.Abs(m.pos.z)>159){
     if(m.id==carrier){carrier=0;paper=depot;}
     Spawn(m,ClearSpot(dispatch+Vector3.back*3));Publish();
    }
   }
   if(tick%2==0)All(Pack(Message.Frame,w=>{
    w.Write(epoch);w.Write(tick);w.Write(clock);
    foreach(var m in members.Values)if(m.online){w.Write(m.id);w.Write(m.inputNo);Put(w,m.pos);w.Write(m.yaw);Put(w,m.velocity);}
   }),DeliveryMethod.Sequenced);
  }
  void Frame(BinaryReader r){
   int rev=r.ReadInt32(),t=r.ReadInt32();
   if(!Playing||rev!=epoch||t<=latest)return;
   latest=t;clock=r.ReadSingle();
   while(r.BaseStream.Position<r.BaseStream.Length){
    int id=r.ReadInt32(),ack=r.ReadInt32();var pos=Get(r);float yaw=r.ReadSingle();var v=Get(r);
    if(!members.TryGetValue(id,out var m)||!m.online||!m.motor)continue;
    if(id==local){
     while(history.Count>0&&history.Peek().seq<=ack)history.Dequeue();
     Vector3 estimate=pos;
     foreach(var cmd in history)estimate+=Quaternion.Euler(0,cmd.yaw,0)*new Vector3(cmd.axis.x,0,cmd.axis.y)*(cmd.sprint?6.4f:4.3f)*Step;
     if((estimate-m.pos).sqrMagnitude>.075f){
      SetPosition(m,pos);
      foreach(var cmd in history)Move(m,cmd.axis,cmd.yaw,cmd.sprint);
     }
    }else{m.target=pos;m.yaw=yaw;m.velocity=v;}
   }
  }
 }
}
