using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using HeadSpeech;
class CheckEnglish{
 static void Main(string[] args){
  Console.OutputEncoding=Encoding.UTF8;
  int count=0,altered=0,repeat=0;
  foreach(string row in File.ReadLines(args[0])){
   int i=row[0]-'0';
   string raw=row.Substring(1);
   if(String.IsNullOrWhiteSpace(raw)||raw.Length>150)continue;
   State state=new State{Actor=i};
   string line=Voice.Render(raw,state,42,true);
   count++;
   if(line==raw)continue;
   altered++;
   if(line.Length>150||string.IsNullOrWhiteSpace(line))throw new Exception(raw);
   if(line!=Voice.Render(line,state,73,true)){
    repeat++;
    if(repeat<9)Console.WriteLine("Second pass: {0} => {1} => {2}", raw,line,Voice.Render(line,state,73,true));
   }
   foreach(Match m in Regex.Matches(raw,@"\d+|[?!]"))
    if(!line.Contains(m.Value))throw new Exception("Missing token: "+raw);
  }
  Console.WriteLine("Original lines: {0}, changed: {1}, changed again: {2}",count,altered,repeat);
 }
}