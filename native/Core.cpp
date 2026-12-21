#include <wchar.h>
static int min(int a,int b){return a<b?a:b;}
#include "speech.h"

// Stateless core, no TSF, clipboard, network, IME settings or model worker.
extern "C" __declspec(dllexport) int Speak(const wchar_t* s,wchar_t* output,int capacity,
                                           unsigned seed,int health,int mood,int dune){
 if(!s||!output||capacity<512||wcslen(s)>64||!*s||health<0||health>100||mood<0||mood>=DuneVoice::MoodCount)return 0;
 wchar_t value[512]={};
 if(dune)style(s,value,mood,nullptr,nullptr,seed);
 else wcscpy(value,s);
 DuneVoice::fragment(value,s,seed,health);
 wcscpy(output,value);
 return int(wcslen(value));
}
