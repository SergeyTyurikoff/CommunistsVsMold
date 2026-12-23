using System;
using FoeStrain = Kommunisty.Games1.SliceGame.FoeStrain;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum FoeStrain { None, FloatingSpore, Explosive, Guarded, Summoner, Sapper, Medic, Climber }

        public sealed partial class Foe
        {
            internal FoeStrain Strain;
            internal float Hover, StrainTime, StrainFlash, CompanionTime;
            internal bool Braced => Strain == FoeStrain.Guarded && StrainTime > 0;
            internal float ShieldX => World + Direction * 53;
            internal float ShieldTop => Foot - 175;
        }

        internal const float BlastRadius = 158f, BlastFuse = .72f, BlastFlash = .29f;
        internal const float SapperFuse = 1.05f, MedicReach = 236f;
        const float MedicFlash = .33f;
        const float FloatingNear = 240f, FloatingFar = 340f, FloatingReach = 420f;
        const float FloatingRetreatSpeed = 210f, FloatingApproachSpeed = 286f;
        const float FloatingWindup = .64f, FloatingCooldown = 1.88f, FloatingShotSpeed = 435f;
        const float CompanionDuration = 3.2f;
        internal const int CompanionCount = 2;

        void PrepareStrain(Foe e, int position)
        {
            e.Strain = (Id, position) switch
            {
                ("02.03", 8610) => FoeStrain.FloatingSpore,
                ("02.08", 11070) => FoeStrain.Medic,
                ("03.01", 2710) => FoeStrain.Explosive,
                ("04.01", 2470) => FoeStrain.Guarded,
                ("04.03", 11060) => FoeStrain.Summoner,
                ("06.01", 6080) => FoeStrain.Climber,
                ("07.03", 2610) => FoeStrain.Sapper,
                _ => FoeStrain.None
            };
            if (e.Strain == FoeStrain.FloatingSpore) e.Hover = 78;
        }

        static void PrepareCloudpants(Foe e)
        {
            e.Cloudpants = true;
            e.Strain = FoeStrain.FloatingSpore;
            e.Hover = 78;
            e.Lob = true;
        }

        // Return true when the strain takes over the regular encounter behavior.
        bool StepStrain(Foe e, float player, float delta, float distance, float dt)
        {
            e.StrainFlash = Math.Max(0, e.StrainFlash - dt);
            switch (e.Strain)
            {
                case FoeStrain.FloatingSpore:
                    StepFloatingSpore(e, player, delta, distance, dt);
                    return true;
                case FoeStrain.Explosive:
                case FoeStrain.Sapper:
                    return StepBlast(e, player, delta, distance, dt);
                case FoeStrain.Medic:
                    return StepMedic(e, delta, distance, dt);
                case FoeStrain.Guarded:
                    if (e.StrainTime > 0)
                    {
                        e.StrainTime = Math.Max(0, e.StrainTime - dt);
                        return true;
                    }
                    if (e.Cooldown > 0 || distance > 310) return false;
                    e.Direction = delta > 0 ? 1 : -1;
                    e.StrainTime = 1.15f;
                    e.Cooldown = 2.45f;
                    return true;
                case FoeStrain.Summoner:
                    return StepSummon(e, player, distance, dt);
                default:
                    return false;
            }
        }

        void StepFloatingSpore(Foe e, float player, float delta, float distance, float dt)
        {
            if (dt <= 0) return;

            if (e.Windup > 0)
            {
                e.Windup = Math.Max(0, e.Windup - dt);
                if (e.Windup > 0) return;

                e.OrbX = e.MouthX;
                e.OrbY = e.MouthY;
                e.Returning = false;
                LaunchSpore(e, e.MarkX, e.MarkY, FloatingShotSpeed);
                EndFieldAttack(e);
                e.Cooldown = FloatingCooldown;
                return;
            }

            // A reflected spore aims at the position sampled when it was deflected.
            if (e.Returning && e.OrbTime > 0) return;

            float target = 78 + 59 * (float)Math.Sin(Time * 4);
            e.Hover += (target - e.Hover) * Math.Min(1, dt * 12);

            int side = Math.Sign(delta);
            if (side == 0) side = goal - e.World >= e.World - origin ? -1 : 1;

            float move = 0;
            if (distance < FloatingNear)
                move = -side * Math.Min(FloatingNear - distance, FloatingRetreatSpeed * dt);
            else if (distance > FloatingFar)
                move = side * Math.Min(distance - FloatingFar, FloatingApproachSpeed * dt);

            float next = Math.Max(origin, Math.Min(goal, e.World + move));
            e.Travel += Math.Abs(next - e.World);
            e.World = next;
            e.Direction = player == next ? side : Math.Sign(player - next);

            if (e.Cooldown > 0 || e.OrbTime > 0 || Math.Abs(player - next) > FloatingReach ||
                !Visible(e) || Hidden(e) || FieldAttackBusy(e, player)) return;

            e.MarkX = player;
            e.MarkY = 612 - 102 * FigureScale - Height;
            e.Windup = e.WarningSpan = FloatingWindup * WarningScale;
        }

        bool StepBlast(Foe e, float player, float delta, float distance, float dt)
        {
            bool sapper = e.Strain == FoeStrain.Sapper;
            if (e.StrainTime <= 0)
            {
                if (e.Cooldown > 0 || distance > 145 || e.Rise != 0 || !Visible(e) || Hidden(e))
                    return false;
                e.Direction = delta >= 0 ? 1 : -1;
                e.MarkX = e.World;
                e.StrainTime = sapper ? SapperFuse : BlastFuse;
                return true;
            }
            if (sapper)
            {
                // Back away from the charge without moving its marked blast area.
                float next = Math.Max(origin, Math.Min(goal, e.World - e.Direction * 205 * Math.Min(dt, e.StrainTime)));
                e.Travel += Math.Abs(next - e.World);
                e.World = next;
            }
            e.StrainTime = Math.Max(0, e.StrainTime - dt);
            if (e.StrainTime == 0)
            {
                float center = sapper ? e.MarkX : e.World;
                if (sapper)
                {
                    e.StrainFlash = BlastFlash;
                    e.Cooldown = 3.2f;
                }
                else Damage(e, e.Health);
                SmashAt(center,612,BlastRadius,e.Direction);
                if (Math.Abs(player - center) <= BlastRadius && Height < 68)
                    HurtPlayer(12, false, e.AttackBonus, center);
            }
            return true;
        }

        bool StepMedic(Foe e, float delta, float distance, float dt)
        {
            if (e.StrainFlash > 0) return true;
            if (e.StrainTime <= 0)
            {
                if (e.Cooldown > 0 || distance > MedicReach || Height >= 88 || e.Rise != 0 || !Visible(e) || Hidden(e))
                    return false;
                e.Direction = delta >= 0 ? 1 : -1;
                e.StrainTime = .78f * WarningScale;
                return true;
            }
            e.StrainTime = Math.Max(0, e.StrainTime - dt);
            if (e.StrainTime > 0) return true;

            e.StrainFlash = MedicFlash;
            e.Cooldown = 2.65f;
            float forward = delta * e.Direction;
            if (forward >= 0 && forward <= MedicReach && Height < 88)
                HurtPlayer(e, 9, false);
            return true;
        }

        bool StepSummon(Foe e, float player, float distance, float dt)
        {
            if (e.CompanionTime > 0)
            {
                e.CompanionTime = Math.Max(0, e.CompanionTime - dt);
                if (e.CompanionTime <= 0) return false;
                for (int i = 0; i < CompanionCount; i++)
                {
                    var companion = CompanionPosition(e, i);
                    if (Math.Abs(player - companion.X) < 33 && Math.Abs(Height - (612 - companion.Foot)) < 55)
                        HurtPlayer(7, true);
                }
                return false;
            }
            if (e.StrainTime <= 0)
            {
                if (e.Cooldown > 0 || distance > 350) return false;
                e.StrainTime = .61f;
                return true;
            }
            e.StrainTime = Math.Max(0, e.StrainTime - dt);
            if (e.StrainTime == 0)
            {
                e.CompanionTime = CompanionDuration;
                e.Cooldown = CompanionDuration + 1.25f;
                // The planted poster sits in the world and can be torn down by any attack.
                Fixtures.RemoveAll(p=>p.Kind==MaterialPrint.Poster&&p.Spent&&p.Age>=.86f);
                Fixtures.Add(new Fixture {Kind=MaterialPrint.Poster, World=e.World, Floor=482,
                    Height=154, Width=260, ExpiresAt=Time+CompanionDuration});
            }
            return true;
        }

        internal static (float X, float Foot) CompanionPosition(Foe e, int i)
        {
            float angle = (CompanionDuration - e.CompanionTime) * 4 + i * (float)Math.PI;
            return (e.World + 137 * (float)Math.Cos(angle), e.Foot - 12 - 34 * (1 + (float)Math.Sin(angle)));
        }

        void RoadHit(Foe e, Foe aimedNearest)
        {
            // Aimed fire at the nearest target can pass above or below the shield.
            if (!ArmedMold && e.Braced && (WorldX - e.ShieldX) * e.Direction >= 0 &&
                (e != aimedNearest || InLine(e.ShieldX - CameraX, 24, e.ShieldTop, 0, e.ShieldTop + 119)))
            {
                e.StrainFlash = .19f;
                return;
            }
            int hit=RoadPowerAt(e);
            Damage(e,hit==RoadPower?0:hit,weapon:true);
            if(e.Health<=0||e.Walker||e.Crew||e.Dormant||e.Kind is not (LastKind.Plain or LastKind.Hood or LastKind.Lizard))return;
            // A close fan stops a light opponent; the rifle gives a short, heavy stagger.
            if(ArmedMold&&Chapter!=12)KickAway(e,WorldX,270);
            else if(hit>RoadPower&&!RivalActive)KickAway(e,WorldX,e.Style==Foe.Brute?80:150);
            else if(Flow.Selected=="mosin"&&e.Style!=Foe.Brute)e.Stagger=Math.Max(e.Stagger,.20f);
        }
    }

    public sealed partial class SliceStage
    {
        static readonly string[] strainWalk={"newfoes","newfoes_pass","newfoes_step","newfoes_pass"};
        static readonly int[,] strainBoots={
            {501,499,498,506,504,506}, {499,497,502,501,504,503},
            {498,492,498,488,503,503}, {499,497,502,501,504,503}
        };
        static readonly int[,] strainCenters={
            {230,248,238,237,206,233}, {251,251,228,250,255,256},
            {244,231,239,267,219,245}, {251,251,228,250,255,256}
        };
        static readonly int[] strikeBoots={500,499,498,444,502,503};
        static readonly int[] strikeCenters={270,244,258,245,279,240};
        bool StrainActor(SliceGame.Foe e,float x,bool flip)
        {
            if(e.Cloudpants){
                Art("cloudpants",x,e.Foot,154,flip:flip,width:148);
                return true;
            }
            int cell=e.Strain switch {
                FoeStrain.Explosive=>0,FoeStrain.Sapper=>1,FoeStrain.Medic=>2,
                FoeStrain.Climber=>3,FoeStrain.Guarded=>4,FoeStrain.Summoner=>5,_=>-1
            };
            if(cell<0)return false;
            int left=cell%3*512,top=cell/3*512;
            float height=e.Style==SliceGame.Foe.Brute?261:e.Style==SliceGame.Foe.Courier?190:221;
            bool action=e.Health>0&&e.Stagger<=0&&(e.StrainTime>0||e.PounceWindup||e.PounceFlight);
            if(action){
                // The cap of the jumping climber starts two pixels above its row boundary.
                int upper=cell==3?510:top,lower=cell==0?500:top+512;
                float shift=(strainCenters[0,cell]-strikeCenters[cell])*height/512f;
                float baseY=e.Foot+height*(lower-top-strikeBoots[cell])/512f;
                Art("newfoes_attack",x+(flip?-shift:shift),baseY,height*(lower-upper)/512f,
                    left,upper,left+512,lower,flip);
                return true;
            }
            // Locomotion follows actual travel, rather than wall time.
            int frame=e.Stagger>0?0:(int)(e.Travel/40)%4;
            float offset=(strainCenters[0,cell]-strainCenters[frame,cell])*height/512f;
            float foot=e.Foot+height*(512-strainBoots[frame,cell])/512f;
            Art(strainWalk[frame],x+(flip?-offset:offset),foot,height,left,top,left+512,top+512,flip);
            return true;
        }

        void StrainMarks(SliceGame g, SliceGame.Foe e, float x, float bar)
        {
            bool warning = e.StrainTime > 0;
            string label;
            switch (e.Strain)
            {
                case FoeStrain.FloatingSpore:
                    warning = e.Windup > 0;
                    if(!e.Cloudpants)Spore(x, e.Foot - 17, 44);
                    if (warning&&!e.Cloudpants) DrawFloatingAim(g, e);
                    label = e.Cloudpants ? (warning ? "ЗАЛП СВЕРХУ!" : "ОБЛАКО В ШТАНАХ")
                        : warning ? "ВЫСТРЕЛ!" : "ПАРЯЩАЯ СПОРА";
                    break;
                case FoeStrain.Explosive:
                    DrawBlast(e, e.World - g.CameraX, SliceGame.BlastFuse);
                    if(warning){
                        float pulse=Unit(1-e.StrainTime/SliceGame.BlastFuse);
                        for(int i=0;i<5;i++){
                            float y=e.Foot-24-i*27,extent=30+i*3+12*pulse;
                            Stroke(x-extent,y,x-extent-9,y-7,3,"EC432B");
                            Stroke(x+extent,y,x+extent+9,y-7,3,"EC432B");
                        }
                    }
                    label = warning ? "ВЗРЫВ! ПРЫГАЙ!" : "ВЗРЫВНОЙ";
                    break;
                case FoeStrain.Sapper:
                    float chargeX = e.MarkX - g.CameraX;
                    DrawBlast(e, chargeX, SliceGame.SapperFuse);
                    if (warning)
                    {
                        Box(chargeX - 18, 577, 36, 22, Black);
                        Box(chargeX - 14, 581, 28, 14, Red);
                        Box(chargeX - 4, 573, 8, 8, Sun);
                    }
                    label = warning ? "ЗАРЯД! ПРЫГАЙ!" : "САПЁР";
                    break;
                case FoeStrain.Medic:
                    DrawMedic(e, e.World - g.CameraX);
                    label = warning ? "ГАЗ! ПРЫГАЙ!" : "САНИТАР";
                    break;
                case FoeStrain.Climber:
                    if (e.PounceFlight || e.Hop > 0) return;
                    bar -= 26; // Leave room for the standard courier's pounce warning.
                    warning = e.PounceWindup;
                    label = "АЛЬПИНИСТ";
                    break;
                case FoeStrain.Guarded:
                    DrawShield(e, e.ShieldX - g.CameraX);
                    label = warning ? "В ОБХОД ЩИТА!" : "ЩИТОНОСЕЦ";
                    break;
                case FoeStrain.Summoner:
                    if (warning)
                    {
                        Spore(x - 58, e.Foot - 98, 25);
                        Spore(x + 58, e.Foot - 98, 25);
                    }
                    if (e.CompanionTime > 0) DrawCompanions(g, e);
                    label = warning ? "ПОДЗЫВАЕТ!" : "ПЛАКАТЧИК";
                    break;
                default:
                    return;
            }
            Box(Math.Max(6, Math.Min(1102, x - 86)), bar - 26, 172, 26, warning ? Red : Black, label, 15, warning ? Cream : Gold);
        }

        void DrawFloatingAim(SliceGame g, SliceGame.Foe e)
        {
            float mouthX = e.MouthX - g.CameraX, mouthY = e.MouthY;
            float dx = e.MarkX - e.MouthX, dy = e.MarkY - mouthY;
            float charge = e.ChargeUp;
            for (int i = 1; i < 9; i++)
            {
                float fraction = i / 9f;
                float x = mouthX + dx * fraction, y = mouthY + dy * fraction;
                Box(x - 5, y - 5, 10, 10, Black);
                Box(x - 3, y - 3, 6, 6, fraction <= charge ? Sun : Lime);
            }
            Spore(mouthX, mouthY, 23 + 21 * charge);
        }

        void DrawBlast(SliceGame.Foe e, float x, float fuse)
        {
            if (e.StrainTime <= 0 && e.StrainFlash <= 0) return;
            float radius = SliceGame.BlastRadius;
            float lit = e.StrainTime > 0 ? 1 - e.StrainTime / fuse : 1;
            Box(x - radius, 601, 2 * radius, 11, Red);
            Box(x - radius, 603, 2 * radius * lit, 7, Sun);
            if (e.StrainFlash <= 0) return;
            float height = 68 * e.StrainFlash / SliceGame.BlastFlash;
            for (int i = -4; i <= 4; i++)
            {
                float px = x + i * radius / 5;
                Stroke(px, 606, px + i * 5, 606 - height, 5, Sun);
            }
            Burst(x, 584, 39);
        }

        void DrawShield(SliceGame.Foe e, float edge)
        {
            float top = e.ShieldTop + (e.Braced ? 0 : 35);
            if(e.Braced)Stroke(edge+e.Direction*12,top+16,edge+e.Direction*12,top+100,3,Gold);
            if (e.StrainFlash > 0) Burst(edge, top + 52, 23);
        }

        void DrawMedic(SliceGame.Foe e, float jetX)
        {
            // The cylinder is now part of the medic's dedicated sprite.
            if (e.StrainTime <= 0 && e.StrainFlash <= 0) return;

            // The jet is anchored to the same lane used by the damage check.
            float lane = jetX + (e.Direction < 0 ? -SliceGame.MedicReach : 0);
            Box(lane, 601, SliceGame.MedicReach, 10, Black);
            Box(lane, 604, SliceGame.MedicReach, 4, e.StrainTime > 0 ? Sun : Lime);
            if (e.StrainFlash <= 0) return;
            for (int i = 0; i < 5; i++)
                Spore(jetX + e.Direction * (32 + i * 42), e.Foot - 43 - i % 2 * 16, 35 + i * 4);
        }

        void DrawCompanions(SliceGame g, SliceGame.Foe e)
        {
            for (int i = 0; i < SliceGame.CompanionCount; i++)
            {
                var companion = SliceGame.CompanionPosition(e, i);
                float x = companion.X - g.CameraX;
                ContactShadow(x, 24);
                Art("courier", x, companion.Foot, 65, 0, 512, 512, 1024, x < g.X);
            }
        }
    }
}
