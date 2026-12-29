using System;
using System.Collections.Generic;

namespace SealUnity
{
    // Character-local session history: dialogue is not displaced by rapid
    // combat updates. No personal data, server traffic or saved character state.
    public sealed class RealmDialogueJournal
    {
        public const int Limit=48;
        readonly List<string> dialogue=new List<string>();
        readonly List<string> events=new List<string>();
        public IReadOnlyList<string> Dialogue=>dialogue;
        public IReadOnlyList<string> Events=>events;
        public string Latest{get;private set;}
        static void Push(List<string> list,string text){
            if(list.Count>0&&list[list.Count-1]==text)return;
            if(list.Count>=Limit)list.RemoveAt(0);
            list.Add(text);
        }
        public void Observe(string message){
            if(string.IsNullOrWhiteSpace(message)||message==Latest)return;
            Latest=message;Push(events,message);
        }
        public void Speak(string message){
            if(string.IsNullOrWhiteSpace(message))return;
            Latest=message;Push(dialogue,message);
        }
        public void Clear(){dialogue.Clear();events.Clear();Latest=null;}
        // Split using the renderer's actual font metrics. Preserve every letter
        // and whitespace; do not make a scroll view depend on mouse events.
        public static List<string> Pages(string text,Func<string,bool> fits){
            var pages=new List<string>();
            if(string.IsNullOrEmpty(text)){pages.Add(string.Empty);return pages;}
            int offset=0;
            while(offset<text.Length){
                int lo=1,hi=text.Length-offset,best=0;
                while(lo<=hi){
                    int n=lo+(hi-lo)/2;
                    if(fits(text.Substring(offset,n))){best=n;lo=n+1;}else hi=n-1;
                }
                best=Math.Max(1,best);
                if(offset+best<text.Length){
                    if(char.IsHighSurrogate(text[offset+best-1]))best=best>1?best-1:Math.Min(2,text.Length-offset);
                    int split=best;
                    while(split>best/2&&!char.IsWhiteSpace(text[offset+split-1]))split--;
                    if(split>best/2)best=split;
                }
                pages.Add(text.Substring(offset,best));offset+=best;
            }
            return pages;
        }
    }
}
