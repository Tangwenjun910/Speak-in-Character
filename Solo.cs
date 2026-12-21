using System;
using System.IO;
using BepInEx;
using BepInEx.Bootstrap;
using BepInEx.Configuration;
using HarmonyLib;
using UnityEngine;

namespace HeadSpeech {
[BepInPlugin(Id,"Speak in Character","0.1.0")]
[BepInProcess("CasualtiesUnknown.exe")]
[BepInDependency("CasualtiesMP",BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Solo : BaseUnityPlugin {
 const string Id="local.cu.headspeech";
 IDisposable multiplayer;
 Action tick;
 public static System.Reflection.Assembly Adapter(bool together){
  if(!together)return null;
  using(var source=typeof(Solo).Assembly.GetManifestResourceStream("HeadSpeech.Together")){
   using(var stream=new MemoryStream()){
    source.CopyTo(stream);
    return System.Reflection.Assembly.Load(stream.ToArray());
   }
  }
 }
 const string FieldName="HeadSpeechSoloLine";
 static Solo current;
 Harmony harmony;
 ConfigEntry<KeyCode> open;
 ConfigEntry<bool> role;
 Body author;
 Font font;
 GUIStyle edit,label;
 IMECompositionMode previous;
 string raw="",preview="",last;
 int opened=-1,closed=-1,tone;
 uint seed=unchecked((uint)Environment.TickCount);
 bool typing,focus,wasComposing;
 void Awake(){
  if(Application.isBatchMode){enabled=false;return;}
  if(Chainloader.PluginInfos.ContainsKey("CasualtiesMP")){
   try{
    var type=Adapter(true).GetType("HeadSpeech.Plugin",true);
    if((bool)type.GetMethod("Disabled").Invoke(null,null)){
     Logger.LogInfo("Together disabled; switching to solo speech.");
     StartSolo();
     return;
    }
    multiplayer=(IDisposable)Activator.CreateInstance(type);
    type.GetMethod("Init").Invoke(multiplayer,new object[]{Config,Logger,Info.Location});
    tick=(Action)Delegate.CreateDelegate(typeof(Action),multiplayer,"Update");
    Logger.LogInfo("Speak in Character 0.1.0 Beta - Together mode");
   }catch(Exception e){
    if(multiplayer!=null)multiplayer.Dispose();
    multiplayer=null;enabled=false;Logger.LogError(e);
   }
   return;
  }
  StartSolo();
 }
 void StartSolo(){
  var oldPath=Path.Combine(Paths.ConfigPath,Id+".solo.cfg");
  var old=File.Exists(oldPath)?new ConfigFile(oldPath,false):null;
  open=Config.Bind("Input","Open",old==null?KeyCode.Slash:old.Bind("Input","Open",KeyCode.Slash,"").Value,"Open local speech.");
  role=Config.Bind("Voice","CharacterStyle",old==null||old.Bind("Voice","CharacterStyle",true,"").Value,"Use character phrasing.");
  try{Voice.Load(Path.GetDirectoryName(Info.Location));}
  catch(Exception e){Logger.LogWarning("Voice core unavailable: "+e.Message);}
  harmony=new Harmony(Id);
  try{
   foreach(string method in new[]{"HandleInput","HandleWhileDragging"})
    harmony.Patch(AccessTools.Method(typeof(PlayerCamera),method),prefix:new HarmonyMethod(typeof(Solo),"AllowInput"));
   harmony.Patch(AccessTools.Method(typeof(ConsoleScript),"HandleBinds"),prefix:new HarmonyMethod(typeof(Solo),"AllowInput"));
   current=this;
   role.SettingChanged+=(sender,args)=>last=null;
   try{SpeechOptions.Install(harmony,role,null);}
   catch(Exception e){Logger.LogError("Settings integration failed: "+e);}
   Logger.LogInfo("Speak in Character 0.1.0 Beta - solo mode");
  }catch(Exception e){harmony.UnpatchSelf();enabled=false;Logger.LogError(e);}
 }
 static Body Player(){
  var camera=PlayerCamera.main;
  if(!Application.isFocused||!camera||PauseHandler.paused||(ConsoleScript.instance&&ConsoleScript.instance.active))return null;
  Body b=camera.body;
  return b&&b.alive&&b.talker&&b.talker.text?b:null;
 }
 public static bool AllowInput(){
  if(!current||!current.isActiveAndEnabled)return true;
  if(current.typing||current.closed==Time.frameCount)return false;
  return !Input.GetKeyDown(current.open.Value)||!Player();
 }
 void Update(){
  if(tick!=null){tick();return;}
  if(typing){
   if(!author||Player()!=author){Close();return;}
   return;
  }
  if(!Input.GetKeyDown(open.Value)||closed==Time.frameCount)return;
  author=Player();
  if(!author)return;
  previous=Input.imeCompositionMode;
  Input.imeCompositionMode=IMECompositionMode.On;
  opened=Time.frameCount;typing=focus=true;seed++;
 }
 void Close(){
  if(!typing)return;
  typing=wasComposing=false;closed=Time.frameCount;
  Input.imeCompositionMode=previous;
  raw=preview="";last=null;author=null;
 }
 void OnApplicationFocus(bool active){if(!active)Close();}
 void OnDisable(){Close();}
 void OnDestroy(){
  if(multiplayer!=null)multiplayer.Dispose();
  if(current==this)current=null;
  if(harmony!=null)harmony.UnpatchSelf();
  if(font)Destroy(font);
 }
 void Refresh(){
  var s=new State{Health=100,Actor=author.charType,Mood=author.totalHappiness,Pain=author.averagePain,Trauma=author.traumaAmount};
  int key=s.Actor*4+s.Tone;
  if(last==raw&&tone==key)return;
  last=raw;tone=key;
  preview=role.Value?Voice.Render(raw,s,unchecked(++seed*2654435761u),true):raw;
 }
 void OnGUI(){
  if(!typing||!author||opened==Time.frameCount)return;
  var ev=Event.current;
  bool composing=!string.IsNullOrEmpty(Input.compositionString);
  if(ev.type==EventType.KeyDown&&(ev.keyCode==KeyCode.Return||ev.keyCode==KeyCode.KeypadEnter||ev.keyCode==KeyCode.Escape)){
   bool cancel=ev.keyCode==KeyCode.Escape;
   ev.Use();
   if(composing||wasComposing)return;
   GUI.FocusControl(null);
   var b=author;
   string line=preview;
   Close();
   if(!cancel&&b&&Player()==b&&!string.IsNullOrWhiteSpace(line))
    b.talker.Talk(line,null,false,true);
   return;
  }
  if(ev.type==EventType.Repaint)wasComposing=composing;
  if(edit==null){
   font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},18);
   edit=new GUIStyle(GUI.skin.textField){font=font,fontSize=18,richText=false,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(9,9,3,3)};
   label=new GUIStyle(GUI.skin.label){font=font,fontSize=16,wordWrap=true,richText=false};
   label.normal.textColor=new Color(.65f,1f,.9f);
  }
  float w=Mathf.Min(680,Screen.width-40),x=(Screen.width-w)*.5f;
  float y=Screen.height-68;
  string header=SpeechOptions.Chinese?(role.Value?"角色口吻":"原文")+"    Enter 说话    Esc 取消":
   (role.Value?"In character":"Original")+"    Enter to speak    Esc to cancel";
  string info=header+"\n"+preview;
  float h=Mathf.Clamp(label.CalcHeight(new GUIContent(info),w),52,Mathf.Max(52,y-20));
  Color old=GUI.color;
  GUI.color=new Color(.04f,.07f,.09f,.95f);
  GUI.DrawTexture(new Rect(x-12,y-h-16,w+24,h+64),Texture2D.whiteTexture);
  GUI.color=old;
  GUI.Label(new Rect(x,y-h-6,w,h),info,label);
  GUI.SetNextControlName(FieldName);
  raw=GUI.TextField(new Rect(x,y,w,36),raw,150,edit).Replace("<","＜").Replace(">","＞").Replace("\n","").Replace("\r","");
  if(focus){GUI.FocusControl(FieldName);focus=false;}
  Input.compositionCursorPos=new Vector2(x+10,y+36);
  Refresh();
 }
}
}
