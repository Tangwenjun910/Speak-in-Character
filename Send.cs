using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using BepInEx.Configuration;
using HarmonyLib;
using Together;
using UnityEngine;

namespace HeadSpeech {
public sealed partial class Plugin {
 ConfigEntry<bool> roleSend;
 bool sendReady;
 Draft draft;
 Body author;
 int actorId;
 uint draftSeed=unchecked((uint)Environment.TickCount);
 int condition;
 Rect field;
 int painted=-1;
 GUIStyle previewStyle;
 MethodInfo expand;
 Font chatFont;
 int chatSize;
 void InstallSend(ConfigFile Config){
  roleSend=Config.Bind("Send","CharacterStyle",false,"Convert outgoing typed chat into the local character's voice. Other players receive the converted text.");
  try{
   expand=AccessTools.Method(typeof(Chat).Assembly.GetType("Together.ItemChat"),"Expand",new Type[]{typeof(string)});
   if(expand==null)throw new MissingMethodException("Together.ItemChat.Expand");
   patches.Patch(AccessTools.Method(typeof(Chat),"_GUI_DrawChat"),
    postfix:new HarmonyMethod(typeof(Plugin),"Preview"),
    transpiler:new HarmonyMethod(typeof(Plugin),"EditChat"));
   sendReady=true;
  }catch(Exception e){Logger.LogError("Outgoing chat unchanged: "+e);}
 }
 // Replace the UI's single input and submit calls. Do not touch the network writer,
 // server, command dispatcher, announcements or other plugins' messages.
 public static IEnumerable<CodeInstruction> EditChat(IEnumerable<CodeInstruction> instructions){
  var input=AccessTools.Method(typeof(GUI),"TextField",new[]{typeof(Rect),typeof(string)});
  var submit=AccessTools.Method(typeof(Chat),"OnEnteredUserMessage",Type.EmptyTypes);
  var current=AccessTools.Field(typeof(Chat),"CHAT_current_input");
  var preview=AccessTools.Field(typeof(Chat),"_DEV_ENABLE_PREVIEW");
  int fields=0,submits=0,previews=0;
  foreach(var i in instructions){
   if(i.opcode==OpCodes.Ldsfld&&Equals(i.operand,preview)){
    previews++;
    yield return i;
    yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Plugin),"AllowOriginalPreview"));
    continue;
   }
   if(i.opcode==OpCodes.Call&&Equals(i.operand,input)){
    fields++;i.operand=AccessTools.Method(typeof(Plugin),"Field");
   }else if(i.opcode==OpCodes.Call&&Equals(i.operand,submit)){
    submits++;i.opcode=OpCodes.Ldsfld;i.operand=current;
    yield return i;
    yield return new CodeInstruction(OpCodes.Call,AccessTools.Method(typeof(Plugin),"Submit"));
    continue;
   }
   yield return i;
  }
  if(fields!=1||submits!=1||previews!=1||current==null)throw new InvalidOperationException("Unexpected Together text input layout");
 }
 void ResetDraft(){draft=null;author=null;painted=-1;}
 public static bool AllowOriginalPreview(bool enabled){
  return enabled&&(instance==null||!instance.sendReady||!instance.roleSend.Value);
 }
 Draft Prepare(string raw,bool submitting=false){
  var player=ScavPlayer.LocalPlayer;
  Body b=player?player.body:null;
  int actor=b?b.charType:-1;
  bool eligible=b&&actor>=0&&actor<actors.Length&&actors[actor].Value&&player.IsAlive();
  var state=new State{Actor=actor};
  if(eligible&&states.Value){
   state.Health=b.brainHealth<=50?Mathf.Clamp(Mathf.FloorToInt(b.brainHealth),0,49):Mathf.Clamp(Mathf.RoundToInt(b.brainHealth),50,100);
   state.Mood=b.totalHappiness;state.Pain=b.averagePain;state.Trauma=b.traumaAmount;
  }
  int key=!eligible?-1:(state.Health??100)*4+state.Tone;
  bool same=draft!=null&&author==b&&actor==actorId&&draft.Raw==raw;
  if(same&&(key==condition||(submitting&&eligible&&condition>=0)))return draft;
  condition=key;
  if(!same)draftSeed=unchecked(draftSeed+1);
  author=b;actorId=actor;
  draft=null;
  if(!eligible)
   return draft=new Draft(raw,raw,"原文");
  if(expand==null||(string)expand.Invoke(null,new object[]{raw})!=raw)
   return draft=new Draft(raw,raw,"物品链接，发原文");
  return draft=Draft.Make(raw,body=>Voice.Render(body,state,unchecked(draftSeed*2654435761u),states.Value));
 }
 public static string Field(Rect bounds,string value){
  string raw=GUI.TextField(bounds,value);
  if(instance==null||!instance.roleSend.Value)return raw;
  try{
   if(String.IsNullOrWhiteSpace(raw)){instance.ResetDraft();return raw;}
   if(Event.current.type==EventType.Repaint&&GUI.GetNameOfFocusedControl()=="ChatField"){
    instance.Prepare(raw);
    instance.chatFont=GUI.skin.textField.font;
    instance.chatSize=GUI.skin.textField.fontSize;
    instance.field=bounds;instance.painted=Time.frameCount;
   }
  }catch(Exception){instance.ResetDraft();}
  return raw;
 }
 public static void Submit(string raw){
  string text=raw;
  try{
   if(instance!=null&&instance.roleSend.Value&&!String.IsNullOrWhiteSpace(raw))
    text=instance.Prepare(raw,true).Text;
  }catch(Exception){text=raw;}
  finally{if(instance!=null)instance.ResetDraft();}
  // Public overload restores the same validation, target parsing and history as Enter.
  Chat.OnEnteredUserMessage(text);
 }
 public static void Preview(){
  if(instance==null||!instance.roleSend.Value||!Chat.CHAT_textbox_input_focused||
     instance.painted!=Time.frameCount||instance.draft==null||Event.current.type!=EventType.Repaint)return;
  try{instance.DrawPreview();}
  catch(Exception e){
   instance.ResetDraft();
   instance.roleSend.Value=false;
   instance.Logger.LogWarning("Outgoing conversion disabled after preview error: "+e.GetType().Name);
  }
 }
 void DrawPreview(){
  if(previewStyle==null){
   previewStyle=new GUIStyle(GUI.skin.label){richText=false,wordWrap=true,alignment=TextAnchor.MiddleLeft,
    padding=new RectOffset(8,8,4,4)};
   previewStyle.normal.textColor=Color.white;
  }
  previewStyle.font=chatFont;
  previewStyle.fontSize=Mathf.Clamp(chatSize,14,24);
  var content=new GUIContent(SpeechOptions.Hint(draft.Hint)+"  ·  "+draft.Text);
  float width=Mathf.Min(Screen.width-8,Mathf.Max(320,field.width));
  float height=previewStyle.CalcHeight(content,width)+4;
  float top=field.yMax+4;
  float left=Mathf.Clamp(field.x,4,Screen.width-width-4);
  if(top+height>Screen.height-4){
   float rightSpace=Screen.width-field.xMax-16,leftSpace=field.x-16;
   if(Mathf.Max(rightSpace,leftSpace)<180)return;
   width=Mathf.Min(width,Mathf.Max(rightSpace,leftSpace));
   left=rightSpace>=leftSpace?field.xMax+12:field.x-width-12;
   height=previewStyle.CalcHeight(content,width)+4;
   if(height>Screen.height-8)return;
   top=Mathf.Clamp(field.yMax-height,4,Screen.height-height-4);
  }
  Rect rect=new Rect(left,top,width,height);
  Color old=GUI.color;
  try{
   GUI.color=new Color(.04f,.08f,.11f,.95f);
   GUI.DrawTexture(rect,Texture2D.whiteTexture);
   GUI.color=draft.Raw==draft.Text?Color.white:new Color(.61f,1f,.89f);
   GUI.Label(rect,content,previewStyle);
  }finally{GUI.color=old;}
 }
}
}
