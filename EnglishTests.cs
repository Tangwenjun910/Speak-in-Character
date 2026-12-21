using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HeadSpeech;
partial class Checks {
 static void EnglishRegression(){
  var catalog=(System.Collections.IDictionary)typeof(EnglishVoice).GetField("rules",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).GetValue(null);
  var words=new HashSet<string>();
  foreach(System.Collections.IList group in catalog.Values)foreach(object rule in group){
   var parts=(string[])rule.GetType().GetField("Words",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic).GetValue(rule);
   words.Add(String.Join(" ",parts));
  }
  int total=0,twice=0;
  foreach(var raw in words)for(int i=0;i<3;i++){
   var state=new State{Actor=i};
   var line=Voice.Render(raw,state,42,true);
   if(String.IsNullOrWhiteSpace(line)||line.Contains("|")||line[0]=='/'||line.Length>150)throw new Exception("invalid: "+raw);
   if(line!=raw&&Voice.Render(line,state,73,true)!=line){
    twice++;
    if(twice<15)Console.WriteLine("Repeated: "+raw+" => "+line+" => "+Voice.Render(line,state,73,true));
   }
   total++;
  }
  if(twice!=0)throw new Exception("Second pass changes: "+twice);
  Console.WriteLine("{0} distinct English triggers, {1} nonempty character outputs.",words.Count,total);
  var dune=new State{Actor=2};
  Func<string,string> speak=x=>Voice.Render(x,dune,42,true);
  var variants=new HashSet<string>();
  for(uint i=1;i<=12;i++)variants.Add(Voice.Render("Hello",dune,i,true));
  Check(variants.Count>=3);
  Check(speak("I’m not hungry.")=="Dune not hu-ngry.");
  Check(speak("Dune, where's the exit?")=="Dune, where... ex-it?");
  Check(speak("Do not open the door!").StartsWith("Don't "));
  Check(speak("I said \"follow me\" to Alex.").Contains("\"follow me\""));
  Check(speak("I need 2 water bottles.").Contains("2 "));
  Check(speak("I'm all ears.")=="Dune... li-sten.");
  Check(speak("I'm bleeding heavily!")=="Dune... ble-ed a lot!");
  Check(speak("Where's the exit?")=="Where... ex-it?");
  Check(speak("I'm thirsty!")=="Dune... thi-rsty!");
  Check(Voice.Render("Can you help me carry this?",new State{Actor=1},0,true)=="Could you help me carry this?");
  Check(Voice.Render("I need to rest.",new State{Actor=1},0,true)=="I need to rest.");
  foreach(string raw in new[]{"B-12","-15.5","help@example.net","<color=red>Help</color>","/whisper Fred Hello","https://example.com","[Water]","A12_B34","10.0.0.1:5000"})Check(speak(raw)==raw);
  foreach(var route in new[]{"/whisper Alex ","/team ","/w Sam ","/t "})Check(Draft.Make(route+"Hello",speak).Text==route+speak("Hello"));
  string longLine="I need water, "+new string('x',124)+" on the left";
  Check(longLine.Length==150&&speak(longLine).Length<=150&&speak(longLine).EndsWith("on the left"));
  for(int h=0;h<=50;h++){
   var state=new State{Actor=2,Health=h};
   string output=Voice.Render("Help me",state,42,true);
   string masked=Regex.Replace(output,@"[^\s?!.-]","_");
   Check(output==Draft.RestoreFragments(output,masked,h));
   Check(Voice.Render("Help me",state,42,false)==speak("Help me"));
  }
  foreach(int i in new[]{0,1,2}){
   string calm=Voice.Render("Help me",new State{Actor=i},1,true);
   foreach(var state in new[]{new State{Actor=i,Mood=55},new State{Actor=i,Mood=-45},new State{Actor=i,Pain=90},new State{Actor=i,Health=60}})
    Check(Voice.Render("Help me",state,1,true)!=calm);
  }
  string[] cases={
   "Hello, give me some food.", "Dune, where's the exit?", "Can you help me carry 2 bottles of water?",
   "I'm not hungry, but I need to rest.", "I can't walk anymore.", "Don't help me, help Alex!",
   "Walk along the lake and we should meet up, but don't step on the dark ice on the right.",
   "Did you hear the explosion?", "Is it safe here?", "How far are we from the entrance?",
   "If I’m hurt, don't go back without me.", "No, I don't need help.", "Can we trade?",
   "I have 3 bandages, but none for Sam.", "I'm freezing and my left arm hurts.", "Don't open the door on the right.",
   "I need a first aid kit ASAP.", "Don't let me down.", "I can't breathe!", "Can you lead the way?",
   "We can't go back. Turn left at B-12.", "The exit is 5.5 m to the right.", "I said \"follow me\" to Alex."
  };
  foreach(var raw in cases){
   var forms=new string[3];
   for(int actor=0;actor<3;actor++){
    State state=new State{Actor=actor};
    var line=forms[actor]=Voice.Render(raw,state,42,true);
    if(line!=Voice.Render(raw,state,42,true)||line.Length>150||String.IsNullOrWhiteSpace(line))throw new Exception("draft: "+raw);
    foreach(Match token in Regex.Matches(raw,@"(?i)\b(?:left|right|without|none|Alex|Sam|B-12|\d+(?:\.\d+)?)\b|[?!]"))
     if(line.IndexOf(token.Value,StringComparison.OrdinalIgnoreCase)<0)throw new Exception("lost: "+token.Value+" in "+line);
    if(Regex.IsMatch(raw,@"\bnot\b|n['’]t\b")&&!Regex.IsMatch(line,@"\bnot\b|n['’]t\b|\bcannot\b"))throw new Exception("negation: "+line);
   }
   Console.WriteLine(String.Join(" | ",forms));
  }
 }
}