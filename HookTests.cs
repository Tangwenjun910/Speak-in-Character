using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using HarmonyLib;
class Test {
 static void Main(string[] args){
  string root=args[0];
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
   string file=new AssemblyName(e.Name).Name+".dll";
   foreach(var dir in new[]{@"BepInEx\core",@"BepInEx\plugins\Together",@"CasualtiesUnknown_Data\Managed"}){
    var path=Path.Combine(root,dir,file);
    if(File.Exists(path))return Assembly.LoadFrom(path);
   }
   return null;
  };
  TestSite();
 }
 [MethodImpl(MethodImplOptions.NoInlining)]
 static void TestSite(){
  foreach(string language in new[]{"EN","zh-CN","EN"}){
   Locale.currentLangName=language;
   bool chinese=language=="zh-CN";
   if(HeadSpeech.SpeechOptions.Label("gamesetHeadSpeechSolo")!=(chinese?"说话使用角色口吻":"Speak in character")||
      HeadSpeech.SpeechOptions.Hint("角色发送")!=(chinese?"角色发送":"In character"))throw new Exception("language switch failed");
  }
  Console.WriteLine("English and Chinese UI switching OK.");
  var menu=AccessTools.Method(typeof(SettingsMenu),"SelectTab",new[]{typeof(Setting.SettingCategory)});
  var ui=HeadSpeech.SpeechOptions.Edit(PatchProcessor.GetOriginalInstructions(menu,null)).ToArray();
  if(ui.Count(i=>Equals(i.operand,typeof(HeadSpeech.SpeechOptions).GetMethod("Rows")))!=1)
   throw new Exception("settings list hook failed");
  foreach(string id in new[]{"HeadSpeechSolo","HeadSpeechSend","HeadSpeechHistory"}){
   bool saved=false;
   var option=HeadSpeech.SpeechOptions.Option(id,false,v=>saved=v);
   if(option.category!=Setting.SettingCategory.Game||string.IsNullOrEmpty(HeadSpeech.SpeechOptions.Label("gameset"+id))||
     string.IsNullOrEmpty(HeadSpeech.SpeechOptions.Label("gameset"+id+"dsc")))throw new Exception("option missing");
   foreach(bool v in new[]{true,false,true}){
    option.SetValue(v);option.Apply();
    if(saved!=v)throw new Exception("settings callback failed");
   }
  }
  Console.WriteLine("Game settings tab, labels, tooltips and three toggle callbacks OK.");
  var filter=PatchProcessor.GetOriginalInstructions(HeadSpeech.Plugin.ServerFilter(),null);
  if(HeadSpeech.Plugin.EditFilter(filter).Count(i=>Equals(i.operand,typeof(HeadSpeech.Plugin).GetMethod("FilterSpeech")))!=1)
   throw new Exception("server filter mismatch");
  Console.WriteLine("Together server distortion callback OK.");
  var target=typeof(Together.Chat).GetMethod("Client_ChatMessageReceive",BindingFlags.Static|BindingFlags.NonPublic);
  var before=PatchProcessor.GetOriginalInstructions(target,null);
  var originals=before.Select(x=>x.operand).ToArray();
  var after=HeadSpeech.Plugin.ReplaceDisplay(before).ToArray();
  var remember=typeof(HeadSpeech.Plugin).GetMethod("Remember");
  int at=Array.FindIndex(after,i=>Equals(i.operand,remember));
  if(at<2||after.Length!=before.Count+2||after[at-1].opcode!=System.Reflection.Emit.OpCodes.Dup||
     after[at-2].opcode!=System.Reflection.Emit.OpCodes.Newobj)throw new Exception("chat snapshot missing");
  after=after.Where((i,k)=>k!=at&&k!=at-1).ToArray();
  var delta=after.Where((x,i)=>!Equals(x.operand,originals[i])).ToArray();
  if(delta.Length!=1||!Equals(delta[0].operand,typeof(HeadSpeech.Plugin).GetMethod("Display")))throw new Exception("bad call site");
  if(!after.Any(x=>x.operand is MethodInfo&&((MethodInfo)x.operand).Name=="OnLogMessage"))throw new Exception("missing log");
  Console.WriteLine("Together receiver OK. Player chat snapshot inserted, original log preserved.");
  var plugin=typeof(HeadSpeech.Plugin);
  var gui=PatchProcessor.GetOriginalInstructions(AccessTools.Method(typeof(Together.Chat),"_GUI_DrawChat"),null);
  var edited=HeadSpeech.Plugin.EditChat(gui).ToArray();
  if(edited.Length!=gui.Count+2||edited.Count(i=>Equals(i.operand,plugin.GetMethod("AllowOriginalPreview")))!=1||edited.Count(i=>Equals(i.operand,plugin.GetMethod("Submit")))!=1||
    edited.Count(i=>Equals(i.operand,plugin.GetMethod("Field")))!=1)throw new Exception("input hook failed");
  var enter=PatchProcessor.GetOriginalInstructions(plugin.GetMethod("Submit"),null);
  if(enter.Count(i=>Equals(i.operand,AccessTools.Method(typeof(Together.Chat),"OnEnteredUserMessage",new[]{typeof(string)})))!=1)
   throw new Exception("expected exactly one normal submission");
  Console.WriteLine("Chat UI field, preview and single Together submit path OK.");
  foreach(var name in new[]{"MeasureChatLine","_GUI_ChatDrawMessage"}){
   var il=PatchProcessor.GetOriginalInstructions(AccessTools.Method(typeof(Together.Chat),name),null);
   var view=HeadSpeech.Plugin.ReadChat(il).ToArray();
   if(!view.Any(i=>Equals(i.operand,plugin.GetMethod("VisibleText"))))throw new Exception("no view");
  }
  var row=(Together.Chat.ChatMsgContainer)System.Runtime.Serialization.FormatterServices.GetUninitializedObject(typeof(Together.Chat.ChatMsgContainer));
  row.msg="我想喝水";
  AccessTools.Method(plugin,"Store").Invoke(null,new object[]{row,"沙—丘...想喝水"});
  var select=AccessTools.Method(plugin,"SelectText");
  for(int n=0;n<8;n++){
   bool on=n%2==1;
   string v=(string)select.Invoke(null,new object[]{row,on});
   if(v!=(on?"沙—丘...想喝水":"我想喝水")||row.msg!="我想喝水")throw new Exception("history toggle failed");
  }
  Console.WriteLine("Both chat layout paths, repeated toggle and original message OK.");
  if(AccessTools.DeclaredMethod(plugin,"OnGUI")!=null)throw new Exception("overlay still registered");
  var wrapper=AccessTools.Method(typeof(Together.Talker_Talk_MultiplayerPatch),"Force");
  var say=PatchProcessor.GetOriginalInstructions(AccessTools.Method(plugin,"Say"),null);
  if(say.Count(i=>Equals(i.operand,wrapper))!=1)throw new Exception("native bridge missing");
  var bridge=PatchProcessor.GetOriginalInstructions(wrapper,null);
  if(bridge.Count(i=>i.operand is MethodInfo&&((MethodInfo)i.operand).DeclaringType==typeof(Talker)&&((MethodInfo)i.operand).Name=="Talk")!=1)
   throw new Exception("Together does not forward to Talker");
  if(bridge.Any(i=>i.operand is MethodInfo&&((MethodInfo)i.operand).DeclaringType==typeof(Together.Net)))
   throw new Exception("unexpected networking");
  Console.WriteLine("HeadSpeech -> Together.Force -> Talker.Talk OK. No OnGUI renderer.");
 }
}
