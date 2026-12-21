using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Runtime.InteropServices;

namespace HeadSpeech {
internal struct State {
 public int Actor;
 public int? Health;
 public int Tone {get{return Trauma>80||Pain>80?3:Mood < -30||Pain>35?2:Mood>35?1:0;}}
 public float Mood, Pain, Trauma;
}
internal static class Voice {
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true,ExactSpelling=true)]
 static extern IntPtr LoadLibraryW(string path);
 [DllImport("kernel32.dll",CharSet=CharSet.Ansi,ExactSpelling=true)]
 static extern IntPtr GetProcAddress(IntPtr handle,string name);
 [UnmanagedFunctionPointer(CallingConvention.Cdecl,CharSet=CharSet.Unicode)]
 delegate int Speak(string s,[Out] StringBuilder buffer,int capacity,uint seed,int health,int mood,int dune);
 static Speak core;
 public static void Load(string directory){
  var module=LoadLibraryW(Path.Combine(directory,"SpeakInCharacterCore.bin"));
  if(module==IntPtr.Zero)throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
  var addr=GetProcAddress(module,"Speak");
  if(addr==IntPtr.Zero)throw new MissingMethodException("Speak");
  core=(Speak)Marshal.GetDelegateForFunctionPointer(addr,typeof(Speak));
 }
 static readonly Regex Han=new Regex(@"[\u4e00-\u9fff]+");
 static readonly Regex Styled=new Regex(@"[—…]|\.{3}|沙丘|泥嚎|懈谢|[阝卩亻虍氵彳扌忄纟宀冫讠刂灬丷疒犭艹彡亠冖廴丿乚丨丶]");
 static readonly Regex Protected=new Regex(@"(?:[A-Za-z][\w+.-]*://|www\.|[<>]|[\x00-\x1f]|\[[^\]]+\]|@\S+)",RegexOptions.IgnoreCase);
 static readonly string[,] expressions={
  {"你好","嘿，你好","幸会"},{"您好","你好","向您问好"},{"再见","回头见","稍后再会"},
  {"谢谢","谢啦","非常感谢"},{"谢谢你","谢啦","感谢你的帮助"},{"快走","快走啊","尽快离开"},
  {"我饿了","我肚子饿了","我需要食物补给"},{"我渴了","我想喝点东西","我需要补水"},
  {"我想喝水","我想喝点水","我需要补充水分"},{"我好冷","我好冷啊","我感觉很冷"},
  {"好冷","好冷啊","很冷"},{"好痛","好痛啊","很疼"},{"小心","小心点","保持警惕"},
  {"我受伤了","我受伤了","我负伤了"},{"帮帮我","帮我一下","请协助我"},
  {"我不知道","我也不清楚","我不清楚"},{"等一下","等一下啊","请稍等"},
  {"我需要帮助","帮帮我","我需要协助"},{"我没事","我没事儿","我没有大碍"},
  {"走不动了","实在走不动了","无法继续行进"},{"我走不动了","我实在走不动了","我无法继续行进"},
  {"给我一点吃的","给我点吃的","请给我一些食物"},
  {"你能带路吗","你能带个路吗","能否请你带路"},{"这里安全吗","这儿安全吗","这里是否安全"},
  {"救命","救命啊","请求救援"},{"别过来","别过来啊","请勿靠近"},
  {"我先走了","我先走啦","我先行离开"},{"先走了","先走啦","先行离开"},
  {"跟着我","跟紧我","请跟随我"},{"你在哪","你在哪儿","你在什么位置"},
  {"我很累","我累坏了","我感到疲惫"},{"我很害怕","我好怕","我感到恐惧"},
  {"我迷路了","我找不着路了","我迷失了方向"},{"快回来","快回来啊","请尽快返回"}
 };
 static string Phrase(string s,int actor){
  for(int i=0;i<expressions.GetLength(0);i++)
   if(s==expressions[i,0])return expressions[i,actor+1];
  if(actor==0)return Regex.Replace(s,@"^我需要(?=[一二两三四五六七八九十])","我得有").Replace("稍等片刻","等一下").Replace("立刻撤离","赶紧走");
  return s.Replace("帮个忙","请提供协助").Replace("快点撤离","尽快撤离")
   .Replace("不知道","不清楚").Replace("没办法","没有办法")
   .Replace("特别冷","非常冷").Replace("吃的东西","食物").Replace("喝点水","补充水分");
 }
 static string Effect(string s,uint seed,int health,int mood,bool dune){
  if(core==null||s.Length>64)return s;
  var buf=new StringBuilder(512);
  return core(s,buf,512,seed,health,mood,dune?1:0)>0?buf.ToString():s;
 }
 public static string Render(string input,State state,uint seed,bool applyState){
  if(String.IsNullOrWhiteSpace(input)||state.Actor<0||state.Actor>2||input.Length>512||
     Protected.IsMatch(input)||Styled.IsMatch(input)||
     input.TrimStart().StartsWith("/",StringComparison.Ordinal))return input;
  int health=applyState?state.Health??100:100;
  int mood=applyState?state.Tone:0;
  if(!Han.IsMatch(input))return EnglishVoice.Render(input,state.Actor,mood,health,seed);
  bool first=true;
  string output=Han.Replace(input,match=>{
   var s=match.Value;
   if(s.Length>64)return s;
   bool opening=first&&match.Index==0;first=false;
   int tone=opening?mood:0;
   uint key=unchecked(seed+((uint)match.Index*2654435761u));
   if(state.Actor==2){
    string spoken=Effect(s,key,health,tone==2?0:tone,true);
    if(tone==2)spoken+="...";
    return spoken;
   }
   string phrase=Phrase(s,state.Actor);
   if(opening){
    if(tone==3)phrase=(state.Actor==0?"呃...":"唔...")+phrase;
    if(tone==2)phrase+="...";
    if(tone==1)phrase=(state.Actor==0?"嘿！":"哈，")+phrase;
   }
   return health<100&&phrase.Length<=64?Effect(phrase,key,health,0,false):phrase;
  });
  return output.Length>600?input:output;
 }
}
}
