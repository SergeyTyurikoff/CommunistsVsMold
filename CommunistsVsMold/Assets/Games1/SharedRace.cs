using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    // One session owns one arcade world. The story world is not created or advanced
    // for this mode, so none of its single-hero script or profile is touched.
    public sealed partial class GameSession
    {
        internal SharedRaceWorld SharedRace {get;private set;}
        GameSession(CampaignData campaign,bool shared,bool square){
            if(!shared||Array.Find(campaign.scenes,s=>s.id==(square?"02.08":"06.01"))==null)
                throw new ArgumentException("Shared race scene missing");
            data=campaign;
            Screen=null;
            SharedRace=new SharedRaceWorld(square);
        }
        internal static GameSession StartSharedRace(CampaignData campaign,bool square=false)=>new GameSession(campaign,true,square);
        internal void RestartSquare(){if(SharedRace?.Square==true)SharedRace=new SharedRaceWorld(true);}
        internal void LeaveSquare(){
            if(SharedRace?.Square!=true)return;
            SharedRace=null;
            Show("home","squareDuo");
        }
    }

    internal struct SharedRaceInput
    {
        internal int Axis;
        internal bool Run,Jump,Strike;
    }

    // Local arcade pilot based on the opening stretch of 06.01, not a second
    // copy of the campaign. One clock, one enemy roster, one gate and camera.
    internal sealed partial class SharedRaceWorld
    {
        internal const string Flag="-games1-shared-race";
        internal const int Length=6200, Leash=720, Limit=240, FinishMargin=180;
        const float TickSeconds=1f/60, RespawnSeconds=2.2f;
        const int AttackPower=2;
        static readonly int[] GateEnds={1740,3000,4500,Length};
        static readonly int[] GateStarts={0,1740,3000,4500};
        static readonly int[][] SpawnPositions={
            new[]{735,900,1210,1390,1560},new[]{1880,2260,2465,2640,2770},
            new[]{3290,3480,3700,4120,4300},new[]{4580,4780,5030,5480,5810,6080}};
        internal static bool TryLaunch(string[] args,bool manual,bool split,out bool launch){
            launch=false;
            for(int i=1;i<args.Length;i++){
                string arg=args[i],normalized=arg.StartsWith("--",StringComparison.Ordinal)?arg.Substring(1):arg;
                if(!normalized.Equals(Flag,StringComparison.OrdinalIgnoreCase)&&!normalized.StartsWith(Flag+"=",StringComparison.OrdinalIgnoreCase))continue;
                if(arg!=Flag||launch)return false;
                launch=true;
            }
            if(!launch)return true;
            if(manual||split)return false;
            foreach(string arg in args){
                string normalized=arg.StartsWith("--",StringComparison.Ordinal)?arg.Substring(1):arg;
                if(normalized.Equals("-games1-check",StringComparison.OrdinalIgnoreCase)||
                    normalized.StartsWith("-games1-check=",StringComparison.OrdinalIgnoreCase))return false;
            }
            return true;
        }

        internal sealed class Hero
        {
            internal readonly int Id;
            internal float World,Height,Velocity,Life=100,Attack,Hit,Respawn,Stride;
            internal int Facing=1, Damage,Kills,JointKills,Deaths,FinishBonus;
            internal float? FinishedAt;
            internal bool Moving,Vertical;
            internal float Flight,Launch,LaunchHeight;
            internal bool Flying=>Flight>0;
            internal bool Alive=>Life>0;
            internal int Score=>Math.Max(0,Damage*4+Kills*30+JointKills*15+FinishBonus-Deaths*30);
            internal Hero(int id,float world){Id=id;World=world;}
        }
        internal sealed class Enemy
        {
            internal readonly SliceGame.Foe Body;
            internal readonly int Wave,BaseHp,BaseContact,Contact;

            internal float Guard;
            internal bool Giant,Upper;
            internal Hero Victim;
            internal int Side;
            internal Enemy(int wave,int x,int style){
                Wave=wave;Body=new SliceGame.Foe(x,style);
                BaseHp=Body.MaxHealth;
                Body.Health=Body.MaxHealth=BaseHp+(BaseHp+1)/2+1;
                BaseContact=style==SliceGame.Foe.Brute?12:8;
                Contact=BaseContact+BaseContact/2;
            }
        }
        internal readonly Hero Left=new Hero(1,220), Right=new Hero(2,340);
        internal readonly List<Enemy> Enemies=new List<Enemy>();
        int steps,wave;
        float remainder;
        bool leftJump,rightJump,paused;
        internal float Elapsed=>Math.Min(Limit,steps/60f);
        internal bool Paused {
            get=>paused;
            set{paused=value;remainder=0;leftJump=rightJump=false;}
        }
        internal bool Ended {get;private set;}
        internal int Wave=>wave;
        internal int Defeated {get;private set;}
        internal int Gate=>wave<GateEnds.Length?GateEnds[wave]:Length;
        internal int Leader=>Right.Score.CompareTo(Left.Score);
        internal float Camera=>Math.Max(0,Math.Min(Length+FinishMargin-1280,(Left.World+Right.World)*.5f-640));
        internal SharedRaceWorld(bool square=false){
            Square=square;
            if(square){PopulateSquare();return;}
            for(int w=0;w<SpawnPositions.Length;w++)
                for(int i=0;i<SpawnPositions[w].Length;i++){
                    int x=SpawnPositions[w][i];
                    int style=(w+i)%5==4?SliceGame.Foe.Brute:(w+i)%3==2?SliceGame.Foe.Courier:i%2;
                    Enemies.Add(new Enemy(w,x,style));
                }
        }
        internal void Step(float dt,SharedRaceInput left,SharedRaceInput right){
            if(Paused||Ended||!(dt>0)||float.IsInfinity(dt))return;
            leftJump|=left.Jump;rightJump|=right.Jump;
            remainder+=Math.Min(.25f,dt);
            while(remainder>=TickSeconds&&!Ended){
                remainder-=TickSeconds;steps++;
                left.Jump=leftJump;right.Jump=rightJump;leftJump=rightJump=false;
                Tick(left,right);
            }
        }
        static float Clamp(float x,float min,float max)=>Math.Max(min,Math.Min(max,x));
        void Move(Hero h,Hero other,SharedRaceInput input){
            h.Attack=Math.Max(0,h.Attack-TickSeconds);
            h.Hit=Math.Max(0,h.Hit-TickSeconds);
            h.Moving=false;
            if(h.FinishedAt.HasValue)return;
            if(h.Flying){FlightStep(h);return;}
            if(!h.Alive){
                h.Respawn=Math.Max(0,h.Respawn-TickSeconds);
                if(h.Respawn>0)return;
                float floor=wave<GateStarts.Length?GateStarts[wave]:GateStarts[3];
                float spawn=Clamp(other.World-100,floor-80,Gate-80);
                h.World=Clamp(spawn,0,Length);h.Height=0;h.Velocity=0;h.Life=100;h.Hit=1.6f;
                return;
            }
            int axis=Math.Sign(input.Axis);
            if(axis!=0)h.Facing=axis;
            float ground=Ground(h.World);
            if(input.Jump&&h.Height==ground)h.Velocity=ground<0?675:510;
            h.Height=Math.Max(ground,h.Height+h.Velocity*TickSeconds);
            h.Velocity=h.Height>ground?h.Velocity-1260*TickSeconds:0;
            float old=h.World;
            h.World=Clamp(h.World+axis*(input.Run?390:290)*TickSeconds,80,Gate);
            if(h.Height<0&&Ground(h.World)==0)h.World=old;
            h.Moving=Math.Abs(h.World-old)>.01f;
            if(h.Moving)h.Stride=(h.Stride+Math.Abs(h.World-old))%240;
        }
        // Both candidate positions are evaluated before imposing a shared-camera
        // leash. If one player stands still the other cannot drag them.
        void Tether(float oldL,float oldR){
            float delta=Left.World-Right.World;
            if(Square&&(Left.Flying||Right.Flying))return;
            float limit=Square?Math.Max(Leash,Math.Abs(oldL-oldR)):Leash;
            if(Math.Abs(delta)<=limit)return;
            Hero lead=delta>0?Left:Right,trail=delta>0?Right:Left;
            float oldLead=delta>0?oldL:oldR,oldTrail=delta>0?oldR:oldL;
            float over=Math.Abs(delta)-limit;
            float ahead=Math.Max(0,lead.World-oldLead),behind=Math.Max(0,oldTrail-trail.World);
            float sum=ahead+behind,share=sum>0?ahead/sum:.5f;
            lead.World=Clamp(lead.World-over*share,80,Gate);
            trail.World=Clamp(trail.World+over*(1-share),80,Gate);
        }
        Enemy Target(Hero h,SharedRaceInput input){
            if(!h.Alive||h.Flying||h.FinishedAt.HasValue||!input.Strike||h.Attack>0)return null;
            h.Attack=.32f;if(Square)Shots++;
            Enemy target=null;float best=340;
            foreach(var e in Enemies){
                if(e.Wave!=wave||e.Body.Health<=0||!e.Body.Active)continue;
                float dx=e.Body.World-h.World;
                if(dx*h.Facing< -30||Math.Abs(dx)>best||h.Height>155)continue;
                target=e;best=Math.Abs(dx);
            }
            return target;
        }
        // Resolve two simultaneous intents on the very same health value. The
        // enemy's death transition happens only once; equal-frame finish is joint.
        void Resolve(Enemy target,bool left,bool right){
            if(target==null||target.Body.Health<=0)return;
            int before=target.Body.Health;
            int amount=Math.Min(before,AttackPower*((left?1:0)+(right?1:0)));
            int l=left?amount:0,r=right?amount:0;
            if(left&&right){
                l=amount/2;r=amount-l;
                if((steps&1)==0){int swap=l;l=r;r=swap;}
            }
            Left.Damage+=l;Right.Damage+=r;
            target.Body.Health-=amount;
            target.Body.Stagger=.12f;
            if(target.Body.Health>0)return;
            Defeated++;
            if(left&&right){Left.JointKills++;Right.JointKills++;}
            else if(left)Left.Kills++;else Right.Kills++;
            target.Body.Fall=.24f;
        }
        Hero Closest(Enemy enemy,int index){
            bool a=Left.Alive&&!Left.Flying&&!Left.FinishedAt.HasValue,b=Right.Alive&&!Right.Flying&&!Right.FinishedAt.HasValue;
            if(!a&&!b)return null;if(!a)return Right;if(!b)return Left;
            float l=Math.Abs(Left.World-enemy.Body.World),r=Math.Abs(Right.World-enemy.Body.World);
            return l==r?((index&1)==0?Left:Right):l<r?Left:Right;
        }
        void Hurt(Hero hero,Enemy enemy){
            if(!hero.Alive||hero.Hit>0||hero.Height>65)return;
            hero.Life=Math.Max(0,hero.Life-enemy.Contact);
            hero.Hit=.78f;
            if(hero.Alive)return;
            hero.Deaths++;hero.Respawn=RespawnSeconds;
            hero.Moving=false;hero.Velocity=hero.Height=0;
        }
        void StepEnemies(){
            for(int i=0;i<Enemies.Count;i++){
                var e=Enemies[i];var b=e.Body;
                if(b.Health<=0){b.Fall=Math.Max(0,b.Fall-TickSeconds);continue;}
                if(e.Wave!=wave)continue;
                if(e.Giant){StepGiant(e,i);continue;}
                Hero player=Closest(e,i);
                if(player==null)continue;
                float diff=player.World-b.World;
                b.Active|=Math.Abs(diff)<620;
                if(!b.Active)continue;
                b.Direction=diff<0?-1:1;
                b.Stagger=Math.Max(0,b.Stagger-TickSeconds);
                e.Guard=Math.Max(0,e.Guard-TickSeconds);
                if(Math.Abs(diff)>64){
                    float speed=b.Style==SliceGame.Foe.Brute?112:168;
                    float travel=Math.Min(Math.Abs(diff)-64,speed*TickSeconds);
                    if(b.Stagger<=0){
                        b.World=Clamp(b.World+Math.Sign(diff)*travel,GateStarts[e.Wave]+45,GateEnds[e.Wave]-45);
                        b.Travel+=travel;
                    }
                    b.Windup=0;
                }else if(e.Guard<=0){
                    if(b.Windup<=0)b.Windup=.28f;
                    b.Windup-=TickSeconds;
                    if(b.Windup<=0){Hurt(player,e);e.Guard=.65f;b.Windup=0;}
                }
            }
        }
        void Tick(SharedRaceInput left,SharedRaceInput right){
            float oldL=Left.World,oldR=Right.World;
            bool flight=Left.Flying||Right.Flying;
            Move(Left,Right,left);Move(Right,Left,right);
            if(!flight)Tether(oldL,oldR);
            StepEnemies();
            if(Square)FrameSquare();
            var l=Target(Left,left);var r=Target(Right,right);
            if(l!=null&&ReferenceEquals(l,r))Resolve(l,true,true);
            else{Resolve(l,true,false);Resolve(r,false,true);}
            if(wave<GateEnds.Length&&Enemies.TrueForAll(e=>e.Wave!=wave||e.Body.Health<=0))wave++;
            if(wave==GateEnds.Length){
                bool lFinish=Left.Alive&&!Left.FinishedAt.HasValue&&Left.World>=Length-1;
                bool rFinish=Right.Alive&&!Right.FinishedAt.HasValue&&Right.World>=Length-1;
                bool first=!Left.FinishedAt.HasValue&&!Right.FinishedAt.HasValue;
                if(lFinish){Left.FinishedAt=Elapsed;Left.FinishBonus=first?(rFinish?50:100):0;}
                if(rFinish){Right.FinishedAt=Elapsed;Right.FinishBonus=first?(lFinish?50:100):0;}
            }
            Ended=Left.FinishedAt.HasValue&&Right.FinishedAt.HasValue||steps>=Limit*60;
        }
    }

    public sealed partial class SliceStage
    {
        internal static List<StageMark> SharedRaceFrame(SharedRaceWorld world){
            var stage=new SliceStage();
            if(world.Square)return stage.SquareFrame(world);
            float camera=world.Camera,shift=(camera*.48f)%1280;
            stage.Art("wagon",640-shift,720,720,width:1280);
            if(shift>0)stage.Art("wagon",1920-shift,720,720,width:1280);
            foreach(var enemy in world.Enemies){
                var foe=enemy.Body;float x=foe.World-camera;
                if(x< -140||x>1420||enemy.Wave>world.Wave||foe.Health<=0)continue;
                stage.EnemyFrame(foe,x,foe.Direction<0,foe.Style==SliceGame.Foe.Brute?198:158);
                stage.Box(x-44,406,88,9,Black);
                stage.Box(x-43,407,86f*foe.Health/foe.MaxHealth,7,Red);
                if(foe.Windup>0)stage.Box(x-17,376,34,26,Gold,"!",18,Black);
            }
            foreach(var hero in new[]{world.Left,world.Right}){
                float x=hero.World-camera,foot=612-hero.Height;
                string ink=hero.Id==1?"F8CB72":"83D7E2",paper=hero.Id==1?"56372B":"244A3B";
                if(hero.Alive){
                    if(hero.Height>0)stage.Art("action",x,foot,188,672,66,1095,493,hero.Facing<0);
                    else if(hero.Moving){
                        int frame=(int)(hero.Stride/40)%6,col=frame%3*512,row=frame/3*512;
                        stage.Art("run",x,foot,200,col,row,col+512,row+512,hero.Facing<0);
                    }else stage.Art("run",x,foot,200,0,0,512,512,hero.Facing<0);
                    stage.marks[stage.marks.Count-1].artTint=ink;
                    if(hero.Hit>0&&hero.Hit<.78f)stage.marks[stage.marks.Count-1].transparency=.25f;
                    if(hero.Attack>.24f)stage.Box(x+hero.Facing*95-18,foot-120,36,22,Gold,"✦",20,Black);
                }
                float labelX=hero.Id==1?x-64:x+8;
                if(Math.Abs(world.Left.World-world.Right.World)>100)labelX=x-28;
                stage.Box(labelX,Math.Max(156,foot-237),56,29,paper,hero.Alive?"P"+hero.Id:"↻"+hero.Id,18,ink);
                stage.Box(labelX,Math.Max(185,foot-208),56,5,Black);
                stage.Box(labelX,Math.Max(185,foot-208),56*hero.Life/100,5,ink);
                if(!hero.Alive)stage.Box(x-44,565,88,36,paper,$"{hero.Respawn:F1} c",18,ink);
            }
            float gate=world.Gate-camera;
            if(gate>0&&gate<1280){
                stage.Box(gate-5,160,10,454,Gold);
                stage.Box(gate-145,150,145,32,Black,world.Wave==4?"ФИНИШ":"ЗАСЛОН",17,Gold);
            }
            string leader=world.Leader<0?"Игрок 1":world.Leader>0?"Игрок 2":"Ничья";
            stage.Box(0,0,1280,49,Black,(world.Ended?"ИТОГ: ":world.Paused?"ПАУЗА · ":"ОБЩИЙ ВАГОН · ")+leader+
                $"  |  {Math.Max(0,SharedRaceWorld.Limit-(int)world.Elapsed)} c  |  Враги {world.Defeated}/{world.Enemies.Count}",25);
            void Readout(SharedRaceWorld.Hero h,int x,string paper,string color){
                string state=h.FinishedAt.HasValue?$"Финиш {h.FinishedAt.Value:F1}с":h.Alive?$"HP {(int)h.Life}":"Возврат";
                stage.Box(x,53,624,65,paper,$"P{h.Id}  •  {h.Score} очков  ·  {state}\nУрон {h.Damage} / Убито {h.Kills} / Совместно {h.JointKills} / Падений {h.Deaths}",18,color);
            }
            Readout(world.Left,8,"56372B","F8CB72");Readout(world.Right,648,"244A3B","83D7E2");
            stage.Box(0,628,1280,92,Black,world.Ended?"F2/START — новый заезд  •  Закройте окно для выхода":
                "P1: A/D • W/ПРОБЕЛ • F   |   P2: ←/→ • ↑/ENTER • правый CTRL\nSHIFT — бег   •   ESC/START — пауза   •   Расчистите заслоны и дойдите до финиша",19);
            return stage.marks;
        }
    }
}
