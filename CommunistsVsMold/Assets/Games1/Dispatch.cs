using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    // Statistics cover all attempts in this local profile, independently of checkpoint rollback.
    public sealed partial class GameSession
    {
        internal int Victories, Deaths, BestChain, BestLevel=1, Achievements;
        internal string Record => $"{Victories},{Deaths},{BestChain},{BestLevel},{Achievements}";
        void LoadRecord(string value)
        {
            var fields=value.Split(',');
            var n=new int[5];
            if(fields.Length!=5)return;
            for(int i=0;i<5;i++)
                if(!int.TryParse(fields[i],out n[i])||n[i]<0||n[i]>999999)return;
            if(n[3]<1||n[3]>SliceGame.LevelCap||n[4]>1023)return;
            (Victories,Deaths,BestChain,BestLevel,Achievements)=(n[0],n[1],n[2],n[3],n[4]);
        }
        void Tally(int previous,bool dead,bool arena)
        {
            var g=Game;
            int kills=Math.Max(0,g.Defeated-previous);
            int flags=Achievements;
            if(kills>0)flags|=1;
            if(g.Chain>=3)flags|=2;
            if(g.TeaTaken)flags|=4;
            if(g.Level>=3)flags|=8;
            if(arena&&g.Id=="04.07"&&g.Boss==0)flags|=16;
            if(g.NewsMask!=0)flags|=32;
            if(g.CacheMask!=0)flags|=64;
            if(g.MasterMask!=0)flags|=128;
            if(AtEnding)flags|=256;
            if(g.Plus)flags|=512;
            if(kills==0&&(dead||!g.Lost)&&flags==Achievements&&g.Level<=BestLevel)return;
            Victories=Math.Min(999999,Victories+kills);
            if(!dead&&g.Lost)Deaths=Math.Min(999999,Deaths+1);
            BestChain=Math.Max(BestChain,g.Chain);
            BestLevel=Math.Max(BestLevel,g.Level);
            Achievements=flags;
            Store();
        }

        public string Music => Screen==null&&!Game.Lost&&!Game.Flow.Done&&Game.FightMusic!=null?Game.FightMusic:Screen==null&&!Game.Lost&&Game.Chapter>=9?Game.LastMusic:Screen!=null||Game.Lost||Game.Flow.Done||Game.Id=="06.07"||Game.Id=="06.08"||Game.Id=="06.02"||Game.Id=="05.05"||Game.Id=="05.01"&&!Game.OnRoad?null:"g1_music"+Game.Chapter;
        int padLast,padIndex;
        bool padActive;
        public void MouseMoved()=>padActive=false;
        internal StageMark PadSelection(List<StageMark> marks,int offset=0)
        {
            if(Game.StreetOpen||!padActive||Screen!=null||!(Game.PanelOpen||Game.Flow.Campaign.NeedsIntroChoice||Game.Id=="03.05"))return null;
            int start=marks.FindIndex(m=>m.action=="close"&&m.w==1280);
            var choices=new List<StageMark>();
            for(int i=Math.Max(0,start);i<marks.Count;i++){
                var m=marks[i];
                if(string.IsNullOrEmpty(m.action)||m.action=="panel"||m.action=="close"||m.action.StartsWith("chapter"))continue;
                choices.Add(m);
            }
            if(choices.Count==0)return null;
            padIndex=(Math.Min(padIndex,choices.Count-1)+offset+choices.Count)%choices.Count;
            return choices[padIndex];
        }

        // Standard gamepad layout. Each host maps its physical device to the same button order.
        public void Frame(float dt,int axis,string key,string click,float x,float y,bool pointer,
            int buttons,float lx,float ly,float rx,float ry)
        {
            if(lx<-.45f)buttons|=1<<14;
            if(lx>.45f)buttons|=1<<15;
            if(ly<-.45f)buttons|=1<<12;
            if(ly>.45f)buttons|=1<<13;
            int edge=buttons&~padLast;
            padLast=buttons;
            bool stick=rx*rx+ry*ry>.12f;
            bool Press(int n)=>(edge&(1<<n))!=0;
            bool Held(int n)=>(buttons&(1<<n))!=0;
            if(Screen==null&&Game.PanelOpen&&!Game.StreetOpen&&!Game.CellarOpen&&
                (key=="up"||key=="down"||key=="left"||key=="right"||key=="next")){
                padActive=true;
                var pick=PadSelection(SliceStage.Compose(Game),key=="next"?0:key=="up"||key=="left"?-1:1);
                if(key=="next"&&pick!=null)Advance(dt,0,pick.action,null,0,0,false);
                return;
            }
            if(key!=null||click!=null||axis!=0)padActive=false;
            else if(stick||buttons!=0)padActive=true;
            if(!padActive){Advance(dt,axis,key,click,x,y,pointer);return;}
            var g=Game;
            int move=(Held(15)?1:0)-(Held(14)?1:0);
            string direction=Press(12)?"up":Press(13)?"down":Press(14)?"left":Press(15)?"right":null;
            bool confirm=Press(0),cancel=Press(1);
            string cmd=null;
            if(Screen!=null){
                cmd=cancel||Press(9)?"close":confirm?"next":direction;
            }else if(g.Lost||g.Flow.Done){
                if(confirm)cmd=g.Lost?"retry":"restart";
                else if(Press(9))cmd="pause";
            }else if(g.PanelOpen||g.Flow.Campaign.NeedsIntroChoice||g.Id=="03.05"){
                if(cancel||Press(9))cmd="close";
                else if(g.StreetOpen&&confirm)cmd="next";
                else if(direction!=null||confirm){
                    var target=PadSelection(SliceStage.Compose(g),direction==null?0:direction=="up"||direction=="left"?-1:1);
                    if(confirm)cmd=target?.action;
                }
            }else{
                padIndex=0;
                pointer=stick;
                if(stick){
                    float length=(float)Math.Sqrt(rx*rx+ry*ry);
                    x=Math.Max(1,Math.Min(1279,g.X+rx/length*280));
                    y=Math.Max(78,Math.Min(620,446-g.Height+ry/length*280));
                }
                if(Press(9))cmd="pause";
                else if(Press(2)&&g.StreetHere!=null&&g.StreetNearby(g.StreetHere)!=SliceGame.StreetSpot.None)cmd="secret";
                else if(Press(12)&&g.Tempted)cmd="deal";
                else if(Press(11))cmd="mutation";
                else if(Press(8))cmd="stats";
                else if(Press(4))cmd="bag";
                else if(Press(10))cmd="store";
                else if(Press(6)||g.Id=="03.10"&&confirm)cmd="turbo";
                else if(Press(3))cmd="switch";
                else if(Press(5))cmd="dash";
                else if(cancel||Press(13))cmd="slide";
                else if(confirm)cmd=g.OnRoad||g.Arena?"jump":"next";
                else if(Press(2)&&(g.Id=="02.09"||g.WhiteMarch))cmd="secret";
                if(cmd!="secret"&&(Held(7)||Held(2)&&g.Id!="02.09"&&!g.WhiteMarch)&&cmd!="pause")click=stick?"aim":"fire";
                Advance(dt,move,cmd,click,x,y,stick);
                return;
            }
            Advance(dt,0,cmd,null,0,0,false);
        }
    }

    public sealed partial class SliceStage
    {
        void Records(GameSession s)
        {
            Box(0,0,1280,720,"100D0ADD");
            Box(208,79,864,562,Gold);
            Box(211,82,858,556,Soot);
            Box(211,82,858,79,SupplyRed,"ДОСЬЕ   /   ДОСТИЖЕНИЯ",29);
            Box(235,168,810,55,null,"Победы   "+s.Victories+"     •     Поражения   "+s.Deaths+
                "     •     Лучшая серия   ×"+s.BestChain+"     •     Уровень   "+s.BestLevel,19,Gold);
            string[] names={"Первый отпор","Тройной удар","Чай с грибом","Ударник","Конец монополии","Собкор","Подпольщик","Мастер","Два росчерка","Второй круг"};
            string[] tasks={"Победить первого заражённого","Победить троих в одной серии","Выпить чай у Ибрагима","Достичь третьего уровня","Победить РОТшильда","Подобрать газету","Открыть тайник","Освоить специализацию","Дойти до финала","Начать новую игру +"};
            for(int i=0;i<10;i++){
                int y=221+i*34;
                bool won=(s.Achievements&(1<<i))!=0;
                Box(241,y,798,31,won?SupplyPaper:"372D25");
                Box(241,y,56,31,won?SupplyRed:DarkBrass,won?"★":"·",27,Gold);
                Box(300,y,275,31,null,names[i],17,won?Black:Ivory);
                Box(574,y,458,31,null,tasks[i],16,won?SupplyMuted:Cream);
            }
            Box(409,563,462,51,Gold,"Esc    /    Назад",21,Black,"close");
        }
        void PadCursor(GameSession s)
        {
            var m=s.PadSelection(marks);
            if(m==null)return;
            Box(m.x,m.y,m.w,4,Gold);Box(m.x,m.y+m.h-4,m.w,4,Gold);
            Box(m.x,m.y,4,m.h,Gold);Box(m.x+m.w-4,m.y,4,m.h,Gold);
        }
    }
}
