using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    // One draw list for the game canvas and offline review. Source rectangles start at the top left.
    public sealed class StageMark
    {
        public string art, paper, ink, text, action;
        internal string artTint; // Optional only for the shared arcade hero distinction.
        public float x,y,w,h;
        public int l,t,r,b,size;
        public bool flip;
        internal bool lessonKey, equipmentIcon, balloon, literalText, fixedSize, sceneryPrint;
        internal StageMark Copy()=> (StageMark)MemberwiseClone();
        internal string spokenText;
        public float blendLeft,angle,transparency;
        public float[] polygon; // Triangle fan in local pixels; the first point is the anchor.
    }

    public sealed partial class SliceStage
    {
        const string Black="211D19", Red="AD3023", Cream="F6E7C4", Gold="E5AC4A";
        const float OfficerBurstStart=.09f, OfficerBurstEnd=.91f;
        readonly List<StageMark> marks=new List<StageMark>();
        int worldEnd,twinWorldEnd=-1,twinEffectsStart=-1;
        bool holding,playerGroup;
        float? stopX;
        float stopLift;
        internal static SliceStage Hold(SliceGame game){
            var stage=new SliceStage{holding=true,stopLift=game.CameraLift};
            stage.stopX=game.X;
            stage.Paint(game);
            if(stage.worldEnd<=0)return null;
            for(int i=0;i<stage.worldEnd;i++)stage.marks[i].sceneryPrint=true;
            stage.marks.RemoveRange(stage.worldEnd,stage.marks.Count-stage.worldEnd);
            if(stage.roadStart>=0)
                for(int i=stage.roadStart;i<stage.marks.Count;i++)stage.marks[i].y+=game.CameraLift;
            return stage;
        }
        // Keep world-space prints, platforms and light. Only the script and controls are new.
        void RestoreWorld(SliceGame g){
            var frame=g.HeldWorld;
            if(g.OnRoad||g.Arena||frame==null||g.Flow.Done)return;
            if(g.Id=="01.06"&&g.Beat==2){
                // During the tracking shot, reproject the gallery at the live pan offset.
                foreach(var mark in marks)mark.sceneryPrint=true;
                return;
            }
            marks.Clear();roadStart=-1;
            stopX=frame.stopX;stopLift=frame.stopLift;
            foreach(var m in frame.marks)marks.Add(m.Copy());
        }
        float LockedX(float fallback){
            if(!stopX.HasValue||castStart<0)return fallback;
            return castAnchor+(stopX.Value-castAnchor)/SliceGame.StreetScale;
        }

        public static List<StageMark> Compose(SliceGame game,bool motion=true){
            var stage=new SliceStage();
            if(game.Flow.Campaign.Blackout){
                stage.Box(0,0,1280,720,"000000");
                stage.GameTitle();
                return stage.marks;
            }
            if(game.CellarOpen){stage.Cellar(game);return stage.marks;}
            // Let the fragments finish, then carry the title into the existing poster beat.
            if(game.Id=="01.11"&&!game.PanelOpen&&!game.Lost&&
                game.Beat==1){
                stage.OpeningTitle(game.Time);
                return stage.marks;
            }
            // Use the live attack window so the road HUD can return to normal between blows.
            bool underAttack=(game.OnRoad||game.Arena)&&!game.Training&&!game.Exhibition&&!game.TwinScene&&!game.PanelOpen&&!game.Lost&&!game.Flow.Done&&
                (game.Arena&&!game.Talking||game.RivalActive&&!game.Talking||game.Hurt>0||game.StunLeft>0||
                 game.CombatTelegraph);
            bool lowLife=(game.OnRoad||game.Arena)&&!game.PanelOpen&&!game.Lost&&game.Life<game.MaxLife*.4f;
            stage.castAnchor=AnchorFor(game);
            stage.Paint(game);
            if(game.Duel)stage.twinEffectsStart=stage.marks.Count;
            if(game.OnRoad&&game.GreenDoses>0&&!game.PanelOpen&&!game.TwinScene&&motion&&game.DoseLineLeft>1.5f){
                // Localised double impression after a dose; leave the HUD and aim untouched.
                float pulse=(float)Math.Sin((2.2f-game.DoseLineLeft)*4.48f);
                for(int side=0;side<2;side++)for(int band=0;band<6;band++){
                    float w=(6-band)*7*pulse;
                    stage.Box(side==0?0:1280-w,90+band*84,w,84,band%2==0?"87CC3D55":"B7E66138");
                }
            }
            stage.HazardSignals(game);
            // The station pickup line is a quiet visual beat. Keep shot input and
            // damage live, but do not draw leftover tracer streaks across its cue.
            if(game.ShotLeft>0&&!StationPickup(game))stage.Shot(game);
            if((game.OnRoad||game.Arena)&&game.Chapter<11)stage.PlatformRewards(game);
            stage.KitSignals(game);
            stage.WrapInk(game);
            stage.MomentumInk(game);
            stage.ProjectField(game);
            stage.FrameCast(game);
            if(motion&&!game.TwinScene)stage.KickCamera(game);
            if(motion&&!game.SuppressBlood&&!game.Lost&&!game.PanelOpen){
                if(game.InkProbe!="lens"&&game.Blood.Lens.Count>0&&(game.OnRoad||game.Id=="01.11"))stage.LensBlood(game.Blood.Lens);
                if(game.OnRoad&&game.SprayLeft>0)
                    stage.BloodPrint(SliceGame.SprayDuration-game.SprayLeft,game.SprayX,game.SprayY,game.SpraySeed);
                else if(game.Id=="01.11"&&game.Beat==0&&game.Time>=OfficerBurstStart&&game.Time<1.23f)
                    stage.BloodPrint(game.Time-OfficerBurstStart,stage.CastX(907),stage.CastY(482),17);
            }
            if(!game.SuppressBlood&&game.OnRoad&&game.Splatter>0)stage.BloodEdges(game);
            if(game.OnRoad&&game.DoseLineLeft>0&&!game.Talking&&stage.speech==null)stage.Talk("ЛЕНИН",game.DoseLine);
            if(game.CallingGuide)stage.Talk("ЛЕНИН","Товарищ, погоди!");
            if(game.Talking){
                // Flying debris and the palace cornice must stay behind the reply, even mid-jump.
                stage.DrawShow(game);
                stage.speakerBanner=false;
            }
            var health=stage.DrawPlayerHealth(game);
            stage.DialogueInk(game);
            if(game.OnRoad&&game.Creed!=null&&stage.speech==null)stage.Talk("ЛЕНИН",game.Creed);
            if(game.Talking){
                stage.speaker=null;
                stage.speech=game.CurrentLine.who=="ЛЕНИН"?game.CurrentLine.text:null;
            }
            int hudStart=stage.marks.Count;
            stage.ChapterPrint(game);
            if(game.OnRoad&&game.Chapter==11)stage.CartHud(game);
            else if(!game.TwinScene&&(game.OnRoad||game.Arena||game.TurboCue))stage.FieldHud(game,underAttack,lowLife);
            if(game.FieldAction&&!game.Lost&&!game.PanelOpen)stage.ActionRibbon(game,stage.ribbonPlace,stage.ribbonObjective,stage.ribbonHint);
            if(lowLife&&!underAttack&&(!game.FieldAction||game.EarlyControls)){
                string aid=!game.BagAvailable?"":game.PreferMoon?"    2 · Самогонка":game.Drinks>0?"    1 · Кипяток":"    Найдите лечение";
                stage.Box(349,79,582,33,"931D19","У Ленина заканчивается жизнь!"+aid,18,"FFF3C9");
            }
            if((game.OnRoad||game.Arena)&&!underAttack)stage.ChainBadge(game);
            if(game.Cinematic&&!game.TwinScene)stage.Box(0,716,1280*game.Time/game.BeatDuration,4,Gold);
            if(game.Lost)stage.LossPrint(game,game.Attempt);
            if(game.PanelOpen)foreach(var m in stage.marks)m.action=null;
            stage.MandateHud(game);
            int hudEnd=stage.marks.Count;
            if(game.OnRoad&&!game.Lost)stage.StreetOverlay(game);
            if(!game.PanelOpen&&!game.Lost){
                stage.DrawIncursion(game);
                if(!game.Talking){
                    stage.DrawShow(game);
                    if(!underAttack)stage.StylePrint(game,motion);
                }
                stage.DrawShowdown(game);
                if(!underAttack)stage.MovePrint(game);
            }
            if(game.CanSkip)stage.Box(968,84,290,36,Black,"Пропустить   /   Backspace",17,Gold,"skip");
            stage.QuickRack(game);
            stage.BagOverlay(game);
            // Keep speech above tracers, impacts, and the inventory print. This is
            // presentation only, so the playfield remains live and click-to-aim is unchanged.
            if(game.Talking&&!game.PanelOpen)stage.LiveSpeech(game,health,hudStart,hudEnd);
            stage.ArmLine(game,health);
            stage.MusicianCaption(game,health);
            stage.DrawSpeech(game,stage.speaker==null?health:null);
            if(game.EarlyInstruction)stage.EarlyControlsPrint();
            else stage.Notice(game);
            return stage.marks;
        }
        void GameTitle()=>Box(36,305,1208,108,null,"КОММУНИСТЫ ПРОТИВ… ПЛЕСЕНИ",56,"F5BA30");

        void OpeningTitle(float time)
        {
            Poster();
            // The ink bands uncover the original lettering without shifting the art.
            RevealRow(.06f,.61f,0,96,650,19,624,201,0,296);
            RevealRow(.75f,.39f,0,296,624,201,572,252,11,330);
            RevealRow(1.23f,.65f,11,330,572,252,539,448,0,539);

            void RevealRow(float start,float length,float ax,float ay,float bx,float by,
                float cx,float cy,float dx,float dy)
            {
                float reveal=Unit((time-start)/length);
                if(reveal>=1)return;
                float topX=ax+(bx-ax)*reveal,topY=ay+(by-ay)*reveal;
                float lowX=dx+(cx-dx)*reveal,lowY=dy+(cy-dy)*reveal;
                Cutout(0,0,1280,720,"190E0B",topX,topY,bx,by,cx,cy,lowX,lowY);
            }
        }

        void Box(float x,float y,float w,float h,string paper,string text="",int size=22,string ink=Cream,string key=null,bool literal=false)
            =>marks.Add(new StageMark{x=x,y=y,w=w,h=h,paper=paper,text=text,size=size,ink=ink,action=key,literalText=literal});
        void Art(string art,float cx,float foot,float height,int l=0,int t=0,int r=0,int b=0,bool flip=false,float width=0){
            float w=width>0?width:height*(r-l)/(b-t);
            marks.Add(new StageMark{art=art,l=l,t=t,r=r,b=b,x=cx-w/2,y=foot-height,w=w,h=height,flip=flip});
        }
        void StoryLine(string id,int index){
            var line=SliceGame.RoadLine(id,index);
            Talk(line.who,line.text);
        }
        // Pure display. Even a click directly on the caption aims a shot.
        void LiveSpeech(SliceGame game,StageMark health,int hudStart,int hudEnd){
            const float top=128,bottom=570,edge=18,screenWidth=1280,tailLength=16;
            var line=game.CurrentLine;
            var actor=game.Talker;
            float actorX=640,actorY=top;
            float cueX=0,cueY=0,cueHeight=0;
            bool waiting=actor!=null&&game.WaitingForLastLine(actor);

            bool Overlaps(float x,float y,float right,float lower,StageMark m)
                =>m!=null&&x<m.x+m.w&&right>m.x&&y<m.y+m.h&&lower>m.y;

            bool Clear(float x,float y,float right,float lower){
                if(Overlaps(x,y,right,lower,health))return false;
                for(int i=hudStart;i<hudEnd;i++){
                    var m=marks[i];
                    if((m.paper!=null||m.art!=null||!string.IsNullOrEmpty(m.text))&&Overlaps(x,y,right,lower,m))
                        return false;
                }
                return true;
            }

            if(actor!=null){
                actorX=actor.World-game.CameraX;
                actorY=game.CameraLift+(actor.Kind switch{
                    LastKind.King=>actor.Foot-450*actor.Scale,
                    LastKind.Shawarma=>actor.Foot-304,
                    LastKind.Medusa=>302,
                    _=>actor.Top
                });
                cueX=actorX-54;
                cueY=actorY-71;
                bool bar=actor.Kind!=LastKind.Hood&&actor.Kind!=LastKind.Shawarma;
                if(actorX>60&&actorX<1220&&cueY>=top&&cueY+27<=bottom&&(bar||waiting)){
                    float height=waiting?27:4;
                    if(!Clear(cueX,cueY,cueX+108,cueY+height))cueY-=height+6;
                    if(cueY>=top&&Clear(cueX,cueY,cueX+108,cueY+height)){
                        cueHeight=height;
                        if(bar)Box(cueX,cueY,108f*actor.Health/actor.MaxHealth,4,Red);
                        if(waiting)Box(actorX-24,cueY+7,48,20,Black,"1 ОЗ",14,Gold);
                    }
                }
            }
            if(line.who=="ЛЕНИН")return;

            const int columns=38;
            var rows=new List<string>();
            int longest=0;
            foreach(string paragraph in line.text.Split('\n')){
                int start=0;
                while(paragraph.Length-start>columns){
                    int end=paragraph.LastIndexOf(' ',start+columns,columns+1);
                    if(end<=start)end=start+columns;
                    rows.Add(paragraph.Substring(start,end-start));
                    longest=Math.Max(longest,end-start);
                    start=paragraph[end]==' '?end+1:end;
                }
                rows.Add(paragraph.Substring(start));
                longest=Math.Max(longest,paragraph.Length-start);
            }

            float w=Math.Max(164,36+Math.Max(longest*13,Math.Min(columns*13,line.who.Length*11)));
            float h=47+rows.Count*26;
            bool offLeft=actorX<0,offRight=actorX>=screenWidth;
            float x=Math.Max(edge,Math.Min(screenWidth-edge-w-4,actorX-w/2));
            float tipY=Math.Min(bottom,cueHeight>0?cueY-5:actorY-7);
            float y=tipY-tailLength-h;
            bool above=actor!=null&&actor.Kind!=LastKind.Shawarma&&!offLeft&&!offRight&&actorY>=0&&actorY<720&&y>=top&&
                (PlaceAbove(x)||PlaceAbove(x-w/3)||PlaceAbove(x+w/3));
            bool side=false,pointsLeft=false;

            bool Free(float left,float upper,float right,float lower)
                =>Clear(left,upper,right,lower)&&
                    (cueHeight==0||right<=cueX||left>=cueX+108||lower<=cueY||upper>=cueY+cueHeight);

            bool PlaceAbove(float left){
                left=Math.Max(edge,Math.Min(screenWidth-edge-w-4,left));
                if(!Free(left,y,left+w+4,tipY))return false;
                x=left;
                return true;
            }

            bool Place(float left,bool pointer,bool toLeft){
                float boundsLeft=left-(pointer&&toLeft?tailLength:0);
                float boundsRight=left+w+(pointer&&!toLeft?tailLength:4);
                if(boundsLeft<edge||boundsRight>screenWidth-edge)return false;
                float last=bottom-h-5;
                if(last<top)return false;
                float target=Math.Max(top,Math.Min(last,actor==null?180:actorY-h/2));
                for(float shift=0;shift<=bottom-top;shift+=8){
                    float upper=Math.Max(top,target-shift);
                    float lower=Math.Min(last,target+shift);
                    if(!Free(boundsLeft,upper,boundsRight,upper+h+5)){
                        upper=lower;
                        if(!Free(boundsLeft,upper,boundsRight,upper+h+5))continue;
                    }
                    x=left;
                    y=upper;
                    side=pointer;
                    pointsLeft=toLeft;
                    return true;
                }
                return false;
            }

            if(!above){
                float leftEdge=edge+tailLength,rightEdge=screenWidth-edge-tailLength-w;
                if(offLeft||offRight){
                    float near=offLeft?leftEdge:rightEdge;
                    for(float offset=0;offset<=screenWidth/4&&!side;offset+=24)
                        Place(near+(offLeft?offset:-offset),true,offLeft);
                    if(!side)return;
                }else if(actor!=null){
                    float toRight=Math.Max(leftEdge,actorX+28);
                    float toLeft=Math.Min(rightEdge,actorX-(actor.Kind==LastKind.Shawarma?112:28)-w);
                    bool rightFirst=actorX<screenWidth/2;
                    if(!(rightFirst?(Place(toRight,true,true)||Place(toLeft,true,false)):
                        (Place(toLeft,true,false)||Place(toRight,true,true))))return;
                }else if(!Place(x,false,false)&&!Place(leftEdge,false,false)&&!Place(rightEdge,false,false)){
                    return;
                }
            }

            const string paper="FFF0CA";
            void Print(float left,float upper,float width,float height,string color){
                Cutout(left,upper,width,height,color,12,0,width-16,0,width,11,width,height-10,
                    width-11,height,14,height,0,height-11,0,9);
            }

            void Tail(string color,float inset){
                if(above){
                    float point=Math.Max(0,Math.Min(w,actorX-x));
                    float root=Math.Max(25,Math.Min(w-25,point));
                    float length=tipY-y-h+6;
                    Cutout(x,y+h-6,w,length,color,root-12+inset,0,root+12-inset,0,point,length-inset*1.5f);
                }else if(side){
                    float left=pointsLeft?x-tailLength:x+w-6;
                    float root=pointsLeft?tailLength+6:0;
                    float tip=pointsLeft?inset:tailLength+6-inset;
                    float center=Math.Max(24,Math.Min(h-24,actorY-y));
                    float end=offLeft||offRight?center:Math.Max(3,Math.Min(h-3,actorY-y));
                    if(pointsLeft)Cutout(left,y,tailLength+6,h,color,root,center+12-inset,tip,end,root,center-12+inset);
                    else Cutout(left,y,tailLength+6,h,color,root,center-12+inset,tip,end,root,center+12-inset);
                }
            }

            int first=marks.Count;
            Print(x+4,y+5,w,h,Red);
            Tail(Black,0);
            Print(x,y,w,h,Black);
            Tail(paper,4);
            Print(x+4,y+4,w-8,h-8,paper);
            for(int i=first;i<marks.Count;i++)marks[i].balloon=true;
            Box(x+16,y+7,w-32,21,null,line.who,15,Red);
            Box(x+16,y+28,w-32,h-43,null,string.Join("\n",rows),22,Black);
            marks[marks.Count-1].spokenText=line.text;
            float progress=line.seconds>0?Unit(game.LineLeft/line.seconds):0;
            Box(x+16,y+h-11,(w-32)*progress,3,Gold);
        }
        void Talk(string who,string line){
            if(who=="ЛЕНИН"){speech=line;return;}
            if(who=="ВОЕННЫЙ"||who=="ПЛЕСНЕВЫЙ ВОЕННЫЙ"||who=="ИЗ-ЗА КИОСКА"||
               who=="СО СКАМЬИ"||who=="КАРАУЛ"||who=="РОТШИЛЬД"||who=="ЗАРАЖЁННЫЙ"){
                speech=line;speaker=who;return;
            }
            speakerBanner=true;
            Box(282,105,716,90,Black);
            Box(282,105,8,90,Red);
            Box(295,109,688,28,null,who,17,Gold);
            Box(295,136,688,51,null,line,21);
            marks[marks.Count-1].spokenText=line;
        }
        string speech;
        bool hasHead, speakerBanner;
        float headX, headY;
        void Head(float x,float y){headX=x;headY=y;hasHead=true;}

        float FieldOverlayTop => speakerBanner?200:124;

        StageMark DrawPlayerHealth(SliceGame game){
            if(game.TwinScene||!hasHead||!(game.OnRoad||game.Arena)||game.Cinematic||game.PanelOpen||game.Lost||game.Flow.Done)
                return null;

            const float width=76,height=22,gap=8;
            float top=Math.Min(488,headY-height-gap);
            float center=headX;
            if(top<FieldOverlayTop){
                // At the ceiling, keep the bar beside the head and clear of the HUD.
                top=FieldOverlayTop;
                center+=headX<640?64:-64;
            }
            float x=Math.Max(8,Math.Min(1272-width,center-width/2));
            float fill=(width-6)*Unit(game.Life/Math.Max(1f,game.MaxLife));
            Box(x,top,width,height,Soot);
            var border=marks[marks.Count-1];
            Box(x+2,top+2,width-4,height-4,Brass);
            Box(x+3,top+3,width-6,height-6,"362D25");
            if(fill>0)Box(x+3,top+3,fill,height-6,Red);
            Box(x,top,width,height,null,((int)Math.Ceiling(Math.Max(0,game.Life))).ToString(),15,Cream);
            return border;
        }

        void Cutout(float x,float y,float width,float height,string color,params float[] points){
            Box(x,y,width,height,color);
            marks[marks.Count-1].polygon=points;
        }

        // The speaker can be drawn after the line (the Ibrahim scene), or move mid-sentence.
        void DrawSpeech(SliceGame game,StageMark health=null){
            if(speech==null || (game.PanelOpen&&!game.CellarOpen))return;
            string line=speech;
            int longest=line.Length;
            bool two=longest>28;
            if(two){
                int middle=line.Length/2;
                int a=line.LastIndexOf(' ',middle), b=line.IndexOf(' ',middle);
                int split=middle-a<=b-middle?a:b;
                if(split>0){
                    longest=Math.Max(split,line.Length-split-1);
                    line=line.Substring(0,split)+"\n"+line.Substring(split+1);
                }
            }

            float w=Math.Max(144,48+longest*13),h=two?88:60;
            float limit=game.Id=="04.03"?517:1258; // keep the newspaper poster readable
            float x=Math.Max(18,Math.Min(limit-w,headX-w*.32f));
            float anchor=health==null?headX:health.x+health.w/2;
            float tip=health==null?headY-7:health.y-5;
            float floor=health==null?74:FieldOverlayTop;
            bool beside=health!=null&&tip-h-16<floor;
            bool right=false;
            float y;
            if(beside){
                float leftRoom=health.x-36;
                float rightRoom=limit-health.x-health.w-18;
                bool barBesideHead=health.y+health.h+8>headY;
                right=barBesideHead?anchor>headX:rightRoom>=w||(leftRoom<w&&anchor<640);
                x=right?health.x+health.w+18:health.x-18-w;
                y=health.y;
            }else{
                h=Math.Min(h,tip-floor-16); // compress padding at the apex of a high jump
                y=Math.Max(floor,tip-32-h);
                if(h<36)return;
            }
            float tail=tip-y-h;
            float point=Math.Max(8,Math.Min(w-8,anchor-x));
            float baseX=Math.Max(36,Math.Min(w-36,point+(point>w/2?-30:30)));
            float sideX=right?x-14:x+w-5;
            float sideBase=right?19:0;
            float sideTip=right?0:19;
            void Paper(float left,float top,float width,float height,string color){
                const float c=13;
                Cutout(left,top,width,height,color,c,0,width-c,0,width,c,width,height-c,
                    width-c,height,c,height,0,height-c,0,c);
            }
            void SideTail(string color,float tipX,float tipY,float upper,float lower){
                Cutout(sideX,y+6,19,36,color,tipX,tipY,
                    sideBase,right?upper:lower,sideBase,right?lower:upper);
            }
            int first=marks.Count;
            Paper(x+4,y+5,w,h,speaker==null?Red:Leaf);
            Paper(x,y,w,h,Black);
            if(beside)SideTail(Black,sideTip,0,10,36);
            else Cutout(x,y+h-5,w,tail+5,Black,baseX-19,0,baseX+19,0,point,tail+5);
            Paper(x+4,y+4,w-8,h-8,"FFF0CA");
            if(beside)SideTail("FFF0CA",sideTip+(right?5:-5),7,14,31);
            else Cutout(x,y+h-6,w,tail+1,"FFF0CA",baseX-14,0,baseX+13,0,point+(baseX>point?7:-7),tail-2);
            for(int i=first;i<marks.Count;i++)marks[i].balloon=true;
            Box(x+12,y,w-24,h,null,line,23,Black);
            marks[marks.Count-1].spokenText=speech;
        }

        void Button(int x,int w,string caption,string key,string color=Red)
            =>Box(x,646,w,52,color,caption,20,Cream,key);
        void Pose(float x,int pose,bool flip=false){
            if(!playerGroup)x=LockedX(x);
            Head(x+(flip?-22:22),388);
            switch(pose){
                case 0:Art("poses",x,612,224,44,15,432,499,flip);break;
                case 1:Art("poses",x,612,224,548,16,938,499,flip);break;
                case 2:Art("poses",x,612,224,1059,16,1444,499,flip);break;
                case 3:Art("poses",x,612,224,544,529,941,1011,flip);break;
                case 4:Art("action",x,612,224,33,662,545,1220,flip);break;
                case 5:Art("action",x,612,224,658,663,1215,1220,flip);break;
            }
        }
        void Player(SliceGame g){
            if(g.UpperFlight){
                Blot(g.X,547-g.Height,77,"E9A64C28");
                Blot(g.X,547-g.Height,55,"FFD78E33");
            }
            int start=marks.Count;
            playerGroup=true;PlayerPose(g);playerGroup=false;
            float shift=LockedX(g.X)-g.X;
            for(int i=start;i<marks.Count;i++){
                marks[i].y-=g.Height;
                marks[i].x+=shift;
            }
            ScaleArt(start,g.X,612-g.Height,g.FigureScale,g.Chapter==7);
            FlightInk(g);
            // The rear sleeve is drawn before the body, but is not the head anchor.
            var body=marks[start];
            for(int i=start;i<marks.Count;i++){
                if(marks[i].art is "torso" or "poses" or "run" or "action" or "slide366"){
                    body=marks[i];
                    if(!g.Sliding||body.h>75*g.FigureScale)break;
                }
            }
            Head(LockedX(g.X)+g.Facing*g.FigureScale*(g.Sliding?44:23),g.Flying?612-256*g.FigureScale-g.Height:g.Sliding?Math.Min(body.y,612-146*g.FigureScale-g.Height):Math.Min(body.y,612-224*g.FigureScale-g.Height));
        }
        void PlayerPose(SliceGame g){
            if(g.Flying){
                // Keep the complete print together during the throw.
                Art("run",g.X,612,236,1024,0,1536,512,g.Facing<0);
                Anchor(.5f,.5f,g.X,494,g.UpperFlight?-17:-39);
                return;
            }
            if(g.Chapter>=6&&LinePose(g))return;
            float x=g.X;bool f=g.Facing<0;
            if(!g.Grounded&&!g.Sliding){
                // The old action cell includes an obrez; it must not appear when
                // the held item is empty or a different weapon. Use the clean
                // full unarmed print, or the aiming layers for an equipped weapon.
                if(g.Flow.Selected.Length>0)PointerPose(g);
                else Art("run",x,612,236,1024,0,1536,512,f);
                return;
            }
            if(g.Switching){Pose(x,3,f);return;}
            if((g.Tracking||g.Flash||g.ShotLeft>0||g.Reloading||g.Running&&g.EarlyControls)&&!g.Sliding&&g.Flow.Selected!=""){PointerPose(g);return;}
            if(g.Sliding){
                float t=1-Unit(g.SlideTime/.35f);
                var (l,top,r,b,h)=t switch {
                    <.15f=>(50,60,680,469,165),
                    <.48f=>(750,110,1515,468,133),
                    <.8f=>(27,600,733,963,129),
                    _=>(850,545,1370,980,176)
                };
                Art("slide366",x,612,h,l,top,r,b,f);
                for(int i=0;i<5;i++){
                    float px=x-g.Facing*(88+19*i+26*t);
                    Stroke(px,605-i%3*8,px-g.Facing*(13+5*i),603-i%3*9,3,"D4B08ABC");
                }
                return;
            }

            if(!g.Running){
                if(g.Flow.Selected=="mosin")Art("poses",x,612,224,38,528,492,1019,f);
                else Pose(x,g.Flow.Selected=="pistol"?1:g.Flow.Selected==""?0:2,f);
                return;
            }
            if(g.Flow.Selected==""){
                int frame=(int)(g.Time*10)%6;
                int col=frame%3*512,row=frame/3*512;
                Art("run",x,612,236,col,row,col+512,row+512,f);
                return;
            }
            CarryStride(g);
        }

        // Align the head and the planted boot in each original print. Frames 3 and 7 are airborne.
        static readonly int[][] bootLine={
            new[]{430,427,429,400,438,430,437,419},
            new[]{421,424,424,383,432,429,428,397},
            new[]{427,427,427,387,430,432,431,410}
        };
        static readonly int[] strideLift={0,0,0,22,0,0,0,16};

        static readonly (int x,int y)[] sideGrip={
            (367,156),(347,172),(374,136),(371,151),(363,151),(333,162),(364,169),(375,124)
        };

        void CarryStride(SliceGame g)
        {
            int kit=g.Flow.Selected=="pistol"?1:g.Flow.Selected=="mosin"?2:0;
            string atlas=kit==1?"rushside":kit==2?"rushlong":"rushshort";
            int frame=(int)(g.Stride/40);
            if(g.MovingBackwards)frame=7-frame;
            int l=frame%4*443, t=frame<4?0:444;
            float scale=kit==1?.536f:.521f;
            float offset=kit==2?-8:-16;
            int bottom=bootLine[kit][frame];
            Art(atlas,g.X+(g.Facing<0?-offset:offset),612-strideLift[frame],
                bottom*scale,l,t,l+443,t+bottom,g.Facing<0);
            if(kit==1){
                // rushside is a bare-fist print. Follow the moving front knuckles.
                var (px,py)=sideGrip[frame];
                float gripX=g.X+g.Facing*(offset+(px-221.5f)*scale);
                float gripY=612-strideLift[frame]-(bottom-py)*scale;
                HeldPrint(g,g.Facing<0,612,(gripX,gripY));
            }
        }

        void Poster(){
            Art("cover",640,720,720,width:1280);
            // Also used on the loading screen in Games1/Web/player.html.
            Art("sporebreak",1195,322,170,width:170);
            Art("sporebreak",1023,242,196,flip:true,width:196);
        }

        void Paint(SliceGame g){
            if(g.InVault){VaultView(g);return;}
            string id=g.Id;int n=g.Beat;
            bool hall=id.StartsWith("01",StringComparison.Ordinal);
            if((id=="01.01" && g.Time<1.6f) || (id=="01.11" && n==1)){
                Poster();
                return;
            }
            if(g.Chapter>=9){LastView(g);return;}
            if(g.Chapter>=6)LineView(g);else if(g.Chapter==5)RoofView(g);else Panorama(g);
            RestoreWorld(g);
            if(!g.FieldAction){Box(0,626,1280,94,Black);Box(0,622,1280,4,Gold);
                Box(0,20,105,44,Red,id,22);}
            if(g.OnRoad){Route(g);return;}
            if(!g.Arena && !g.Flow.Done)castStart=marks.Count;
            if(g.Chapter==3){Exhibition(g);return;}
            if(g.Chapter>=6){LineStory(g);return;}
            if(g.Chapter==5){RoofStory(g);return;}
            if(g.Chapter==4){Station(g);return;}
            Box(105,20,287,44,Black,hall?"I   /   МАВЗОЛЕЙ":"II   /   КРАСНАЯ ПЛОЩАДЬ",18);
            if(hall)Hall(g,id,n);else Square(g,id,n);
            if(g.AtIntro&&id!="01.03"){
                // The opening date and sleeping figure lead the first shot. Keep
                // the optional chapter shortcuts available, but secondary.
                string shortcutInk=id=="01.01"?"D6BC93":Gold;
                string shortcutPaper=id=="01.01"?"29231F":Black;
                Box(693,20,174,44,shortcutPaper,"Глава II",17,shortcutInk,"chapter2");
                Box(874,20,174,44,shortcutPaper,"3   /   Глава III",17,shortcutInk,"chapter3");
                Box(1055,20,205,44,shortcutPaper,"4   /   Глава IV",17,shortcutInk,"chapter4");
            }
            if(g.Flow.Done){
                Talk("ПОБЕДА","Вы выиграли. Можете скачать другую игру.");
                Button(465,350,id=="01.04"?"Покинуть этот мир":"Вернуться в Мавзолей",id=="01.04"?"home":"restart");return;
            }
            if(id=="01.03"){castEnd=marks.Count;SandwichChoice();return;}
            if(id=="02.09"){
                if(g.Flow.FoundSecret)Button(30,242,"E    /    В чайную","secret","584131");
                Button(295,228,"Q    /    Смена","switch","584131");
                Button(545,226,"F    /    Атака","fire","584131");
            }else{
                Box(20,636,600,72,null,id switch{
                    "01.06" when n==2=>g.Time<1.4f?"ПОДОЙТИ К ОБРЕЗУ":"ПОЛУЧЕНО    /    ОБРЕЗ",
                    "01.11"=>"",
                    "02.06"=>"ПОЛУЧЕНО    /    ПАРАБЕЛЛУМ",
                    "02.08"=>"НОВАЯ ЦЕЛЬ    /    СПАСТИ ВСЕХ!",
                    _=>"КОММУНИСТЫ ПРОТИВ… ПЛЕСЕНИ"
                },17,Gold);
            }
        }
        void Hall(SliceGame g,string id,int n){
            if(id=="01.01"||id=="01.02"||id=="01.03"||id=="01.04")Art("sleep",135,555,49,81,156,1454,426);
            if(id=="01.02"||id=="01.03"){
                // The guard hesitates at the slab, then recoils at the first reply.
                float step=id=="01.03"?1:n==2?Unit(g.Time/.23f):0;
                float enter=n==0&&id=="01.02"?1-Unit(g.Time/.64f):0;
                float x=350+65*enter*enter+53*step*(2-step);
                ContactShadow(x,80);
                Art("officer",x,612-8*(float)Math.Sin(step*Math.PI),235,170,13,598,712);
            }
            switch(id){
                case "01.01":
                    Box(351,161,578,5,Gold);
                    Box(351,166,578,79,Black,"Москва. Мавзолей Ленина.",35);
                    Box(351,245,578,50,Black,"1928 годъ от Рождества Христова",24,Gold);break;
                case "01.02":
                    Head(36,510);
                    Talk(n==2?"ЛЕНИН":"ВОЕННЫЙ",n==0?"Екарный бабай, страшно.":n==1?"Вставайте!":"Поднимите мне веки.");break;
                case "01.05":
                    if(n==0)Art("sleep",135,555,85,90,517,1453,988);else Pose(316,0);
                    Art("officer",n==0?507:667,612,237,767,10,1295,714,n==2);
                    Talk(n==1?"ЛЕНИН":"ВОЕННЫЙ",n==0?"Ааай, черт, получилось!":n==1?"Нахрен меня разбудили, я же норм спал.":"Лучше один раз увидеть, чем сто, сука, раз услышать. Идём.");break;
                case "01.06":
                    CarEntrance(n,g.Time,g.PickupPan);break;
                case "01.07":case "01.08":case "01.09":case "01.10":
                    Pose(400,2);
                    if(id=="01.07"||id=="01.08")Art("officer",id=="01.07"?775:940,612,233,767,10,1295,714,id=="01.08");
                    else if(id=="01.09"&&g.Time<1.10f){
                        Art("officer",907,612,230,767,10,1295,714);
                        Talk("ВОЕННЫЙ","А-а-а-а, сыкотно!");
                    }else{
                        Art("officer",907,612,230,1518,83,2081,708);
                        if(id=="01.09"){
                            float spread=Unit((g.Time-1.1f)/1.45f);
                            for(int i=0;i<12;i++){
                                float radius=Unit(spread*2-i/7f);
                                if(radius<=0)continue;
                                float dx=(i%2==0?1:-1)*(12+i*14);
                                Blot(907+dx,610-i%3*3,16*radius,"42522B");
                                Blot(907+dx,606-i%3*3,9*radius,"9DA744");
                            }
                        }
                    }
                    if(id=="01.07"&&n==0)Talk("ЛЕНИН","Ах ты, бродяга, смертный прыщ!");
                    if(id=="01.08")Talk(n==0?"ЛЕНИН":"ВОЕННЫЙ",n==0?"Что за мазафака тут происходит? Что ты хотел показать?":"Пойдём, пойдём...");
                    if(id=="01.10")Talk(n==0?"ПЛЕСНЕВЫЙ ВОЕННЫЙ":"ЛЕНИН",n==0?"Я хотел показать, как ты сдохнешь!":"Сильное заявление. Проверять я его, конечно, не буду.");
                    break;
                case "01.11":
                    GroundBlood(g,true);
                    Pose(400,g.ShotLeft>0?4:2);
                    if(g.Time<OfficerBurstEnd){
                        Art("officer",907,612,230,1518,83,2081,708);
                        if(g.Time>=OfficerBurstStart)PrintBurst(g.Time-OfficerBurstStart,1,612,17,1.35f);
                    }
                    break;
            }
        }
        void Square(SliceGame g,string id,int n){
            if(id=="02.01"){
                Pose(255,2);
                if(n==0)Talk("ГЛАВА II · ЖИЗНЬ ПО КАПЛЕ","Ленин долго лежал. У него чудовищное похмелье и обезвоживание.");
                else if(n<3)Talk("ЛЕНИН",n==1?"Сколько я проспал?":"Ядрёная же эта самогонка.");
                else{
                    Box(398,104,688,214,Black);
                    Box(410,115,664,35,Red,"ЦЕЛИ",23,Cream);
                    string[] objectives={"Разобраться, что происходит","Выжить","Не плакать"};
                    for(int i=0;i<objectives.Length;i++)if(g.Time>=i*1.05f)
                        Box(422,162+i*48,640,40,"42352B",(i+1)+".  "+objectives[i],22,Gold);
                }
                return;
            }
            if(id=="02.09"){
                Peek(929,490,g.Time);
                Player(g);return;
            }
            if(!stopX.HasValue)Art("squarecast",1040,597,411,68,642,532,1230);
            Art("bender",750,609,180,width:360);
            Player(g);
            if(id=="02.04")Talk("ИЗ-ЗА КИОСКА","Хр-р-р…");
            if(id=="02.05")Talk("СО СКАМЬИ","Я дам вам парабеллум.");
            if((id=="02.06"&&n==0)||id=="02.07"){
                QuarryMap(id=="02.07");
            }
            if(id=="02.06"&&n==1)Talk("ЛЕНИН","А деньги где, мазафака?");
            if(id=="02.08")StoryLine("02.08",0);
        }
    }
}
