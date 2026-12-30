using System;
using FoeStrain = Kommunisty.Games1.SliceGame.FoeStrain;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum FoeStrain { None, FloatingSpore, Explosive, Guarded, Summoner, Sapper, Medic, Climber, Commander, Sniper, Absorber, Parasite }

        public sealed partial class Foe
        {
            internal FoeStrain Strain;
            internal float Hover, StrainTime, StrainFlash, CompanionTime;
            internal float ParasiteHatchAt;
            internal Fixture BroodPoster;
            internal bool Absorbed;
            internal bool Braced => Strain == FoeStrain.Guarded && StrainTime > 0;
            internal float ShieldX => World + Direction * 53;
            internal float ShieldTop => Foot - 175;
        }

        internal const float BlastRadius = 158f, BlastFuse = .72f, BlastFlash = .29f;
        internal const float SapperFuse = 1.05f, MedicReach = 236f;
        internal const float AbsorbLead = .84f;
        const float MedicFlash = .33f;
        const float FloatingNear = 240f, FloatingFar = 340f, FloatingReach = 420f;
        const float FloatingRetreatSpeed = 210f, FloatingApproachSpeed = 286f;
        const float FloatingWindup = .64f, FloatingCooldown = 1.88f, FloatingShotSpeed = 435f;
        const float CompanionDuration = 3.2f;
        internal const int CompanionCount = 2;
        internal const float ParasiteHatchDelay = .60f;
        const int FirstParasiteIntroEnd = 1360;
        const float ParasiteScale = .32f, ParasiteSpeed = 402f;
        const float ParasitePounceReach = 230f, ParasitePounceWindup = .32f, ParasitePounceFlight = .28f;
        const float ParasitePounceArc = 224f;

        bool ParasiteRoad => Id is ("10.02" or "10.03") && OnRoad && !Training && !Arena &&
            !Exhibition && !RivalActive && !InVault && !Talking && !Lost && !Flow.Done;

        // Offsets are measured at placement in BeginLast, before movement or knockback.
        internal bool IsParasiteHost(Foe e)
        {
            int offset = Id switch { "10.02" => 1040, "10.03" => 1241, _ => 0 };
            return offset != 0 && e.Kind == LastKind.Hood && e.Strain == FoeStrain.None &&
                !e.Reinforcement && !e.Crew && !e.NoReward && e.PlacedX == (int)origin + offset;
        }

        void HatchParasite(float player)
        {
            Foe host = null;
            foreach (var e in Enemies)
            {
                if (e.Health > 0 || e.ParasiteHatchAt <= 0f || Time < e.ParasiteHatchAt) continue;
                host = e;
                break;
            }
            if (host == null) return;

            host.ParasiteHatchAt = 0f;
            var parasite = new Foe((int)host.World, Foe.Courier) {
                World = host.World, Rise = RoadSupport(host.World), Scale = ParasiteScale,
                Kind = LastKind.Plain, Strain = FoeStrain.Parasite, Health = 2, MaxHealth = 2,
                NoReward = true, PounceEnabled = true,
                Direction = player >= host.World ? 1 : -1, Cooldown = .20f
            };
            var expanded = Enemies;
            Array.Resize(ref expanded, expanded.Length + 1);
            expanded[expanded.Length - 1] = parasite;
            Enemies = expanded;
        }

        void StepParasite(Foe e, float player, float delta, float distance, float dt)
        {
            if (TryStartPounce(e, player, distance)) return;
            e.Direction = delta >= 0f ? 1 : -1;
            float step = Math.Min(ParasiteSpeed * dt, Math.Max(0f, distance - 55f));
            float next = Math.Max(origin, Math.Min(goal, e.World + e.Direction * step));
            e.Travel += Math.Abs(next - e.World);
            e.World = next;
        }

        void PrepareStrain(Foe e, int position)
        {
            e.Strain = (Id, position) switch
            {
                ("02.03", 8610) => FoeStrain.FloatingSpore,
                ("02.08", 10410) => FoeStrain.Sniper,
                ("02.08", 11070) => FoeStrain.Medic,
                ("02.08", 11900) => FoeStrain.Guarded,
                ("02.08", 12450) => FoeStrain.Commander,
                ("03.01", 2710) => FoeStrain.Explosive,
                ("04.01", 2470) => FoeStrain.Guarded,
                ("04.03", 11060) => FoeStrain.Summoner,
                ("04.03", 8200) => FoeStrain.Absorber,
                ("05.03", 5650) or ("06.01", 9230) => FoeStrain.Sniper,
                ("06.01", 6080) => FoeStrain.Climber,
                ("06.01", 6290) or ("07.03", 5010) => FoeStrain.Commander,
                ("05.03", 6355) or ("07.03", 7370) => FoeStrain.Absorber,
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
                case FoeStrain.Absorber:
                    return StepAbsorber(e, player, dt);
                default:
                    return false;
            }
        }

        internal Foe CommanderFor(Foe ally)
        {
            if (Id is not ("02.08" or "06.01" or "07.03" or "10.02" or "10.03") || InVault || ally.Kind != LastKind.Plain || ally.Health <= 0 ||
                ally.Strain is (FoeStrain.Commander or FoeStrain.Parasite) || ally.Dormant || Entering(ally)) return null;
            return Array.Find(Enemies, e => e.Strain == FoeStrain.Commander && e.Health > 0 &&
                !e.Dormant && !Entering(e) && e.Stagger <= 0f &&
                Math.Abs(e.World - ally.World) <= 340f && Math.Abs(e.Rise - ally.Rise) <= 70f);
        }

        void StepSniper(Foe e, float player, float delta, float distance, float dt)
        {
            if (e.Windup > 0f)
            {
                if (!SniperInFrame(e, player))
                {
                    e.Windup = 0f;
                    EndFieldAttack(e);
                    return;
                }
                e.Windup = Math.Max(0f, e.Windup - dt);
                if (e.Windup > 0f) return;
                e.OrbX = e.MouthX;
                e.OrbY = e.MouthY;
                e.Returning = false;
                LaunchSpore(e, e.MarkX, e.MarkY, 680f);
                if (Id == "10.03") e.TierHandoffAt = Time + TierHandoff;
                e.Cooldown = 2.45f;
                return;
            }

            e.Direction = delta >= 0f ? 1 : -1;
            if (e.Rise == 0f && distance > 505f)
                WalkTactic(e, Math.Max(origin, Math.Min(goal, player)), 145f * dt);
            if (e.Cooldown > 0f || e.OrbTime > 0f || distance > 625f ||
                !SniperInFrame(e, player) || FieldAttackBusy(e, player)) return;
            if (Id == "10.03")
            {
                if (PounceBlocks(e.World, player) || !CanStartTierStrike(TierStrike.Lob, player)) return;
                // Reserve the aimed lane for the warning and the shot, as for upper spitters.
                e.CrossTierStrike = TierStrike.Lob;
            }
            e.MarkX = player;
            e.MarkY = 612f - 102f * FigureScale - Height;
            e.Windup = e.WarningSpan = .92f * WarningScale;
        }

        bool SniperInFrame(Foe e, float player)
        {
            // EncounterStep runs before WorldX receives this substep's position.
            float camera = Arena || ShawarmaFight ? CameraX : Math.Max(0f, player - 360f);
            float x = e.World - camera;
            return x >= 0f && x < 1280f && !Hidden(e);
        }

        bool StepAbsorber(Foe e, float player, float dt)
        {
            if (e.StrainTime > 0f)
            {
                e.StrainTime = Math.Max(0f, e.StrainTime - dt);
                if (e.StrainTime == 0f)
                {
                    e.StrainFlash = BlastFlash;
                    e.Cooldown = 1.4f;
                    if (Math.Abs(player - e.World) <= BlastRadius && Math.Abs(Height - e.Rise) < 68f)
                        HurtPlayer(e, 9, false);
                }
                return true;
            }

            if (e.Cooldown > 0f || e.Rise != 0f) return false;
            var fallen = Array.Find(Enemies, ally => ally.Health <= 0 && ally.Fall > 0f &&
                !ally.Absorbed && Math.Abs(ally.World - e.World) <= 235f &&
                Math.Abs(ally.Rise - e.Rise) <= 75f && ally.Kind == LastKind.Plain);
            if (fallen == null) return false;
            fallen.Absorbed = true;
            e.MarkX = fallen.World;
            e.StrainTime = AbsorbLead * WarningScale;
            return true;
        }

        void HitEnemyLane(float left, float right, float low, float high, int power, Foe source = null)
        {
            foreach (var other in Enemies)
            {
                if (other == source || other.Health <= 0 || other.Kind != LastKind.Plain ||
                    other.NoReward || other.Crew || other.Dormant || Entering(other) ||
                    other.World < left || other.World > right || other.Rise + other.Hover < low ||
                    other.Rise + other.Hover > high) continue;
                Damage(other, power);
            }
        }

        void ExplodeFoe(Foe e)
        {
            e.StrainTime = 0f;
            e.StrainFlash = BlastFlash;
            float rise = e.Rise + e.Hover;
            SmashAt(e.World, e.Foot, BlastRadius, e.Direction);
            HitEnemyLane(e.World - BlastRadius, e.World + BlastRadius, rise - 95f, rise + 95f, 4, e);
            if (Math.Abs(WorldX - e.World) <= BlastRadius && Height >= rise - 68f && Height < rise + 68f)
                HurtPlayer(12, false, e.AttackBonus, e.World);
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
                if (!sapper)
                {
                    Damage(e, e.Health);
                    return true;
                }
                float center = e.MarkX;
                e.StrainFlash = BlastFlash;
                e.Cooldown = 3.2f;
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
                if (e.BroodPoster == null || e.BroodPoster.Spent)
                {
                    e.CompanionTime = 0f;
                    return false;
                }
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
                e.BroodPoster = new Fixture {Kind=MaterialPrint.Poster, World=e.World, Floor=482,
                    Height=154, Width=260, ExpiresAt=Time+CompanionDuration};
                Fixtures.Add(e.BroodPoster);
            }
            return true;
        }

        internal static (float X, float Foot) CompanionPosition(Foe e, int i)
        {
            float angle = (CompanionDuration - e.CompanionTime) * 4 + i * (float)Math.PI;
            return (e.BroodPoster.World + 137 * (float)Math.Cos(angle), 600 - 34 * (1 + (float)Math.Sin(angle)));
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
            if(e.Health<=0||e==vaultMimic||e.Walker||e.Crew||e.Dormant||
                e.Kind is not (LastKind.Plain or LastKind.Hood or LastKind.Lizard))return;
            // A close fan stops a light opponent; the rifle gives a short, heavy stagger.
            if(e.Strain==FoeStrain.Parasite)KickAway(e,WorldX,150);
            else if(ArmedMold&&Chapter!=12)KickAway(e,WorldX,270);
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
            if(e.Strain==FoeStrain.Parasite){
                DrawParasite(e,x,flip);
                return true;
            }
            if(e.Cloudpants){
                Art("cloudpants",x,e.Foot,154,flip:flip,width:148);
                return true;
            }
            // Both rows are hand registered to the feet, not to the centre of the rifle or the cape.
            if(e.Strain is FoeStrain.Commander or FoeStrain.Sniper or FoeStrain.Absorber){
                bool ready=e.Health>0&&e.Stagger<=0;
                bool signal=ready&&e.Active&&Math.Sin(e.Travel*.023+e.World*.012)>-.25;
                var (l,t,r,b,axis)=e.Strain switch {
                    FoeStrain.Commander when signal=>(8,526,481,1013,250),
                    FoeStrain.Commander=>(66,6,436,510,232),
                    FoeStrain.Sniper when ready&&(e.Windup>0||e.OrbTime>2.05f)=>(475,531,1005,1012,790),
                    FoeStrain.Sniper=>(532,12,959,507,768),
                    FoeStrain.Absorber when ready&&e.StrainTime>0=>(1054,515,1520,1017,1282),
                    _=>(1053,4,1503,508,1280)
                };
                float tall=e.Strain==FoeStrain.Absorber?248:e.Strain==FoeStrain.Commander?223:213;
                float shift=((l+r)*.5f-axis)*tall/(b-t);
                Art("g1specialists",x+(flip?-shift:shift),e.Foot,tall,l,t,r,b,flip);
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
            if(g.IsParasiteHost(e))
                Art("parasite264",x+8,e.Top+55,29,270,105,1290,859,width:35);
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
                    if (e.CompanionTime > 0 && e.BroodPoster != null && !e.BroodPoster.Spent) DrawCompanions(g, e);
                    label = warning ? "СОРВИТЕ ПЛАКАТ" : "МАТКА";
                    break;
                case FoeStrain.Sniper:
                    warning = e.Windup > 0f;
                    if (warning)
                    {
                        DrawFloatingAim(g, e);
                        float target = e.MarkX - g.CameraX;
                        if (target >= 0f && target < 1280f)
                        {
                            float y = Math.Max(121f - g.CameraLift, Math.Min(593f - g.CameraLift, e.MarkY));
                            Box(target - 13f, y - 2f, 26f, 4f, Gold);
                            Box(target - 2f, y - 13f, 4f, 26f, Gold);
                        }
                    }
                    bar = Math.Max(132f - g.CameraLift, bar - 27f);
                    label = warning ? "УЙДИТЕ С ЛИНИИ" : "СНАЙПЕР";
                    break;
                case FoeStrain.Commander:
                    bar -= 55;
                    label = "КОМАНДИР";
                    break;
                case FoeStrain.Absorber:
                    DrawBlast(e, e.World - g.CameraX, SliceGame.AbsorbLead*g.WarningScale);
                    if(e.StrainTime>.56f)
                        Stroke(e.MarkX-g.CameraX,598,x,e.Top+55,4,Lime);
                    label = warning ? "ВЫБРОС! ПРЫГАЙ!" : "ПОГЛОТИТЕЛЬ";
                    break;
                default:
                    return;
            }
            Box(Math.Max(6, Math.Min(1102, x - 86)), bar - 26, 172, 26, warning ? Red : Black, label, 15, warning ? Cream : Gold);
        }

        void DrawParasite(SliceGame.Foe e, float x,bool flip)
        {
            if(e.PounceFlight){
                Art("parasite284",x,e.Foot+2,108,897,87,1485,407,flip,197);
            }else if(e.PounceWindup){
                Art("parasite284",x,e.Foot+2,116,117,148,607,451,flip,184);
            }else{
                float stride=(float)Math.Sin(e.Travel*.087f);
                Art("parasite264",x,e.Foot+2,142-stride*6,270,105,1290,859,flip,183+stride*6);
            }
        }

        // A separate corpse pass can call this when it bypasses StrainMarks.
        void DrawParasiteHostWarning(SliceGame g, SliceGame.Foe host, float x, float foot)
        {
            if (host.ParasiteHatchAt <= 0f) return;
            float progress = Unit(1f - (host.ParasiteHatchAt - g.Time) / SliceGame.ParasiteHatchDelay);
            float y = foot - 24f;
            float spread = 12f + 12f * progress;
            Stroke(x - spread, y + 6f, x - 4f, y - 10f - 14f * progress, 5, Black);
            Stroke(x + spread, y + 6f, x + 4f, y - 10f - 14f * progress, 5, Black);
            Box(x - 7f, y - 13f, 14f, 15f, progress < .5f ? Lime : Sun);
            Box(x - 23f, y + 12f, 46f, 7f, Black);
            Box(x - 21f, y + 14f, 42f * progress, 3f, Sun);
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
            float floor = e.Strain == FoeStrain.Explosive ? e.Foot : 612f;
            Box(x - radius, floor - 11, 2 * radius, 11, Red);
            Box(x - radius, floor - 9, 2 * radius * lit, 7, Sun);
            if (e.StrainFlash <= 0) return;
            float height = 68 * e.StrainFlash / SliceGame.BlastFlash;
            for (int i = -4; i <= 4; i++)
            {
                float px = x + i * radius / 5;
                Stroke(px, floor - 6, px + i * 5, floor - 6 - height, 5, Sun);
            }
            Burst(x, floor - 28, 39);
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
