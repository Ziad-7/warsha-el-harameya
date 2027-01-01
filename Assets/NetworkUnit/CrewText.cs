using UnityEngine;
using System.Text;
using System.Collections.Generic;
namespace Harameya.Online {
 public sealed partial class CrewSession {
  bool chatOpen,direct,focusChat;
  int recipient,textReceived;
  string entry="";
  readonly Queue<string> recent=new();
  float textUntil;
  void WriteChat(string value,int target){
   if(!Playing||Me==null)return;
   if(host)RelayText(Me,target,value);
   else Send(server,Pack(Message.Chat,w=>{w.Write(target);WriteText(w,value);}));
  }
  static string Clean(string input){
   var b=new StringBuilder();
   foreach(char c in input){
    if(b.Length==112)break;
    if(c>=' '&&c<='~'||c>='\u0600'&&c<='\u06ff'&&char.GetUnicodeCategory(c)!=System.Globalization.UnicodeCategory.Format)b.Append(c=='<'?'‹':c=='>'?'›':c);
   }
   return b.ToString().Trim();
  }
  void RelayText(Member from,int target,string value){
   if(!Playing||Now<from.chatAt)return;
   from.chatAt=Now+.75f;string text=Clean(value);if(text.Length==0)return;
   bool sent=false;
   foreach(var m in members.Values){
    if(!m.online||m==from||(target!=0?m.id!=target:!InRange(from,m)))continue;
    if(m==Me)Display(from.id,target!=0,text);
    else Send(m.link,Pack(Message.Chat,w=>{w.Write(from.id);w.Write(target!=0);WriteText(w,text);}));
    sent=true;
   }
   Tell(from,sent?"Message delivered to channel":"No recipient available");
  }
  void Display(int from,bool whisper,string text){
   if(!members.TryGetValue(from,out var sender)||sender.muted)return;
   textReceived++;if(recent.Count>=3)recent.Dequeue();
   recent.Enqueue((whisper?"[private]  ":"")+sender.Name+"   "+Shape(text));textUntil=Now+9;
  }
  void NextPerson(){
   int first=0,next=0;
   foreach(var m in members.Values)if(m.online&&m.id!=local){
    if(first==0||m.id<first)first=m.id;
    if(m.id>recipient&&(next==0||m.id<next))next=m.id;
   }
   recipient=next!=0?next:first;
  }
  // Arabic base letters in Unicode presentation forms B order.
  const string Arabic="ءآأؤإئابةتثجحخدذرزسشصضطظعغفقكلمنهوىي";
  static readonly int[] Forms={0xfe80,0xfe81,0xfe83,0xfe85,0xfe87,0xfe89,0xfe8d,0xfe8f,0xfe93,0xfe95,0xfe99,0xfe9d,0xfea1,0xfea5,0xfea9,0xfeab,0xfead,0xfeaf,0xfeb1,0xfeb5,0xfeb9,0xfebd,0xfec1,0xfec5,0xfec9,0xfecd,0xfed1,0xfed5,0xfed9,0xfedd,0xfee1,0xfee5,0xfee9,0xfeed,0xfeef,0xfef1};
  static bool Joins(char c)=>Arabic.IndexOf(c)>=0&&"ءآأؤإاةدذرزوى".IndexOf(c)<0;
  static string Shape(string s){
   char[] run=s.ToCharArray();bool rtl=false;
   for(int i=0;i<s.Length;i++){
    int index=Arabic.IndexOf(s[i]);if(index<0)continue;
    rtl=true;
    bool prev=i>0&&Joins(s[i-1])&&index!=0;
    bool next=i+1<s.Length&&Joins(s[i])&&Arabic.IndexOf(s[i+1])>0;
    run[i]=(char)(Forms[index]+(prev?1:0)+(next?2:0));
   }
   if(!rtl)return s;
   System.Array.Reverse(run);
   for(int i=0;i<run.Length;){
    if(!char.IsLetterOrDigit(run[i])||run[i]>=0xfe80){i++;continue;}
    int start=i;
    while(i<run.Length&&char.IsLetterOrDigit(run[i])&&run[i]<0xfe80)i++;
    System.Array.Reverse(run,start,i-start);
   }
   return new string(run);
  }
 }
}
