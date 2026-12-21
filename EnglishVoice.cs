using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace HeadSpeech {
internal static partial class EnglishVoice {
 sealed class Rule {
  internal string[] Words,Forms;
  internal bool Whole;
 }
 static readonly Dictionary<string,List<Rule>> rules=new Dictionary<string,List<Rule>>();
 static readonly Dictionary<string,string> syllables=new Dictionary<string,string>();
 static readonly HashSet<string> spoken=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
 static readonly Regex tokens=new Regex(@"""[^""]*""|“[^”]*”|[\p{L}\p{M}\d_]+(?:['’\-][\p{L}\p{M}\d_]+)*");
 static readonly Regex blocked=new Regex(@"[a-zA-Z]\.[a-zA-Z]|[\w]+[/\\][\w]+|[{}|\x60]|(?:^|\s)[!#]\w|(?i:\b(?:du-ne|fri-end|he-llo|hell-o|wa-ter|ne-ed|foo-d|tha-nks|co-ld|ti-red)\b)");
 static readonly Regex letters=new Regex(@"^[A-Za-z]+(?:['’][A-Za-z]+)?$");
 static readonly Regex beginning=new Regex(@"[.!?;,:，。！？；：]\s*$");
 static readonly Regex ending=new Regex(@"^\s*(?:$|[.!?;,:，。！？；：])");
 static readonly Regex sentence=new Regex(@"[.!?。！？]\s*$");
 static readonly Regex stutter=new Regex(@"(?i)\b([a-z])-\1");
 static EnglishVoice(){
  Define();
  foreach(string s in ("fri-end fri-ends wa-ter ple-ase co-ld hu-rt wa-it he-lp foo-d ne-ed wa-nt " +
   "sle-ep na-p ha-ppy sca-red ti-red hu-ngry thi-rsty st-rong so-rry go-od ta-ke " +
   "pa-in ble-ed ble-eding he-al ba-ndage ba-ndages me-dicine wo-und wo-unds infe-cted " +
   "bre-athe si-ck ha-nd he-ad le-g ar-m ca-rry he-avy li-ght ba-g pa-ck fu-ll " +
   "wa-rm ho-t fre-ezing re-st sa-fe dan-ger da-ngerous ca-reful qui-et lou-d " +
   "he-ar so-und ex-plosion no-ise vo-ice se-e wa-tch lo-ok fi-nd fo-und lo-st " +
   "do-or ga-te ca-ve la-ke sh-elter ex-it en-trance ro-ad pa-th bri-dge la-b " +
   "ro-pe to-ol li-ghts fla-shlight kni-fe dri-ll ba-ttery bo-ttle bo-ttles " +
   "op-en clo-se sta-y fo-llow ru-n wa-lk me-et mo-ve sto-p lea-ve co-me " +
   "spe-ak talk-ing li-sten ca-ll co-ugh si-lent scr-eam wa-ke clo-thes gl-ass br-oken " +
   "win-dow wall-s ca-mp fi-re da-rk co-rpse sno-w we-ather sta-irs su-rface bu-ilding " +
   "si-gnal ra-dio ge-nerator pow-er ca-ble wi-re swi-tch fue-l ge-ar ta-nk ma-sk " +
   "in-ventory su-pplies spl-int med-kit cle-an blo-od bru-ise sta-rving dra-gging " +
   "thi-nk hope-less di-zzy he-lmet shi-vering ba-ckpack dri-nk ea-t pa-ckage " +
   "scra-p ca-rgo po-d an-imal mo-nster cre-ature scra-tch ru-nning ra-tion ra-tions " +
   "hun-ger re-scuer res-cue di-stance roo-m da-mage wa-rning gu-n we-apon " +
   "tea-m tra-de tra-der gi-ve thi-ng thi-ngs ha-ve kn-ow rea-dy fa-st").Split(' '))
   syllables.Add(s.Replace("-",""),s);
  foreach(var list in rules.Values)
   list.Sort((a,b)=>a.Words.Length!=b.Words.Length?b.Words.Length.CompareTo(a.Words.Length):b.Whole.CompareTo(a.Whole));
 }
 static void Clause(string key,string a,string b,string d){Register(key,a,b,d,true);}
 static void Add(string key,string a,string b,string d){Register(key,a,b,d,false);}
 static void Status(string names,string casual,string formal,string dune){
  foreach(var name in names.Split('|'))
   Add("i'm "+name+"|i am "+name,"I'm "+casual,"I am "+formal,"Dune... "+dune);
 }
 static void Register(string key,string a,string b,string d,bool whole){
  foreach(Match marked in Regex.Matches(d,@"[a-zA-Z]+-[a-zA-Z]+"))spoken.Add(marked.Value);
  foreach(string name in key.Split('|')){
   string[] words=name.Split(' ');
   List<Rule> list;
   if(!rules.TryGetValue(words[0],out list))rules.Add(words[0],list=new List<Rule>());
   list.Add(new Rule{Words=words,Forms=new[]{a,b,d},Whole=whole});
  }
 }
 static string Case(string s,bool upper){
  return upper&&s.Length!=0?Char.ToUpperInvariant(s[0])+s.Substring(1):s;
 }
 static uint Mix(uint n){
  unchecked{n^=n>>16;n*=0x7feb352du;n^=n>>15;n*=0x846ca68bu;return n^(n>>16);}
 }
 static string Noise(int health,uint seed){
  const string bits="#%*~^+=:;_";
  uint k=Mix(seed+(uint)health);
  var b=new StringBuilder();
  int count=health<10?5:health<20?3:2;
  for(int i=0;i<count;i++){
   k=Mix(k+1);
   b.Append(bits[(int)(k%bits.Length)]);
  }
  if(health>=20)b.Append("...").Append(bits[(int)(Mix(k)%bits.Length)]);
  return b.ToString();
 }
 static string StyledLine(string input,int actor,uint seed,bool compact){
  var words=tokens.Matches(input);
  string[] keys=new string[words.Count];
  for(int n=0;n<words.Count;n++){
   string word=words[n].Value;
   keys[n]=letters.IsMatch(word)?word.Replace('’','\'').ToLowerInvariant():"";
  }
  int at=0,breaks=0;
  var output=new StringBuilder();
  for(int i=0;i<words.Count;i++){
   Match word=words[i];
   string key=keys[i], value=word.Value;
   string gap=input.Substring(at,word.Index-at);
   output.Append(gap);
   int end=word.Index+word.Length;
   bool start=i==0||sentence.IsMatch(gap);
   bool clause=i==0||beginning.IsMatch(gap);
   bool matched=false;
   List<Rule> candidates;
   if(rules.TryGetValue(key,out candidates)){
    foreach(var rule in candidates){
     int last=i+rule.Words.Length-1;
     if(last>=words.Count||rule.Whole&&!clause)continue;
     bool valid=true;
     for(int j=i+1;j<=last;j++){
      if(keys[j]!=rule.Words[j-i]||words[j].Index!=words[j-1].Index+words[j-1].Length+1||input[words[j].Index-1]!=' '){valid=false;break;}
     }
     if(!valid)continue;
     int stop=words[last].Index+words[last].Length;
     if(rule.Whole&&!ending.IsMatch(input.Substring(stop)))continue;
     string form=rule.Forms[actor];
     if(form=="")form=input.Substring(word.Index,stop-word.Index);
     if(form.IndexOf('|')>=0){
      var variants=form.Split('|');
      form=variants[(seed+(uint)i)%variants.Length];
     }
     if(compact&&form.Length>stop-word.Index)continue;
     if(!start&&rule.Whole&&form.Length>1&&form[0]!='I'&&!form.StartsWith("Dune",StringComparison.Ordinal))
      form=Char.ToLowerInvariant(form[0])+form.Substring(1);
     value=Case(form,start);
     end=stop;i=last;matched=true;
     if(value.Contains("-")||value.Contains("..."))breaks++;
     break;
    }
   }
   if(actor==2&&!matched&&!compact&&(start||!Char.IsUpper(word.Value[0]))&&breaks<2+words.Count/5){
    string sound;
    if(syllables.TryGetValue(key,out sound)){
     value=Case(sound,Char.IsUpper(word.Value[0]));breaks++;
    }
   }
   output.Append(value);at=end;
  }
  output.Append(input,at,input.Length-at);
  return output.ToString();
 }
 internal static string Render(string input,int actor,int mood,int health,uint seed){
  if(!Regex.IsMatch(input,"[a-zA-Z]")||blocked.IsMatch(input)||stutter.IsMatch(input))return input;

  // Received chat may already have been processed by a player's send option.
  foreach(Match w in tokens.Matches(input)){
   if(w.Value.IndexOf('-')<0)continue;
   if(spoken.Contains(w.Value))return input;
   string styled;
   if(syllables.TryGetValue(w.Value.Replace("-","").ToLowerInvariant(),out styled)&&
      String.Equals(w.Value,styled,StringComparison.OrdinalIgnoreCase))return input;
  }
  if(health<=50)return Noise(health,seed);
  string text=StyledLine(input,actor,seed,false);
  if(health<80)text=Regex.Replace(text,@"^[A-Za-z]","$&-$&");
  if(mood==1&&!Regex.IsMatch(text,@"^(Hey|Ha-ha|Ah)! "))text=(actor==2?"Ha-ha! ":actor==1?"Ah! ":text.StartsWith("Hey")?"Ah! ":"Hey! ")+text;
  if(mood==2||mood==3)text=(mood==3?"Uh... ":"... ")+text;
  if(text.Length>150&&input.Length<=150)text=StyledLine(input,actor,seed,true);
  return text.Length>600?input:text;
 }
}
}