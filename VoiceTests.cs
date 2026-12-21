using System;
using System.Text;
using HeadSpeech;
partial class Checks {
 static string Show(State s,string input){
  string text=Voice.Render(input,s,77341,true);
  Console.WriteLine("{0} {1} -> {2}",s.Actor,input,text);
  if(string.IsNullOrEmpty(text))throw new Exception("empty speech");
  return text;
 }
 static void Check(bool b){if(!b)throw new Exception("voice regression");}
 static void Main(){
  try{Run();}catch(Exception e){Console.WriteLine(e.Message);Console.WriteLine(e.StackTrace);Environment.ExitCode=1;}
 }
 static void Run(){
  Console.OutputEncoding=Encoding.UTF8;
  Voice.Load(AppDomain.CurrentDomain.BaseDirectory);
  var dune=new State{Actor=2};
  Func<string,string> english=x=>Voice.Render(x,dune,42,true);
  EnglishRegression();
  Check(english("Hello, friend!")=="He-llo, fri-end!");
  Check(english("I need water!")=="Dune ne-ed wa-ter!");
  Check(english("Where is the exit?").EndsWith("?"));
  Check(Draft.Make("/w Alex I need water!",english).Text=="/w Alex Dune ne-ed wa-ter!");
  foreach(string raw in new[]{"/help","https://example.org","hello.txt","@Alex hello","Dune ne-ed wa-ter!"})
   Check(english(raw)==raw);
  Check(Voice.Render("Help me",new State{Actor=0},1,true)=="Give me a hand");
  Check(Voice.Render("Help me",new State{Actor=1},1,true)=="Please assist me");
  Console.WriteLine("English voices, whisper routing and protected input OK.");
  Check(Draft.RestoreFragments("嗯你...冖","__..._",35)=="嗯你...冖");
  Check(Draft.RestoreFragments("你好","__",35)=="__");
  Check(Draft.RestoreFragments("嗯你...冖","__..._",51)=="__..._");
  Check(Draft.RestoreFragments("嗯你...冖","其他结果",35)=="其他结果");
  for(int h=0;h<50;h++){
   string text=Voice.Render("你好，给我一点吃的",new State{Actor=2,Health=h},77341,true);
   string mask=System.Text.RegularExpressions.Regex.Replace(text,@"[^\s?!.-]","_");
   Check(Draft.RestoreFragments(text,mask,h)==text);
  }
  Func<string,string> convert=x=>"沙—丘..."+x;
  foreach(string prefix in new[]{"","/w Alice ","/whisper Bob ","/team ","/t "}){
   var draft=Draft.Make(prefix+"我渴了",convert);
   Check(draft.Text==prefix+"沙—丘...我渴了"&&draft.Raw==prefix+"我渴了");
  }
  foreach(string raw in new[]{"/help","/clear","/me test","/w Alice","/t /clear","\uf000物品","/console 你好"})
   Check(Draft.Make(raw,convert).Text==raw);
  Check(Draft.Make("我渴了",x=>new string('水',151)).Text=="我渴了");
  Check(Draft.Make("我渴了",x=>new string('水',150)).Text.Length==150);
  Console.WriteLine("Outgoing chat: public, team, whisper, commands, links and length OK.");
  for(int i=0;i<3;i++){
   var s=new State{Actor=i};
   string calm=Show(s,"我渴了");
   s.Health=15;
   string broken=Show(s,"我渴了");
   Check(broken!=calm&&broken==Voice.Render("我渴了",s,77341,true));
   Check(Voice.Render("我渴了",s,77341,false)==calm);
   s.Health=100;s.Mood=50;Check(Show(s,"我渴了")!=calm);s.Mood=0;
   Show(s,"你好，给我一点吃的");
   Show(s,"我需要两瓶水");
   Show(s,"不要打开右边的门");
   Check(Show(s,"沙—丘...需—需要 两瓶 水")=="沙—丘...需—需要 两瓶 水");
   Check(Show(s,"/help")=="/help");
   Check(Show(s,"<color=red>你好</color>")=="<color=red>你好</color>");
   s.Mood=-45;Check(Show(s,"我渴了")!=calm);
   Check(Voice.Render("我渴了",s,77341,false)==calm);
   s.Mood=0;s.Pain=95;Check(Show(s,"小心")!="小心");
   s.Pain=0;s.Trauma=90;Check(Show(s,"小心")!="小心");
  }
 }
}
