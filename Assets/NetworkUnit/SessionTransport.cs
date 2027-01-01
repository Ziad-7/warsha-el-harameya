using UnityEngine;
using LiteNetLib;
using LiteNetLib.Utils;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.IO;

namespace Harameya.Online {
 public sealed partial class CrewSession : MonoBehaviour {
  const int Port=28417,Version=301;
  static readonly string[] Names={"Ziad","Seif","Gomaa","Hesham","Essmat","Fathallah","Wageeh"};
  enum Message:byte { Welcome, Roster, Move, Frame, Act, Chat, Speech, Notice, Clue, End }
  enum Order:byte { Ready, Start, Use, Drop, Restart }
  enum Round:byte { Lobby, Search, Carry, Won, Lost }
  sealed class Member {
   public int id,face;
   public NetPeer link;
   public bool ready,muted,online,running;
   public Vector3 pos,velocity,target;
   public float yaw,facing,until,lastMove,chatAt,useAt,nextWindow,voiceWindow;
   public int packets,voices,inputNo;
   public Vector2 stick;
   public string ticket;
   public CharacterController motor;
   public Transform visual,mouth;
   public Talk talk;
   public Harameya.Cast.CastActor actor;
   public string Name=>Names[face];
  }
  readonly Dictionary<int,Member> members=new();
  readonly Dictionary<NetPeer,Member> links=new();
  NetManager net;
  NetPeer server;
  bool host,pending,opened,closed,inside;
  string address="127.0.0.1",secret="",ticket="",error="",notice="";
  int selected,local,nextId,epoch,actionId,tick,latest,inputNo;
  float expiry,attemptAt,noticeEnd,connecting;
  int attempts;
  static float Now=>Time.realtimeSinceStartup;
  Member Me=>members.TryGetValue(local,out var me)?me:null;
  static string Token(){
   var bytes=new byte[16];using var rng=RandomNumberGenerator.Create();rng.GetBytes(bytes);
   return Convert.ToBase64String(bytes).TrimEnd('=').Replace('+','-').Replace('/','_');
  }
  static bool Private(IPAddress ip){
   if(ip.AddressFamily!=AddressFamily.InterNetwork)return false;
   var b=ip.GetAddressBytes();
   return IPAddress.IsLoopback(ip)||b[0]==10||b[0]==192&&b[1]==168||b[0]==172&&b[1]>=16&&b[1]<=31||b[0]==100&&b[1]>=64&&b[1]<=127;
  }
  static byte[] Pack(Message kind,Action<BinaryWriter> body=null){
   using var s=new MemoryStream(128);using var w=new BinaryWriter(s);
   w.Write((byte)kind);body?.Invoke(w);return s.ToArray();
  }
  static void Put(BinaryWriter w,Vector3 v){w.Write(v.x);w.Write(v.y);w.Write(v.z);}
  static Vector3 Get(BinaryReader r)=>new(r.ReadSingle(),r.ReadSingle(),r.ReadSingle());
  static string ReadText(BinaryReader r,int max){
   int n=r.ReadUInt16();if(n>max||r.BaseStream.Length-r.BaseStream.Position<n)throw new InvalidDataException();
   return Encoding.UTF8.GetString(r.ReadBytes(n));
  }
  static void WriteText(BinaryWriter w,string s){var b=Encoding.UTF8.GetBytes(s);w.Write((ushort)b.Length);w.Write(b);}
  void Send(NetPeer to,byte[] data,DeliveryMethod how=DeliveryMethod.ReliableOrdered){
   if(to==null||data.Length>1000)return;
   if(how==DeliveryMethod.ReliableOrdered&&to.GetPacketsCountInReliableQueue(0,true)>48){to.Disconnect();return;}
   to.Send(data,how);
  }
  void All(byte[] bytes,DeliveryMethod how=DeliveryMethod.ReliableOrdered){
   foreach(var m in members.Values)if(m.online&&m.link!=null)Send(m.link,bytes,how);
  }
  void Tell(Member m,string text){
   if(m.id==local){notice=text;noticeEnd=Now+3;}
   else Send(m.link,Pack(Message.Notice,w=>WriteText(w,text)));
  }
  void Everyone(string text){foreach(var m in members.Values)if(m.online)Tell(m,text);}
  void Connect(bool owner){
   if(net!=null||!opened||closed)return;
   if(!IPAddress.TryParse(address.Trim(),out var ip)||!Private(ip)){error="Choose a private IPv4 or loopback address";return;}
   if(!owner&&secret.Length!=22){error="Enter the 22-character invitation";return;}
   error="";host=owner;pending=!host;connecting=Now;
   var listen=new EventBasedNetListener();
   listen.ConnectionRequestEvent+=Admit;
   listen.PeerDisconnectedEvent+=Gone;
   listen.NetworkReceiveEvent+=Receive;
   net=new NetManager(listen){IPv6Enabled=false,AutoRecycle=true,EnableStatistics=true,DisconnectTimeout=6500,MaxConnectAttempts=9,ReconnectDelay=500,MaxFragmentsCount=4,UpdateTime=10};
   try{
    if(!net.Start(host?ip:IPAddress.Any,IPAddress.IPv6None,host?Port:0))throw new SocketException();
    if(host){
     secret=Token();expiry=Now+900;local=++nextId;
     members.Add(local,new Member{id=local,face=selected,online=true,ready=true});
     inside=true;
    }else{
     var h=new NetDataWriter();h.Put(Version);h.Put((byte)selected);h.Put(secret);h.Put(ticket);
     server=net.Connect(new IPEndPoint(ip,Port),h);
    }
   }catch(Exception){ResetRoom("Could not bind. Check the local address and UDP port.");}
  }
  void Admit(ConnectionRequest q){
   void Deny(string why)=>q.Reject(Encoding.ASCII.GetBytes(why));
   if(!host||!Private(q.RemoteEndPoint.Address)){q.Reject();return;}
   if(Now>attemptAt){attempts=0;attemptAt=Now+3;}
   if(++attempts>12){q.Reject();return;}
   try{
    var d=q.Data;
    if(d.AvailableBytes>96||d.GetInt()!=Version){Deny("Wrong version");return;}
    int face=d.GetByte();var key=d.GetString(32);var resume=d.GetString(32);
    if(face>=Names.Length||key!=secret||d.AvailableBytes!=0){Deny("Invitation rejected");return;}
    Member user=null;
    foreach(var m in members.Values)if(m.face==face){
     if(m.online||resume!=m.ticket||m.until<Now){Deny("Name occupied");return;}
     user=m;
    }
    if(user==null&&Now>=expiry){Deny("Invite expired");return;}
    if(user==null&&members.Count>=4){Deny("Room full");return;}
    var peer=q.Accept();if(peer==null)return;
    if(user==null){
     user=new Member{id=++nextId,face=face,ticket=Token()};members.Add(user.id,user);
     if(Playing)Spawn(user,TeamStart());
    }
    user.online=true;user.link=peer;user.inputNo=0;user.lastMove=0;user.stick=default;user.packets=0;
    if(user.motor)user.motor.gameObject.SetActive(true);
    links.Add(peer,user);lastActions.Remove(user.id);
    Send(peer,Pack(Message.Welcome,w=>{w.Write(user.id);WriteText(w,user.ticket);}));
    Publish();if(reader==user.id)Clue(user);
   }catch(Exception){if(q.Data!=null)q.Reject();}
  }
  string failure;
  void Gone(NetPeer p,DisconnectInfo info){
   if(!host){
    if(failure!=null)return;
    failure=inside?"Host disconnected. Rejoin or return to title.":"Timed out. Check the private network and invitation.";
    var data=info.AdditionalData;
    if(data!=null&&data.AvailableBytes>0&&data.AvailableBytes<=64)failure=Encoding.ASCII.GetString(data.GetRemainingBytes());
    return;
   }
   if(!links.TryGetValue(p,out var m))return;
   links.Remove(p);m.link=null;m.online=m.ready=false;m.until=Now+30;m.stick=default;
   if(m.motor)m.motor.gameObject.SetActive(false);
   Silence(m);
   if(carrier==m.id){carrier=0;paper=depot;Everyone("Manifest returned to dispatch");}
   if(reader==m.id&&round==Round.Search)reader=0;
   Publish();
  }
  bool Budget(Member m){
   if(Now>=m.nextWindow){m.nextWindow=Now+1;m.packets=0;}
   return ++m.packets<=120;
  }
  void Receive(NetPeer p,NetPacketReader data,byte channel,DeliveryMethod how){
   if(data.AvailableBytes is <1 or >1000)return;
   Member sender=null;
   if(host&&(!links.TryGetValue(p,out sender)||!Budget(sender))||!host&&p!=server)return;
   try{
    using var r=new BinaryReader(new MemoryStream(data.GetRemainingBytes()));
    var kind=(Message)r.ReadByte();
    if(kind==Message.Speech){if(how==DeliveryMethod.Unreliable)Hear(sender,r);return;}
    if(kind==Message.Move||kind==Message.Frame){
     if(how!=DeliveryMethod.Sequenced)return;
     if(host&&kind==Message.Move)Intent(sender,r);
     if(!host&&kind==Message.Frame&&inside)Frame(r);
     return;
    }
    if(how!=DeliveryMethod.ReliableOrdered)return;
    if(host){
     if(kind==Message.Act)Apply(sender,r.ReadInt32(),(Order)r.ReadByte(),r.ReadInt32());
     if(kind==Message.Chat)RelayText(sender,r.ReadInt32(),ReadText(r,480));
    }else switch(kind){
     case Message.Welcome:local=r.ReadInt32();ticket=ReadText(r,32);pending=false;inside=true;break;
     case Message.Roster:ReadRoster(r);break;
     case Message.Clue:known=r.ReadInt32();break;
     case Message.Notice:notice=ReadText(r,200);noticeEnd=Now+3;break;
     case Message.Chat:Display(r.ReadInt32(),r.ReadBoolean(),ReadText(r,480));break;
     case Message.End:failure="Host closed the ledger. Return to title.";break;
    }
   }catch(Exception e)when(e is IOException||e is ArgumentException||e is InvalidDataException){p.Disconnect();}
  }
  void Publish(){
   if(!host)return;
   All(Pack(Message.Roster,w=>{
    w.Write(epoch);w.Write((byte)round);w.Write(clock);w.Write(reader);w.Write(carrier);Put(w,paper);
    w.Write(wrong);w.Write((byte)members.Count);
    foreach(var m in members.Values){w.Write(m.id);w.Write((byte)m.face);w.Write(m.ready);w.Write(m.online);Put(w,m.pos);w.Write(m.yaw);}
   }));
  }
  void ReadRoster(BinaryReader r){
   int revision=r.ReadInt32();bool fresh=epoch!=revision;epoch=revision;
   round=(Round)r.ReadByte();clock=r.ReadSingle();reader=r.ReadInt32();carrier=r.ReadInt32();paper=Get(r);
   int prevWrong=wrong;wrong=r.ReadInt32();if(!fresh&&wrong>prevWrong)Alarm();int count=r.ReadByte();if(count>4)throw new InvalidDataException();
   if(fresh){known=-1;inputNo=0;ClearHistory();FlushVoice();chatOpen=panel=false;}
   var removed=new List<int>(members.Keys);
   for(int i=0;i<count;i++){
    int id=r.ReadInt32(),face=r.ReadByte();if(face>=7)throw new InvalidDataException();
    bool ready=r.ReadBoolean(),online=r.ReadBoolean();var pos=Get(r);var yaw=r.ReadSingle();
    removed.Remove(id);
    if(!members.TryGetValue(id,out var m)){members[id]=m=new Member{id=id,face=face};}
    bool reset=fresh||!m.online||!m.motor;
    m.online=online;m.ready=ready;
    if(Playing&&online&&reset){Spawn(m,pos);m.yaw=m.facing=yaw;}
    if(m.motor)m.motor.gameObject.SetActive(Playing&&online);
    if(!online)Silence(m);
   }
   foreach(int id in removed)Remove(id);
   if(!Playing)FlushVoice();
  }
  void Remove(int id){
   var m=members[id];Silence(m);if(m.motor)Destroy(m.motor.gameObject);members.Remove(id);lastActions.Remove(id);
   if(recipient==id)recipient=0;
  }
  void Poll(){
   if(net==null)return;
   net.PollEvents();
   if(pending&&Now-connecting>9)failure="Join timed out";
   if(failure!=null){ResetRoom(failure);return;}
   if(!host)return;
   int expired=0;
   foreach(var m in members.Values)if(!m.online&&m.until<=Now){expired=m.id;break;}
   if(expired!=0){Remove(expired);Publish();}
  }
 }
}
