using System;
using System.Reflection;
using System.IO;
using System.Linq;
class CheckMode {
 static void Main(string[] args){
  bool mp=args[1]=="together";
  bool requested=false;
  AppDomain.CurrentDomain.AssemblyResolve+=(s,e)=>{
   string name=new AssemblyName(e.Name).Name;
   if(name=="CasualtiesMP"){requested=true;if(!mp)throw new Exception("unexpected Together dependency");}
   foreach(string folder in new[]{@"BepInEx\core",@"CasualtiesUnknown_Data\Managed",@"BepInEx\plugins\Together"}){
    if(!mp&&folder.EndsWith("Together"))continue;
    string path=Path.Combine(args[0],folder,name+".dll");
    if(File.Exists(path))return Assembly.LoadFrom(path);
   }
   return null;
  };
  var file=Assembly.LoadFrom("SpeakInCharacter.dll");
  var entry=file.GetTypes().Single(x=>x.BaseType!=null&&x.BaseType.FullName=="BepInEx.BaseUnityPlugin");
  var adapter=(Assembly)entry.GetMethod("Adapter").Invoke(null,new object[]{mp});
  if(!mp){
   if(requested||adapter!=null||file.GetReferencedAssemblies().Any(n=>n.Name=="CasualtiesMP"))throw new Exception("solo failed");
   Console.WriteLine("Solo entry loaded without Together.");
  }else{
   var t=adapter.GetType("HeadSpeech.Plugin",true);
   var filter=(MethodInfo)t.GetMethod("ServerFilter").Invoke(null,null);
   if(filter.DeclaringType.Assembly.GetName().Name!="CasualtiesMP"||t.GetMethod("Init")==null||t.GetMethod("Update")==null)throw new Exception("adapter failed");
   var flag=filter.DeclaringType.Assembly.GetType("Together.Plugin").GetProperty("FORCE_DISABLE_MP_MOD");
   foreach(bool disabled in new[]{true,false}){
    flag.GetSetMethod(true).Invoke(null,new object[]{disabled});
    if((bool)t.GetMethod("Disabled").Invoke(null,null)!=disabled)throw new Exception("mode mismatch");
   }
   Console.WriteLine("Together enabled and disabled flags OK.");
  }
 }
}
