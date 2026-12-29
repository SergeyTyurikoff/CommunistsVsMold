using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal readonly GroundInk Blood = new GroundInk();
        // Runtime benchmark switch. Never stored in campaign data or player preferences.
        internal bool SuppressBlood {get;set;}
        // Omit one draw pass only for comparative measurements in the release player.
        internal string InkProbe {get;set;}
        internal const string LostArmLine = "мне нравилась эта рука!!";
        internal float ArmLineLeft, ArmWorld, ArmHeight;
        private Func<float,float,float> inkSupport;
        public sealed partial class Foe { internal bool DetachedArm; }

        static float HallFloor(float x,float y)=>0;

        float InkSupport(float x,float y)
        {
            float floor=RoadSupport(x);
            foreach(var deck in ActiveCanopies)
                if(deck.Solid && deck.Height<=y && deck.Height>floor && deck.Contains(x))
                    floor=deck.Height;
            return floor;
        }

        internal bool ShowsHitBlood(Foe e) =>
            !SuppressBlood && OnRoad && e.Kind == LastKind.Plain && !e.Cloudpants && !e.Dormant && Visible(e);

        void HitBlood(Foe e)
        {
            if (!ShowsHitBlood(e)) return;
            int side=e.World>=WorldX?1:-1;
            int seed=(int)e.World+Chapter*71+e.Health*17;
            bool fatal=e.Health==0;
            Blood.Spill(e.World,612-(e.Top+e.Foot)*.5f,side,seed,fatal);
            Blood.Lens.Burst(e.World-CameraX,(e.Top+e.Foot)*.5f+CameraLift,side,seed,fatal);
            if(fatal)Blood.SplashAtFeet(e.World,612-e.Foot,side);
        }

        void ReleaseArm(Foe e)
        {
            // Reserve a shoulder fragment on forceful humanoid defeats only.
            if(e.DetachedArm||!OnRoad||e.Kind!=LastKind.Plain||e.DeathForce<1f||e.Cloudpants||
               e.Strain!=FoeStrain.None||e.Ceiling||e.Walker||e.Crew||!Visible(e))return;
            e.DetachedArm=true;

            float screenX = e.World - CameraX;
            if (screenX < 0f || screenX > LensInk.ScreenWidth || PanelOpen || Talking || Cinematic ||
                Lost || !Blood.TryArmLine()) return;

            ArmWorld=e.World;
            ArmHeight=e.Top;
            ArmLineLeft=1.65f;
        }

        void InkStep(float dt)
        {
            ArmLineLeft=Math.Max(0,ArmLineLeft-dt);
            if(Blood.Drops.Count>0||Blood.Lens.Count>0)Blood.Tick(dt,inkSupport??=InkSupport);
        }
    }

    public sealed partial class SliceStage
    {
        void GroundBlood(SliceGame game,bool inHall=false)
        {
            float cam=inHall?0:game.CameraX,lift=inHall?0:game.CameraLift;
            bool dense=game.Blood.Drops.Count>=40;
            foreach(var d in game.Blood.Drops)
            {
                float x=d.X-cam,y=612-d.Y;
                if(x < -110||x>1390||y+lift>690)continue;
                float r=d.Radius*Math.Min(1f,(d.Lifetime-d.Age)*2f);
                if(r<.25f)continue;
                if(d.Pool||d.Running){
                    r=Math.Min(19f,r*1.65f);
                    y-=Math.Min(6,r*.35f);
                    float w=r*(d.Running?5.5f:2.65f);
                    if(game.InkProbe=="floor"||x+w<0||x-w>1280||y+lift-r>624)continue;
                    // Settled pools keep their shape and lose the moving highlights.
                    if(d.Pool&&d.Age>(dense?.7f:3f)&&d.VX==0){
                        Box(x-w,y-r*.29f,w*2,r*.58f,"740F17");
                        if(!dense&&r>=10)Box(x-w*.47f,y-r*.4f,w*.92f,r*.26f,"AB1820");
                        continue;
                    }
                    Cutout(x-w,y-r*.46f,2*w,r*.92f,"690E16",0,.45f*r,.5f*w,0,1.6f*w,.1f*r,2*w,.52f*r,1.12f*w,.92f*r,.18f*w,.75f*r);
                    Stroke(x-w*.58f,y-r*.1f,x+w*.68f,y,Math.Max(1.3f,r*.5f),"C30F17");
                    if(r>9)Stroke(x-w*.4f,y-2,x+w*.14f,y-3,1.8f,"FA5731");
                }else{
                    float wake = Math.Min(d.Age, d.Jet ? .075f : .042f);
                    if (wake <= 0f) continue;

                    float tailY = y + d.VY * wake;
                    float tip=x-d.VX*wake;
                    if(game.InkProbe=="jets"||Math.Max(x,tip)+r*2<0||Math.Min(x,tip)-r*2>1280||
                        Math.Min(y,tailY)+lift-r*2>624||Math.Min(y,tailY)+lift<LensInk.HudHeight+3f*r)
                        continue;

                    Stroke(x - d.VX * wake, tailY, x, y, (d.Jet ? 2.45f : 1.65f) * r, "9B111A");
                    if (d.Jet&&(!dense||r>3f))
                        Stroke(x - d.VX * wake * .55f, y + d.VY * wake * .55f, x, y, 1.2f * r, "EB2419");
                    else if (!dense&&r > 2.4f)
                        Box(x - r * .5f, y - r * .5f, r, r, "F14B2A");
                }
            }
        }

        void ArmLine(SliceGame game,StageMark health)
        {
            if(game.ArmLineLeft<=0||game.PanelOpen||game.Talking||game.Lost||!game.OnRoad||
                speech!=null||speakerBanner||game.Cinematic)return;
            // Cut-in portraits and the journal own the speech area.
            foreach(var mark in marks)
                if(!mark.sceneryPrint&&mark.text=="ЛЕНИН")return;
            float x=game.ArmWorld-game.CameraX;
            if(x<0||x>1280)return;
            float tip=Math.Max(232,Math.Min(530,game.ArmHeight+game.CameraLift));
            // Keep the entire bubble, including its tail, above the player's life bar.
            // When the hero is at the ceiling leave space below the bar instead.
            if(health!=null)
                tip=health.y>=204 ? Math.Min(tip,health.y-6) : Math.Max(tip,health.y+144);
            // Single-line balloon: 60 px of paper, 32 of tail, 7 of anchor offset.
            if(streetOverlayBottom>0&&tip<streetOverlayBottom+107){
                tip=streetOverlayBottom+107;
                if(health!=null&&tip>=health.y-6&&tip-99<=health.y+health.h)
                    tip=health.y+144;
            }
            Head(x,tip);
            Talk("ЗАРАЖЁННЫЙ",SliceGame.LostArmLine);
        }
    }

    internal sealed class GroundInk
    {
        private const int Capacity = 64;
        private const float PitBottom = -120f;
        private const float MaxLifetime = 18f;
        private const float MaxStep = 1f / 120f;
        private const float Gravity = 280f;
        private const float TerminalSpeed = 420f;
        private const float MaxPoolRadius = 16f;
        private const int ArmLineOnLoss = 4;
        private int armLosses;

        internal struct Drop
        {
            internal float X, Y, Radius, VX, VY, Age;
            internal bool Pool,Jet;

            internal float Lifetime, PoolRadius;
            internal bool CanRun, Running;
        }

        internal readonly LensInk Lens=new LensInk();
        internal readonly List<Drop> Drops = new List<Drop>(Capacity);

        internal void Clear()
        {
            Lens.Clear();
            Drops.Clear();
            armLosses = 0;
        }

        internal bool TryArmLine() => ++armLosses == ArmLineOnLoss;

        // The impact reaches the feet before the high arc of droplets falls.
        // Leave a pool and send two rivulets in opposite directions along the surface.
        internal void SplashAtFeet(float x,float y,int direction)
        {
            if(Drops.Count>Capacity-3)Drops.RemoveRange(0,Drops.Count-(Capacity-3));
            int heading = Math.Sign(direction);
            for(int i=-1;i<=1;i++)
                Drops.Add(new Drop{
                    X=x,Y=y,VX=i*(i==heading?145f:105f),
                    Radius=i==0?13:5.5f,PoolRadius=i==0?16:9,
                    Lifetime=16,CanRun=true,Pool=i==0,Running=i!=0
                });
        }

        internal void Spill(float x, float y, int direction, int seed, bool heavy)
        {
            if (!IsFinite(x) || !IsFinite(y))
                return;

            uint random = unchecked((uint)seed) ^ 0x9E3779B9u;
            if (random == 0)
                random = 1;

            int count = heavy ? 36 : 13;
            int excess = Drops.Count + count - Capacity;
            if (excess > 0)
                Drops.RemoveRange(0, excess);

            float bias = Math.Sign(direction);
            float power = heavy ? 1.35f : 1f;
            y = Math.Max(PitBottom, y);
            for (int i = 0; i < count; i++)
            {
                bool jet = i % 3 == 1;
                float radius = (1.1f + 1.38f * Next(ref random)) * power;
                float spray = Next(ref random);
                float rise = Next(ref random);
                float vx = (bias * 66f + (spray - .5f) * (jet ? 340f : 168f)) * power;
                float vy = jet ? 295f + rise * 142f : 24f + 118f * rise;
                if (heavy)
                {
                    if (i % 3 == 0)
                    {
                        // Alternate the wide sprays to either side, with a bias away from the hit.
                        float wing = i % 2 == 0 ? -1f : 1f;
                        vx = bias * 55f + wing * (180f + 200f * spray);
                        vy = 86f + 125f * rise;
                    }
                    else
                    {
                        vy = jet ? 535f + 145f * rise : 46f + 145f * rise;
                    }
                }

                Drops.Add(new Drop
                {
                    X = x,
                    Y = y,
                    Radius = radius,
                    Jet = jet,
                    VX = vx,
                    VY = vy,
                    Lifetime = 10f + (MaxLifetime - 10f) * Next(ref random),
                    PoolRadius = radius * 2.2f,
                    CanRun = heavy ? i % 9 == 0 : i % 3 == 0
                });
            }
        }

        internal void Tick(float dt, Func<float, float, float> floor)
        {
            Lens.Tick(dt);
            if (!IsFinite(dt) || dt <= 0f || floor == null || Drops.Count == 0)
                return;

            if (dt >= MaxLifetime)
            {
                Drops.Clear();
                return;
            }

            int steps = (int)Math.Ceiling(dt / MaxStep);
            float step = dt / steps;
            for (int i = 0; i < steps && Drops.Count > 0; i++)
            {
                for (int j = Drops.Count - 1; j >= 0; j--)
                {
                    Drop drop = Drops[j];
                    drop.Age += step;
                    if (drop.Age >= drop.Lifetime)
                    {
                        Drops.RemoveAt(j);
                        continue;
                    }

                    Move(ref drop, step, floor);
                    Drops[j] = drop;
                }

                MergePools(floor);
            }
        }

        private static void Move(ref Drop drop, float dt, Func<float, float, float> floor)
        {
            float nextX = drop.X + drop.VX * dt;
            if (drop.Pool || drop.Running)
            {
                if (SupportAt(floor, drop.X, drop.Y) == drop.Y &&
                    (nextX == drop.X || SupportAt(floor, nextX, drop.Y) == drop.Y))
                {
                    drop.X = nextX;
                    if(drop.Running){
                        // Prefer the downhill edge on stepped terrain. Never flow uphill.
                        float left=SupportAt(floor,drop.X-12,drop.Y);
                        float right=SupportAt(floor,drop.X+12,drop.Y);
                        if(left<right)drop.VX=Math.Min(drop.VX,-56f);
                        if(right<left)drop.VX=Math.Max(drop.VX,56f);
                    }
                    if (drop.Pool)
                    {
                        drop.VX = Slow(drop.VX, 85f * dt);
                        drop.Radius = Math.Min(drop.PoolRadius, drop.Radius + 5f * dt);
                    }
                    else
                    {
                        drop.VX = Slow(drop.VX, 22f * dt);
                        if (drop.VX == 0f)
                            drop.Pool = true;
                        drop.Running = !drop.Pool;
                    }

                    return;
                }

                drop.Pool = false;
                drop.Running = false;
            }

            drop.X = nextX;
            drop.VY = Math.Max(-TerminalSpeed, drop.VY - (drop.Jet?535f:Gravity) * dt);
            float nextY = drop.Y + drop.VY * dt;
            if (drop.VY <= 0f)
            {
                float support = SupportAt(floor, drop.X, drop.Y);
                if (nextY <= support)
                {
                    drop.Jet=false;
                    drop.Y = support;
                    drop.VY = 0f;
                    drop.Running = drop.CanRun && Math.Abs(drop.VX) >= 24f;
                    drop.CanRun = false;
                    drop.Pool = !drop.Running;
                    if(drop.Pool)drop.CanRun=false;
                    drop.VX *= drop.Running ? 0.75f : 0.22f;
                    return;
                }
            }

            drop.Y = nextY;
        }

        private void MergePools(Func<float, float, float> floor)
        {
            for (int i = 0; i < Drops.Count; i++)
            {
                Drop pool = Drops[i];
                if (!pool.Pool)
                    continue;

                for (int j = Drops.Count - 1; j > i; j--)
                {
                    Drop other = Drops[j];
                    if (!other.Pool || other.Y != pool.Y)
                        continue;

                    float distance = other.X - pool.X;
                    float reach = pool.Age>2.5f&&other.Age>2.5f&&pool.VX==0&&other.VX==0
                        ? Math.Min(19f,(pool.Radius+other.Radius)*1.1f)
                        : Math.Min(6f, (pool.Radius + other.Radius) * 0.65f);
                    if (Math.Abs(distance) > reach ||
                        SupportAt(floor, pool.X + distance * 0.5f, pool.Y) != pool.Y)
                        continue;

                    // Keep the older pool's position and expiration time.
                    pool.Radius = CombineRadii(pool.Radius, other.Radius);
                    pool.PoolRadius = CombineRadii(pool.PoolRadius, other.PoolRadius);
                    Drops.RemoveAt(j);
                }

                Drops[i] = pool;
            }
        }

        private static float CombineRadii(float a, float b)
        {
            return Math.Min(MaxPoolRadius, (float)Math.Sqrt(a * a + b * b));
        }

        private static float SupportAt(Func<float, float, float> floor, float x, float y)
        {
            float height = floor(x, y);
            return IsFinite(height) && height <= y ? Math.Max(PitBottom, height) : PitBottom;
        }

        private static float Slow(float velocity, float amount)
        {
            return Math.Sign(velocity) * Math.Max(0f, Math.Abs(velocity) - amount);
        }

        private static float Next(ref uint state)
        {
            state ^= state << 13;
            state ^= state >> 17;
            state ^= state << 5;
            return (state >> 8) * (1f / 16777216f);
        }

        private static bool IsFinite(float value)
        {
            return !float.IsNaN(value) && !float.IsInfinity(value);
        }
    }
}
