#pragma once
namespace DuneVoice {
// A manual roleplay effect, applied after either engine. Never resample on paint.
static void fragment(wchar_t (&out)[512],const wchar_t* word,unsigned seed,int health){
 if(health>=100||!*word)return;
 unsigned h=seed^2166136261u;
 for(auto p=word;*p;p++)h=(h^unsigned(*p))*16777619u;
 h^=h>>16;h*=0x7feb352du;h^=h>>15;
 wchar_t bit[24]={};
 if(health<50){
  static constexpr wchar_t symbols[]=L"#@%*~^+=:;_·※×÷◇○△◎⊙∴∵≠≈±§";
  static constexpr wchar_t parts[]=L"阝卩亻辶虍氵彳隹夂扌忄纟宀冫讠刂灬丷疒犭艹彡亠冖廴丿乚丨丶";
  unsigned state=h^(unsigned(health+1)*0x9e3779b9u);
  auto draw=[&](unsigned limit){
   state=state*1664525u+1013904223u;
   return (state>>8)%limit;
  };
  int count=health<10?3+draw(6):health<20?2+draw(4):1+draw(3);
  int at=0;
  for(int j=0;j<count;j++){
   if(j&&health>=10&&draw(5)==0){bit[at++]=L'.';bit[at++]=L'.';bit[at++]=L'.';}
   wchar_t c=health>=10&&draw(10)<7?parts[draw(sizeof(parts)/sizeof(*parts)-1)]:
                                      symbols[draw(sizeof(symbols)/sizeof(*symbols)-1)];
   if(j&&draw(7)==0)c=bit[at-1]==L'.'?c:bit[at-1];
   bit[at++]=c;
  }
  if(health<20){wcscpy(out,bit);return;}
 }
 wchar_t chars[512]={};int n=0;
 for(auto p=out;*p;p++)if(*p>=0x3400&&*p<=0x9fff)chars[n++]=*p;
 if(!n)return;
 if(health<50){
  int keep=min(n,1+(health-20)/10);
  int pos=(h>>8)%(n-keep+1);
  chars[pos+keep]=0;
  swprintf(out,512,L"%ls...%ls",chars+pos,bit);
  return;
 }
 // More breaks and repeated syllables as the slider moves left.
 int damage=100-health;
 if(damage<18&&int(h%18)>=damage)return;
 int used=0;
 wchar_t changed[512]={};
 int first=(h>>8)%n;
 for(int i=0;out[i];i++){
  wchar_t c=out[i];
  if(c>=0x3400&&c<=0x9fff){
   if(first==0||(damage>=25&&first<0&&(-first)%(7-damage/10)==0)){
    if(used+6>=512)return;
    changed[used++]=c;
    if(damage>=30){changed[used++]=L'.';changed[used++]=L'.';changed[used++]=L'.';}
    else changed[used++]=L'—';
   }
   first--;
  }
  if(used>=511)return;
  changed[used++]=c;
 }
 wcscpy(out,changed);
}
enum Mood { Calm, Excited, Low, Fear, Anger, MoodCount };
static constexpr const wchar_t* moodNames[]={L"平静",L"兴奋",L"低落",L"恐惧",L"愤怒"};
static_assert(sizeof(moodNames)/sizeof(*moodNames)==MoodCount,"mood labels");

// Keep digits and existing stutters intact. Don't restart on each partial commit.
static void inflect(wchar_t (&s)[512],int mood,bool continuing){
 if(mood!=Fear&&mood!=Anger)return;
 if(mood==Anger){
  // Shorter pauses for clipped delivery.
  for(auto p=s;(p=wcsstr(p,L"..."))!=nullptr;){
   if(p==s){p+=3;continue;}
   if(!p[3]){*p=0;break;}
   *p=L' ';wmemmove(p+1,p+3,wcslen(p+3)+1);++p;
  }
 }
 size_t n=wcslen(s);
 if(continuing||n<2||n+4>=512||s[0]==s[1]||s[0]<0x4e00||s[0]>0x9fff||
    wcschr(L"零一二两三四五六七八九十百千万半第嗯呃嘎",s[0]))return;
 if(mood==Fear){
  if(s[1]==L'.'||(s[1]==L'—'&&s[2]==s[0]))return;
  wmemmove(s+4,s,n+1);
  s[1]=s[2]=s[3]=L'.';
 }else if(s[1]>=0x4e00&&s[1]<=0x9fff){
  wmemmove(s+2,s+1,n);
  s[1]=L'—';
 }
}
#include "voice.inc"

struct Token {
 Tag tag;
 const wchar_t* text;
 wchar_t raw[5];
};

// Four-character phrases without a safe reading must not be rewritten
// one character at a time, e.g. the pronouns in 你唱我和.
static bool protectedTerm(const wchar_t* s){
 unsigned long long key=0;
 for(int i=0;i<4;++i){
  if(!s[i])return false;
  key=(key<<16)|static_cast<unsigned short>(s[i]);
 }
 size_t a=0,b=sizeof(protectedKeys)/sizeof(protectedKeys[0]);
 while(a<b){
  const size_t mid=(a+b)/2;
  if(protectedKeys[mid]==key)return true;
  if(protectedKeys[mid]<key)a=mid+1;else b=mid;
 }
 return false;
}
// Search only entries starting with the next character, longest first.
static int tokenize(const wchar_t* input,Token* tokens){
 int count=0;
 constexpr size_t size=sizeof(words)/sizeof(words[0]);
 while(*input && count<64){
  size_t l=0,r=size;
  while(l<r){
   size_t m=(l+r)/2;
   if(words[m].key[0]<*input)l=m+1;else r=m;
  }
  Token& t=tokens[count++];
  t.tag=Tag::kraw;
  t.raw[0]=*input;t.raw[1]=0;t.text=t.raw;
  size_t consumed=1;
  for(;l<size && words[l].key[0]==*input;l++){
   size_t n=wcslen(words[l].key);
   if(!wcsncmp(input,words[l].key,n)){
    t.tag=words[l].tag;t.text=words[l].sound;consumed=n;break;
   }
  }
  if(consumed<4 && protectedTerm(input)){
   wmemcpy(t.raw,input,4);t.raw[4]=0;t.tag=Tag::kraw;t.text=t.raw;consumed=4;
  }
  input+=consumed;
 }
 return count;
}
static int normalize(Token* t,int count){
 using K=Tag;
 if(count && t[count-1].tag==K::kask){
  for(int j=0;j<2 && j+2<count;j++){
   if(t[j].tag==K::kcan && (!j||t[0].tag==K::kself||t[0].tag==K::kyou)){
    t[j].tag=K::krequest;t[count-1].tag=K::kcheck;break;
   }
  }
 }
 int n=0;
 K subject=K::kraw;
 for(int i=0;i<count;i++){
  K tag=t[i].tag;
  if(tag==K::kstrong){
   t[i].tag=K::kdegree;
   t[i].text=(i+1<count && t[i+1].text[0]==L'好')?L"很":L"好";
  }
  if(tag==K::kself||tag==K::kyou||tag==K::kfriend){
   if(i && t[i-1].tag==K::kthen && tag==subject && i+1<count &&
     (t[i+1].tag==K::kwant||t[i+1].tag==K::kmust))continue;
   subject=tag==K::kfriend?K::kraw:tag;
  }
  // Copy only the view. Raw character storage stays in its original slot.
  t[n].tag=t[i].tag;t[n].text=t[i].text;n++;
 }
 return n;
}
static wchar_t gap(Tag prev,Tag next,bool across=false){
 using K=Tag;
 if(across){
  if(next==K::kde||next==K::kask||next==K::kdone||next==K::kbrief)return 0;
  if(prev==K::kself||prev==K::kyou||prev==K::kcant||
     prev==K::kknowNot||prev==K::kunderstand)return L'~';
  if(prev==K::ktime||prev==K::kneed)return L'|';
 }
 for(const auto& g:gaps)if(prev==g.left&&next==g.right)return g.mark;
 return 0;
}
static const Rule* match(const Token* start,int available){
 for(const auto& rule:rules){
  if(rule.length>available)continue;
  int j=0;
  while(j<rule.length && start[j].tag==rule.types[j])j++;
  if(j==rule.length)return &rule;
 }
 return nullptr;
}
}
// Hash the phrase with one transient seed per composition. Drawing and
// committing never advance a generator or depend on candidate position.
static const wchar_t* socialReading(const wchar_t* input,unsigned seed,bool prefixed){
 if(!seed)return nullptr;
 unsigned h=2166136261u^seed;
 for(auto p=input;*p;p++)h=(h^unsigned(*p))*16777619u;
 h^=h>>16;h*=0x7feb352du;h^=h>>15;h*=0x846ca68bu;h^=h>>16;
 unsigned r=h%20;
 if(!wcscmp(input,L"你好")||!wcscmp(input,L"您好"))
  return r<6?L"你—好":r<11?L"你...好":r<15?L"你你—好...":
         r<17?(prefixed?L"你—好...":L"嗯...你—好..."):L"泥—嚎";
 if(!wcscmp(input,L"谢谢")||!wcscmp(input,L"多谢")||!wcscmp(input,L"感谢"))
  return r<10?L"谢—谢":r<16?L"谢...谢":r<19?L"懈—谢":L"谢—谢谢...";
 if(!wcscmp(input,L"再见")||!wcscmp(input,L"拜拜"))
  return r<10?L"再—见":r<15?L"再...见":r<19?L"拜—拜":L"再—再见...";
 return nullptr;
}
// All callers provide a 512-wchar buffer and candidates at most 64 wchar long.
static void style(const wchar_t* input,wchar_t (&out)[512],int mood,
                  const DuneVoice::Tag* previous=nullptr,DuneVoice::Tag* last=nullptr,unsigned seed=0){
 using namespace DuneVoice;
 Token tokens[64]={};
 int n=normalize(tokens,tokenize(input,tokens));
 if(last)*last=n?tokens[n-1].tag:Tag::kraw;
 const wchar_t* prefix=previous?L"":mood==1?L"嘎哈！ ":mood==2?L"嗯呃...":L"";
 if(n==1)if(auto variant=socialReading(input,seed,*prefix!=0))tokens[0].text=variant;
 wcscpy(out,prefix);
 size_t start=wcslen(out),at=start;
 wchar_t pending=previous&&n?gap(*previous,tokens[0].tag,true):0;
 bool overflow=false;
 auto put=[&](wchar_t c){
  if(c==L'|'||c==L'~'){
   if(at>start&&pending!=L'~')pending=c;
   return;
  }
  if(at+8>=512){overflow=true;return;}
  if(pending){
   if(pending==L'~')for(int j=0;j<3;j++)out[at++]=L'.';
   else out[at++]=L' ';
   pending=0;
  }
  out[at++]=c;
 };
 auto add=[&](const wchar_t* s){while(*s)put(*s++);};
 for(int i=0;i<n;){
  if(i)if(auto mark=gap(tokens[i-1].tag,tokens[i].tag))put(mark);
  const auto* rule=match(tokens+i,n-i);
  if(!rule){add(tokens[i++].text);continue;}
  for(auto f=rule->format;*f;f++){
   if(*f>=L'1'&&*f<=L'4')add(tokens[i+(*f-L'1')].text);
   else put(*f);
  }
  i+=rule->length;
 }
 if(overflow||at==start){at=start;pending=0;add(input);}
 out[at]=0;
 inflect(out,mood,previous!=nullptr);
}
