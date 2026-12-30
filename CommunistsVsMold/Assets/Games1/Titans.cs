using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal sealed class Titan
        {
            internal readonly bool Upper;
            internal readonly float Home;
            internal float At, Wind, Recovery, Wound;
            internal bool Luring;
            internal readonly int MaxHp;
            internal int Hp;
            internal Titan(float x,bool upper,int health){Home=At=x;Upper=upper;Hp=MaxHp=health;}
            internal float Reach=>Upper?212:278;
            internal float Swing=>Math.Max(0,(Recovery-1.42f)/.28f);
        }
        Titan bruiser,miner,murinoTitan;
        internal bool InVault {get;private set;}
        internal Titan Giant => !OnRoad || InDrain ? null :
            Id=="02.08" ? (InVault?miner:bruiser) : Id=="10.03" && !InVault ? murinoTitan : null;
        internal int Slams,Collapses;
        internal bool TitanAimsAtGrate => Giant is { Upper: false, Hp: > 0 } t &&
            HasStationPit && !StationPitOpen && t.At - t.Reach <= PitRight && t.At >= PitRight;

        void ResetTitans(){
            ResetVault();
            bruiser=new Titan(13060,false,24);
            miner=new Titan(1690,true,28);
            murinoTitan=new Titan(MurinoEnd-445,true,36);
        }

        bool TitanShot(){
            var t=Giant;
            if(t==null||t.Hp<=0||Math.Abs(t.At-WorldX)>RoadReach+65)return false;
            float x=t.At-CameraX;
            if(x<0||x>1280||!InLine(x,126,117)||(!aimed&&LaunchY<117))return false;
            bool weak=aimed?(InLine(x,73,125,0,244)||InLine(x,43,333,0,403)):LaunchY>=333&&LaunchY<=403;
            Emit(X,x,true);
            if(!aimed)ImpactY=weak?365:487;
            SpendRound();flash=ShotHold;
            SmashAlongShot();
            HitTitan(t,RoadPower*(weak?3:1),ImpactY,Facing);
            return true;
        }

        void HitTitan(Titan t,int power,float y,int facing){
            t.Hp=Math.Max(0,t.Hp-power);
            t.Wound=.22f;
            if(!SuppressBlood){
                Blood.Spill(t.At,612-y,facing,ShotNumber,t.Hp==0);
                Blood.Lens.Burst(t.At-CameraX,y+CameraLift,facing,ShotNumber,t.Hp==0);
                if(t.Hp==0)Blood.SplashAtFeet(t.At,0,facing);
            }
            if(t.Hp==0){
                t.Wind=0;
                Collapses++;
                Reward(6);
                Defeated++;
                MarkMove("ВЕЛИКАН   +6 мон.",1.3f);
            }
        }

        void TickTitan(float dt){
            var t=Giant;
            if(t==null||Lost)return;
            t.Wound=Math.Max(0,t.Wound-dt);
            if(t.Hp==0)return;
            float gap=t.At-WorldX;
            if(t.Recovery>0){t.Recovery=Math.Max(0,t.Recovery-dt);return;}
            if(t.Wind==0){
                bool grateRoute=!t.Upper&&HasStationPit&&!StationPitOpen;
                if(grateRoute&&gap>t.Reach&&gap<650&&Height<162)t.Luring=true;
                if(gap>t.Reach){
                    float stop=grateRoute&&t.Luring?PitRight+148:t.Home-88;
                    if(gap<(t.Luring?880:650)&&t.At>stop)
                        t.At=Math.Max(stop,t.At-dt*(grateRoute&&t.Luring?265:48));
                    gap=t.At-WorldX;
                }
                if(gap>t.Reach||gap<0)return;
            }
            t.Wind+=dt/.82f;
            if(t.Wind<1)return;
            t.Wind=0;t.Recovery=1.70f;
            Slams++;
            float center=t.At-t.Reach/2;
            bool pit=false;
            bool grate=TitanAimsAtGrate;
            DamageEarlySupports(center,498,t.Reach/2,-1,grate?EarlyPitLimit:EarlyDeckLimit,
                grate?new HashSet<Canopy>():null,ref pit);
            if(!t.Upper)HitEnemyLane(t.At-t.Reach,t.At,-72f,162f,4);
            if(gap<0||gap>t.Reach||Height>(t.Upper?202:162)||(!t.Upper&&Sliding)||dash>0)return;
            // Another enemy may have just spent the damage window. Preserve that
            // immunity without letting a stray spore cancel the giant's impulse.
            HurtPlayer(10,false);
            if(!Lost)LaunchTitan(t.Upper);
        }
    }

    public sealed partial class SliceStage
    {
        void DrawTitan(SliceGame g){
            var t=g.Giant;
            if(t==null)return;
            float x=t.At-g.CameraX;
            if(x< -390||x>1670)return;
            if(t.Hp==0){
                if(t.Wound>0)PrintBurst(.22f-t.Wound,-1,612,(int)t.At);
                return;
            }
            TitanPrint(x,612,true,t.Upper,t.Wind,t.Swing,g.Time,t.Wound/.22f);
            if(t.Wind>0){
                Box(x-t.Reach,602,t.Reach,10,Red);
                Box(x-t.Reach,602,t.Reach*t.Wind,6,Gold);
                for(float dx=14;dx<t.Reach;dx+=32)Stroke(x-dx,602,x-dx+9,590,4,Gold);
                Box(Math.Max(14,x-t.Reach-172),g.NoticeVisible?175:141,330,38,Red,t.Upper?"АППЕРКОТ   /   ОТОЙДИ":"ЗАМАХ   /   S  ПОДКАТ",18);
            }
            float label=Math.Max(112,Math.Min(1068,x));
            // Keep the large opponent's health under the HUD and above normal silhouettes.
            float top=112-Math.Min(0,g.CameraLift);
            if(label+102>933&&(g.Contract!=null||g.WaterFlash>0))
                top+=g.Contract!=null&&g.WaterFlash>0?58:16;
            Box(label-102,top,204,31,Black,$"{(t.Upper?"ПРОХОДЧИК":"ГРОМИЛА")}  {t.Hp}/{t.MaxHp}",15,Gold);
            Box(label-98,top+24,196,4,Red);
            Box(label-98,top+24,196f*t.Hp/t.MaxHp,4,Gold);
            if(t.Wound>0)Burst(x,376,25);
        }
    }
}
