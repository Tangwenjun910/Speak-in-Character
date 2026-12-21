using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using System.IO;
using BepInEx;
using BepInEx.Configuration;
using HarmonyLib;
using Together;
using UnityEngine;
using System.Runtime.CompilerServices;
using ChatLine=Together.Chat.ChatMsgContainer;

namespace HeadSpeech {
public sealed partial class Plugin : IDisposable {
 const string Id="local.cu.headspeech";
 public static bool Disabled(){return Together.Plugin.FORCE_DISABLE_MP_MOD;}
 static Plugin instance;
 Harmony patches;
 ConfigEntry<bool> active,convert,states;
 ConfigEntry<bool> roleChat;
 sealed class Reading {
  public string Original,Spoken;
 }
 static readonly ConditionalWeakTable<ChatLine,Reading> history=new ConditionalWeakTable<ChatLine,Reading>();
 static readonly FieldInfo itemLinks=AccessTools.Field(typeof(ChatLine),"links");
 ConfigEntry<bool>[] actors;
 bool warned;
 uint sequence;
 BepInEx.Logging.ManualLogSource Logger;
 public void Init(ConfigFile Config,BepInEx.Logging.ManualLogSource logger,string location){
  Logger=logger;
  roleChat=Config.Bind("Chat","CharacterStyle",false,"Show received player messages in character in this client's chat history.");
  active=Config.Bind("Display","Enabled",true,"Player speech over heads. False restores Together rendering.");
  convert=Config.Bind("Voice","Convert",true,"Use character phrasing for local native speech.");
  states=Config.Bind("Voice","BodyEffects",true,"Apply the speaker's current condition.");
  actors=new ConfigEntry<bool>[3];
  for(int i=0;i<3;i++)actors[i]=Config.Bind("Voice","Actor"+i,true,"Convert this character's speech.");
  if(Application.isBatchMode)return;
  try{Voice.Load(Path.GetDirectoryName(location));}
  catch(Exception e){Logger.LogWarning("Voice core unavailable: "+e.GetType().Name);}
  instance=this;
  patches=new Harmony(Id);
  if(Config.Bind("Host","KeepFragments",true,"Keep fragmented speech when Together masks low brain health chat on this host.").Value){
   try{
    patches.Patch(ServerFilter(),transpiler:new HarmonyMethod(typeof(Plugin),"EditFilter"));
    Logger.LogInfo("Host fragmented chat filter ready.");
   }catch(Exception e){Logger.LogWarning("Together host filter unchanged: "+e);}
  }
  InstallSend(Config);
  roleSend.SettingChanged+=(sender,args)=>ResetDraft();
  try{SpeechOptions.Install(patches,roleSend,roleChat);}
  catch(Exception e){Logger.LogError("Settings integration failed: "+e);}
  try{
   var target=AccessTools.Method(typeof(Chat),"Client_ChatMessageReceive");
   patches.Patch(target,transpiler:new HarmonyMethod(typeof(Plugin),"ReplaceDisplay"));
   Logger.LogInfo("Attached native Talker speech. Original chat log and network delivery preserved.");
  }catch(Exception e){Logger.LogError("Together chat integration unavailable: "+e);}
  try{
   foreach(string name in new[]{"MeasureChatLine","_GUI_ChatDrawMessage"})
    patches.Patch(AccessTools.Method(typeof(Chat),name),transpiler:new HarmonyMethod(typeof(Plugin),"ReadChat"));
   Logger.LogInfo("Local chat style switch ready.");
  }catch(Exception e){Logger.LogError("Chat style switch unavailable: "+e);}
 }
 public void Update(){
  if(!Application.isFocused||!Net.IsRunning){ResetDraft();return;}
  if(!Chat.CHAT_textbox_input_focused&&draft!=null)ResetDraft();
 }
 // Only substitute the message read for layout and drawing. Do not mutate msg.
 public static IEnumerable<CodeInstruction> ReadChat(IEnumerable<CodeInstruction> instructions){
  var field=AccessTools.Field(typeof(ChatLine),"msg");
  var get=AccessTools.Method(typeof(Plugin),"VisibleText");
  int count=0;
  foreach(var i in instructions){
   if(i.opcode==OpCodes.Ldfld&&Equals(i.operand,field)){
    i.opcode=OpCodes.Call;i.operand=get;count++;
   }
   yield return i;
  }
  if(count==0)throw new InvalidOperationException("Unknown Together chat text layout");
 }
 public static string VisibleText(ChatLine line){
  return SelectText(line,instance!=null&&instance.roleChat.Value);
 }
 internal static string SelectText(ChatLine line,bool role){
  Reading cached;
  return role&&history.TryGetValue(line,out cached)&&cached.Original==line.msg?cached.Spoken:line.msg;
 }
 internal static void Store(ChatLine line,string spoken){
  if(!String.IsNullOrEmpty(spoken)&&spoken!=line.msg)
   history.Add(line,new Reading{Original=line.msg,Spoken=spoken});
 }
 public static void Remember(ChatLine line){
  try{
   if(instance==null||!line.plr||!line.plr.body||line.lineOnly||line.rich||String.IsNullOrEmpty(line.msg))return;
   if(itemLinks!=null&&itemLinks.GetValue(line)!=null)return;
   Body body=line.plr.body;
   int actor=body.charType;
   if(actor<0||actor>2||!instance.actors[actor].Value)return;
   Store(line,instance.Phrasing(body,line.msg,instance.sequence));
  }catch(Exception e){
   if(instance!=null&&!instance.warned){instance.warned=true;instance.Logger.LogWarning("Original chat retained: "+e.GetType().Name);}
  }
 }
 string Phrasing(Body b,string message,uint id){
  var s=new State{Actor=b.charType};
  if(states.Value){s.Mood=b.totalHappiness;s.Pain=b.averagePain;s.Trauma=b.traumaAmount;}
  return Voice.Render(message,s,unchecked(id*2654435761u),states.Value);
 }
 // Keep the original stack signature. No interception of commands, send, server,
 // localization, announcements or the game's autonomous Talker.Talk calls.
 public static IEnumerable<CodeInstruction> ReplaceDisplay(IEnumerable<CodeInstruction> instructions){
  var from=AccessTools.Method(typeof(Talker_Talk_MultiplayerPatch),"ForceNoSpeechImpairment",
   new Type[]{typeof(Talker),typeof(string),typeof(bool)});
  var to=AccessTools.Method(typeof(Plugin),"Display");
  var list=new List<CodeInstruction>(instructions);
  var calls=list.FindAll(i=>i.opcode==OpCodes.Call&&Equals(i.operand,from));
  if(from==null||to==null||calls.Count!=1)throw new InvalidOperationException("Unexpected Together chat layout");
  calls[0].operand=to;
  int pos=list.FindIndex(i=>i.opcode==OpCodes.Newobj&&i.operand is ConstructorInfo&&
    ((ConstructorInfo)i.operand).DeclaringType==typeof(ChatLine)&&
    ((ConstructorInfo)i.operand).GetParameters()[0].ParameterType==typeof(ScavPlayer).MakeByRefType());
  if(pos>=0){
   list.Insert(pos+1,new CodeInstruction(OpCodes.Dup));
   list.Insert(pos+2,new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Plugin),"Remember")));
  }
  return list;
 }
 public static void Display(Talker speaker,string message,bool reset){
  if(!speaker||!speaker.text)return;
  try{
   if(instance!=null&&instance.active.Value&&instance.Say(speaker,message,reset))return;
  }catch(Exception e){
   if(instance!=null&&!instance.warned){
    instance.warned=true;
    instance.Logger.LogWarning("Falling back to Together speech: "+e.GetType().Name);
   }
  }
  Talker_Talk_MultiplayerPatch.ForceNoSpeechImpairment(speaker,message,reset);
 }
 bool Say(Talker speaker,string message,bool reset){
  Body b=speaker.body;
  if(!b||String.IsNullOrWhiteSpace(message)||message.IndexOf('<')>=0)return false;
  int actor=b.charType;
  if(actor<0||actor>=actors.Length||!actors[actor].Value)return false;
  bool effects=states.Value;
  string text=convert.Value?Phrasing(b,message,++sequence):message;
  bool hasHead=b.limbs!=null&&b.limbs.Length>0&&b.limbs[0];
  bool alreadyDistorted=effects&&hasHead&&Multiplayer.rules.SpeechImpairedChat&&
   b.conscious&&b.brainHealth>50&&!b.mindWipe&&b.totalHappiness>=-75&&b.traumaAmount<=80&&
   (speaker.brainDamaged||speaker.impairedSpeech||(b.inWater&&!b.hasScubaGear));
  if(!effects||!hasHead||alreadyDistorted){
   Talker_Talk_MultiplayerPatch.ForceNoSpeechImpairment(speaker,text,reset);
   return true;
  }
  // Together.Force wraps the real Talker.Talk and tells its multiplayer
  // postfix not to send another network message. Never call Talk directly.
  try{
   Talker_Talk_MultiplayerPatch.Force(speaker,new List<string>{text},null,false,reset);
  }catch{
   // In 5.5.9 Force clears the global flag only on normal return.
   var flag=AccessTools.Field(typeof(Talker_Talk_MultiplayerPatch),"force_run");
   if(flag!=null)flag.SetValue(null,false);
   throw;
  }
  return true;
 }
 public static MethodInfo ServerFilter(){
  foreach(var nested in typeof(Chat).GetNestedTypes(BindingFlags.NonPublic|BindingFlags.Public))
   foreach(var method in nested.GetMethods(BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic))
    if(method.Name.StartsWith("<Server_PlayerChatMessageSend>b__",StringComparison.Ordinal)&&
       method.ReturnType==typeof(string)&&method.GetParameters().Length==1&&
       method.GetParameters()[0].ParameterType==typeof(string))return method;
  throw new MissingMethodException("Together server speech filter");
 }
 public static IEnumerable<CodeInstruction> EditFilter(IEnumerable<CodeInstruction> instructions){
  var original=AccessTools.Method(typeof(Talker_Talk_MultiplayerPatch),"DistortString",new[]{typeof(Talker),typeof(string).MakeByRefType()});
  int count=0;
  foreach(var i in instructions){
   if(i.opcode==OpCodes.Call&&Equals(i.operand,original)){
    i.operand=AccessTools.Method(typeof(Plugin),"FilterSpeech");count++;
   }
   yield return i;
  }
  if(count!=1)throw new InvalidOperationException("Unexpected server speech filter");
 }
 public static string FilterSpeech(Talker speaker,ref string raw){
  string before=raw;
  string result=Talker_Talk_MultiplayerPatch.DistortString(speaker,ref raw);
  if(!speaker||!speaker.body||!speaker.body.conscious||speaker.body.mindWipe)return result;
  return Draft.RestoreFragments(before,result,speaker.body.brainHealth);
 }
 public void Dispose(){
  if(instance==this)instance=null;
  if(patches!=null)patches.UnpatchSelf();
 }
}
}
