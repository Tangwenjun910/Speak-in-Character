using System;
using System.Collections.Generic;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;

namespace HeadSpeech {
public static class SpeechOptions {
 static ConfigEntry<bool> speech,history;
 static readonly Dictionary<string,string> labels=new Dictionary<string,string>{
  {"gamesetHeadSpeechSolo","说话使用角色口吻"},
  {"gamesetHeadSpeechSolodsc","开启后，根据角色和心情改写输入的台词。关闭后使用原文。"},
  {"gamesetHeadSpeechSend","发送使用角色口吻"},
  {"gamesetHeadSpeechSenddsc","开启后，其他玩家也会收到改写后的文字。关闭后发送原文。"},
  {"gamesetHeadSpeechHistory","聊天记录使用角色口吻"},
  {"gamesetHeadSpeechHistorydsc","只改变本机聊天记录的显示，不影响发给其他玩家的内容。"}
 };
 public static bool Chinese {get{return (Locale.currentLangName??"").StartsWith("zh",StringComparison.OrdinalIgnoreCase);}}
 static readonly Dictionary<string,string> english=new Dictionary<string,string>{
  {"gamesetHeadSpeechSolo","Speak in character"},
  {"gamesetHeadSpeechSolodsc","Adapt your lines to your character and mood. Turn off to speak as typed."},
  {"gamesetHeadSpeechSend","Send messages in character"},
  {"gamesetHeadSpeechSenddsc","Other players receive the rewritten message. Turn off to send what you typed."},
  {"gamesetHeadSpeechHistory","Show chat history in character"},
  {"gamesetHeadSpeechHistorydsc","Only changes how chat looks on your screen. Does not change outgoing messages."},
  {"角色发送","In character"},{"原文","Original"},{"命令","Command"},{"私聊命令","Whisper"},
  {"物品链接，发原文","Item link · sending original"},{"原文超长","Long message · sending original"},
  {"转换超长，发原文","Rewrite too long · sending original"}
 };
 public static string Hint(string hint){
  string result;
  return !Chinese&&english.TryGetValue(hint,out result)?result:hint;
 }
 public static void Install(Harmony h,ConfigEntry<bool> voice,ConfigEntry<bool> chat){
  speech=voice;history=chat;
  h.Patch(AccessTools.Method(typeof(SettingsMenu),"SelectTab",new[]{typeof(Setting.SettingCategory)}),
    transpiler:new HarmonyMethod(typeof(SpeechOptions),"Edit"));
 }
 public static IEnumerable<CodeInstruction> Edit(IEnumerable<CodeInstruction> code){
  int lists=0,texts=0;
  var list=AccessTools.Method(typeof(Settings),"GetAllSettings");
  var translate=AccessTools.Method(typeof(Locale),"GetOther",new[]{typeof(string)});
  foreach(var i in code){
   if(i.opcode==OpCodes.Call&&Equals(i.operand,list)){
    lists++;i.operand=AccessTools.Method(typeof(SpeechOptions),"Rows");
   }else if(i.opcode==OpCodes.Call&&Equals(i.operand,translate)){
    texts++;i.operand=AccessTools.Method(typeof(SpeechOptions),"Label");
   }
   yield return i;
  }
  if(lists!=1||texts<3)throw new InvalidOperationException("Unexpected settings menu");
 }
 public static string Label(string key){
  string text;
  return key!=null&&(Chinese?labels:english).TryGetValue(key,out text)?text:Locale.GetOther(key);
 }
 public static SettingBool Option(string id,bool value,Action<bool> save){
  var row=new SettingBool{name=id,category=Setting.SettingCategory.Game,value=value};
  row.apply=()=>save(row.value);
  return row;
 }
 public static List<Setting> Rows(){
  var rows=new List<Setting>(Settings.GetAllSettings());
  rows.Add(Option(history==null?"HeadSpeechSolo":"HeadSpeechSend",speech.Value,v=>speech.Value=v));
  if(history!=null)rows.Add(Option("HeadSpeechHistory",history.Value,v=>history.Value=v));
  return rows;
 }
}
}
