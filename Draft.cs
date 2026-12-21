using System;

namespace HeadSpeech {
internal sealed class Draft {
 // Match the short CJK remnant and random bits emitted by DuneVoice::fragment.
 const string Bit=@"[#@%*~^+=:;_·※×÷◇○△◎⊙∴∵≠≈±§阝卩亻辶虍氵彳隹夂扌忄纟宀冫讠刂灬丷疒犭艹彡亠冖廴丿乚丨丶]";
 const string Piece=@"(?:[\u3400-\u9fff]{1,3}\.\.\.)?"+Bit+@"(?:(?:\.\.\.)?"+Bit+@"){0,7}";
 static readonly System.Text.RegularExpressions.Regex fragments=new System.Text.RegularExpressions.Regex(
  @"\A[\s，。！？、,.!?…]*(?>"+Piece+@")(?:[\s，。！？、,.!?…]+(?>"+Piece+@"))*[\s，。！？、,.!?…]*\z");
 internal static string RestoreFragments(string raw,string masked,float health){
  if(health>50||String.IsNullOrEmpty(raw)||raw.Length>150||masked==null||masked.Length!=raw.Length||
     !fragments.IsMatch(raw))return masked;
  for(int i=0;i<raw.Length;i++){
   char c=raw[i];
   if(masked[i]!=(Char.IsWhiteSpace(c)||"?!.-".IndexOf(c)>=0?c:'_'))return masked;
  }
  return raw;
 }
 internal readonly string Raw,Text,Hint;
 internal Draft(string raw,string text,string hint){Raw=raw;Text=text;Hint=hint;}
 internal static Draft Make(string raw,Func<string,string> render){
  if(String.IsNullOrWhiteSpace(raw)||raw.IndexOfAny(new[]{'\r','\n','\uf000','\uf001'})>=0)
   return new Draft(raw,raw,"原文");
  int pos=0;
  if(raw.StartsWith("/",StringComparison.Ordinal)){
   int space=raw.IndexOf(' ');
   if(space<0)return new Draft(raw,raw,"命令");
   string cmd=raw.Substring(0,space);
   if(cmd=="/w"||cmd=="/whisper"){
    int end=raw.IndexOf(' ',space+1);
    if(end<=space+1)return new Draft(raw,raw,"私聊命令");
    pos=end+1;
   }else if(cmd=="/t"||cmd=="/team")pos=space+1;
   else return new Draft(raw,raw,"命令");
  }
  string body=raw.Substring(pos);
  if(body.TrimStart().StartsWith("/",StringComparison.Ordinal)||String.IsNullOrWhiteSpace(body))
   return new Draft(raw,raw,"原文");
  if(body.Length>150)return new Draft(raw,raw,"原文超长");
  string value=render(body);
  if(String.IsNullOrWhiteSpace(value)||value==body||value.TrimStart().StartsWith("/",StringComparison.Ordinal))
   return new Draft(raw,raw,"原文");
  if(value.Length>150)return new Draft(raw,raw,"转换超长，发原文");
  return new Draft(raw,raw.Substring(0,pos)+value,"角色发送");
 }
}
}
