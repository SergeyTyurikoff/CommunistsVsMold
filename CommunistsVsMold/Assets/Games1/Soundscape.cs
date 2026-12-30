using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    internal sealed class Soundscape
    {
        // Earlier entries take priority when a frame has more than three cues.
        float wrapBlast;
        private enum Cue
        {
            Victory, PlayerDown, Fist, Collapse, Pulse, Hiss, Howl, Wilhelm, Crash, Roll, Pile, Swarm, Pistol, Mosin, Obrez, PlayerHit,
            ReloadObrez, ReloadPistol, ReloadMosin, ReloadMaxim, ReloadReady,
            Jump, Slide, Dash, FoeDown, Brute, Courier, Spore,
            Growl, Oil, Snarl, Morph, Splat,
            FoeHit, Water, Coin, Land, Walk, Run
        }

        private static readonly (string Name, float Interval)[] Sounds =
        {
            ("g1_boss_victory", .5f), ("g1_player_down", .5f),
            ("g1_fx_fist", .24f), ("g1_fx_crush", .35f),
            ("g1_fx_pulse", 4.5f), ("g1_fx_hiss", .6f), ("g1_fx_howl", 1f),
            ("g1_fx_wilhelm", 0f), ("g1_fx_crash", .138f),
            ("g1_fx_roll0", .032f), ("g1_fx_pile", .78f), ("g1_fx_swarmL", 3.8f),
            ("g1_pistol", .034f), ("g1_mosin", .124f), ("g1_obrez", .082f),
            ("g1_player_hit", .2f),
            ("g1_reload_obrez", .2f), ("g1_reload_pistol", .2f), ("g1_reload_mosin", .2f),
            ("g1_reload_maxim", .2f), ("g1_reload_ready", .15f),
            ("g1_jump", .13f), ("g1_slide", .2f), ("g1_dash", .15f),
            ("g1_foe_down", .16f), ("g1_brute_slam", .18f),
            ("g1_courier_dash", .14f), ("g1_spore", .12f),
            ("g1_boss_growl", .35f), ("g1_boss_oil", .24f),
            ("g1_fx_snarl", 1.2f),
            ("g1_fx_morph", .4f), ("g1_fx_splat", .12f),
            ("g1_foe_hit", .24f), ("g1_water", .13f), ("g1_coin", .32f),
            ("g1_land", .12f), ("g1_walk", .14f), ("g1_run", .11f)
        };

        private readonly float[] readyAt = new float[Sounds.Length];
        private readonly HashSet<SliceGame.Foe> snarled = new HashSet<SliceGame.Foe>();
        private readonly HashSet<SliceGame.Foe> windingUp = new HashSet<SliceGame.Foe>();
        private SliceGame game;
        private string scene;
        int slams,collapses;
        private SliceGame.Foe[] enemies;
        private float time, clock, x, height, stepDistance, hurt, water, oil;
        private float airKick;
        private int crashes;
        private int doses, bottles, coins, defeated, foeHealth, boss, attempt, scattered;
        private bool arena, road, field, lost, grounded, sliding, dashing, mushroom, stepping;
        private bool rush, critical;
        private bool reloading;
        private int magazine;
        private string reloadWeapon;
        private float reactionDelay, chainWindow;
        private int rollIndex, lastWave, impacts;
        private bool crowdRight;
        private int reaction, quietDeaths=2, shotNumber;
        private static readonly string[] Reactions = { "g1_fx_hurt", "g1_fx_grunt", "g1_fx_yell" };
        private ulong attacking, returning;

        internal string Sample(SliceGame g)
        {
            string id = g.Id;
            bool sameGame = ReferenceEquals(game, g);
            bool sameScene = sameGame && scene == id;
            bool continuing = sameScene && g.Time >= time && !(lost && !g.Lost);
            float elapsed = continuing ? g.Time - time : g.Time;
            if (!continuing)
            {
                clock = stepDistance = chainWindow = 0;
                impacts = lastWave = 0;
                Array.Clear(readyAt, 0, readyAt.Length);
            }
            if(!sameGame){quietDeaths=2;reaction=0;}
            clock += elapsed;
            reactionDelay = sameGame ? Math.Max(0, reactionDelay - elapsed) : 0;

            bool onRoad = g.OnRoad;
            bool inField = onRoad || g.Arena;
            bool groundedNow = inField && g.Grounded;
            bool mushroomNow = g.Mushroom;
            bool sameAttempt = continuing && attempt == g.Attempt;
            bool liveFrame = sameAttempt && elapsed > 0 && !g.PanelOpen && !g.Lost;
            if (!sameAttempt || !road || !onRoad)
            {
                snarled.Clear();
                windingUp.Clear();
            }
            var foes = g.Enemies;
            // Arriving can change Id without replacing the road's enemies or pickup state.
            bool sameRoad = sameGame && road && !g.Arena && ReferenceEquals(enemies, foes)
                && !(lost && !g.Lost);
            // Victory can advance the scene and reset its timers in the same tick.
            ulong cues = sameGame && arena && boss > 0 && g.Boss == 0 ? Bit(Cue.Victory) : 0;
            if(sameGame && g.Slams>slams)cues |= Bit(Cue.Fist);
            if(sameGame && g.Collapses>collapses)cues |= Bit(Cue.Collapse);
            slams=g.Slams;collapses=g.Collapses;
            // Hysteresis prevents repeated alarms from small heals near the threshold.
            if (!sameGame || lost || attempt != g.Attempt || g.Life >= .42f * g.MaxLife) critical = false;
            if (liveFrame && inField && !critical && g.Life <= .32f * g.MaxLife)
            {
                critical = true;
                cues |= Bit(Cue.Pulse);
            }
            if (liveFrame && onRoad && g.RushActive && !rush)
                cues |= Bit(Cue.Howl);
            if (sameAttempt && !g.PanelOpen && mushroomNow && !mushroom)
                cues |= Bit(Cue.Morph);
            // The final scatter can share a frame with arrival, which resets Time.
            if (g.Scattered > scattered && (liveFrame && road && onRoad || sameRoad && !onRoad))
                cues |= Bit(Cue.Splat);
            chainWindow = Math.Max(0, chainWindow - elapsed);
            if (liveFrame && onRoad && g.Defeated > defeated)
            {
                if (chainWindow <= 0) impacts = 0;
                impacts += g.Defeated - defeated;
                chainWindow = .54f;
                if (impacts >= 2)
                {
                    cues |= Bit(Cue.Pile);
                    impacts = 0;
                }
            }
            bool inTrial = id == "02.09" || id == "03.04";
            if (inField || inTrial)
            {
                if(sameAttempt&&!g.PanelOpen&&!g.Lost){
                    if(g.Reloading&&(!reloading||reloadWeapon!=g.Flow.Selected))
                        cues |= Bit(g.Flow.Selected switch{
                            "pistol"=>Cue.ReloadPistol,"mosin"=>Cue.ReloadMosin,"maxim"=>Cue.ReloadMaxim,_=>Cue.ReloadObrez
                        });
                    else if(reloading&&!g.Reloading&&reloadWeapon==g.Flow.Selected&&g.MagazineRounds>magazine)
                        cues |= Bit(Cue.ReloadReady);
                }
                // ShotLeft can expire during a long Tick while the shot details persist.
                if (sameGame ? g.ShotNumber != shotNumber : g.ShotLeft > 0)
                {
                    switch (g.ShotItem)
                    {
                        case "conductor": cues |= Bit(Cue.Obrez); break;
                        case "maxim": cues |= Bit(Cue.Roll); break;
                        case "pistol": cues |= Bit(Cue.Pistol); break;
                        case "mosin": cues |= Bit(Cue.Mosin); break;
                        case "obrez": cues |= Bit(Cue.Obrez); break;
                    }
                }
            }

            if (inField)
            {
                if (g.Lost && (!continuing || !lost))
                    cues |= Bit(Cue.PlayerDown);
                else if (g.Hurt > (continuing ? hurt : 0))
                    cues |= Bit(Cue.PlayerHit);

                if (g.Sliding && (!continuing || !sliding))
                    cues |= Bit(Cue.Slide);
                float travel = continuing ? Math.Abs(g.WorldX - x) : 0;
                // A dash can finish inside one Tick. Ordinary movement and arena drift are slower.
                bool shortDash = continuing && !g.SprintHeld && elapsed >= .2f && !mushroomNow && !mushroom && !g.Sliding
                    && !sliding && travel > 420 * elapsed + 1;
                if ((g.Dashing || shortDash) && (!continuing || !dashing))
                    cues |= Bit(Cue.Dash);

                if (continuing && field && !g.Lost)
                {
                    if (g.AirKick > airKick || grounded && !groundedNow && g.Height > height + .5f)
                        cues |= Bit(Cue.Jump);
                    else if (!grounded && groundedNow)
                        cues |= Bit(Cue.Land);
                }

                bool onFoot = elapsed > 0 && continuing && grounded && groundedNow && g.Running
                    && !g.Sliding && !g.Dashing && !sliding && !dashing && !shortDash && !g.Lost;
                if (onFoot)
                {
                    float spacing = mushroomNow ? 155 : 110;
                    stepDistance += travel;
                    if (!stepping || stepDistance >= spacing)
                    {
                        cues |= Bit(mushroomNow ? Cue.Run : Cue.Walk);
                        stepDistance = stepping ? stepDistance % spacing : 0;
                    }
                }
                else if (elapsed > 0 || !continuing)
                    stepDistance = 0;
                if (elapsed > 0 || !continuing)
                    stepping = onFoot;

                if (g.Arena && g.Boss > 0)
                {
                    bool ongoingBattle = continuing && arena;
                    if (g.OilFlight > (ongoingBattle ? oil : 0)
                        || (ongoingBattle && boss > g.Boss && g.Shield))
                        cues |= Bit(Cue.Growl);
                    if (ongoingBattle && oil > 0 && g.OilFlight == 0)
                        cues |= Bit(Cue.Oil);
                    if (liveFrame && ongoingBattle && g.Boss < boss)
                        cues |= Bit(Cue.FoeHit);
                }
            }
            else
                stepping = false;

            ulong attacksNow = 0, returnsNow = 0;
            int healthNow = 0, left = 0, right = 0;
            if (onRoad || sameRoad)
            {
                // One bit per enemy. Masks accommodate up to 64 simultaneous slots.
                for (int i = 0; i < foes.Length; i++)
                {
                    var foe = foes[i];
                    healthNow += foe.Health;
                    if (foe.Health > 0 && !foe.Dormant && !g.Hidden(foe) && Math.Abs(foe.World - g.WorldX) < 805)
                    {
                        if (foe.World < g.WorldX) left++;
                        else right++;
                    }
                    if (onRoad)
                    {
                        // Wave spawns can replace the array while existing enemies keep their state.
                        if (foe.Health > 0 && foe.Style == SliceGame.Foe.Spitter && foe.Windup > 0)
                        {
                            if (windingUp.Add(foe) && liveFrame)
                                cues |= Bit(Cue.Hiss);
                        }
                        else
                            windingUp.Remove(foe);

                        if (foe.Health > 0 && (foe.Style == SliceGame.Foe.Brute || foe.PackLeader
                            || foe.TacticRole is SliceGame.TacticRank.Elite or SliceGame.TacticRank.Ring
                                or SliceGame.TacticRank.Wave or SliceGame.TacticRank.Mark)
                            && Math.Abs(foe.World - g.WorldX) <= 360 && Math.Abs(foe.Rise - g.Height) <= 160
                            && !foe.Dormant && !g.Hidden(foe) && snarled.Add(foe) && liveFrame)
                            cues |= Bit(Cue.Snarl);
                    }
                    ulong bit = 1UL << i;
                    if (foe.ReturnFlash > 0)
                    {
                        returnsNow |= bit;
                        if (!sameRoad || (returning & bit) == 0)
                            cues |= Bit(Cue.Spore);
                    }

                    // The initial cooldown also detects spores that hit on their launch frame.
                    Cue attack;
                    if (foe.Style == SliceGame.Foe.Spitter && foe.Cooldown >= 1.99f)
                        attack = Cue.Spore;
                    else if (foe.Slam > 0)
                        attack = Cue.Brute;
                    else if (foe.Sprint > 0)
                        attack = Cue.Courier;
                    else
                        continue;
                    attacksNow |= bit;
                    if (!sameRoad || (attacking & bit) == 0)
                        cues |= Bit(attack);
                }
            }

            int crowd = left + right;
            if (liveFrame && onRoad && (g.RushActive && !rush || crowd >= 4 && lastWave < 4))
            {
                crowdRight = right > left;
                cues |= Bit(Cue.Swarm);
            }
            lastWave = crowd;
            airKick = g.AirKick;
            if(onRoad&&liveFrame){
                if(g.Crashes>crashes||g.WrapBurst>0&&wrapBlast<=0)cues |= Bit(Cue.Crash);
                wrapBlast=g.WrapBurst;
            }
            crashes=g.Crashes;
            bool foeDown = sameRoad && g.Defeated > defeated;
            // Only the first credited enemy death per encounter. The whole volley counts once.
            if(foeDown && defeated==0 && onRoad && (id=="04.01" || id=="06.01"))
                cues |= Bit(Cue.Wilhelm);
            else if (foeDown && (cues & Bit(Cue.Splat)) == 0)
                cues |= Bit(Cue.FoeDown);
            if (liveFrame && sameRoad && onRoad)
            {
                if (!foeDown && healthNow < foeHealth)
                    cues |= Bit(Cue.FoeHit);
                // Kills also increase the coin counter.
                if (g.Defeated == defeated && g.Coins > coins)
                    cues |= Bit(Cue.Coin);
            }
            if (g.WaterFlash > (sameGame ? water : 0) ||
                liveFrame && (g.GreenDoses > doses || g.Medkits > bottles))
                cues |= Bit(Cue.Water);

            game = g;
            scene = id;
            time = g.Time;
            x = g.WorldX;
            height = g.Height;
            road = onRoad;
            field = inField;
            grounded = groundedNow;
            sliding = g.Sliding;
            dashing = g.Dashing;
            mushroom = mushroomNow;
            rush = g.RushActive;
            attempt = g.Attempt;
            scattered = g.Scattered;
            lost = g.Lost;
            hurt = g.Hurt;
            shotNumber = g.ShotNumber;
            reloading=g.Reloading;
            reloadWeapon=g.Flow.Selected;
            magazine=g.MagazineRounds;
            enemies = foes;
            attacking = attacksNow;
            returning = returnsNow;
            foeHealth = healthNow;
            defeated = g.Defeated;
            coins = g.Coins;
            water = g.WaterFlash;
            doses = g.GreenDoses;
            bottles = g.Medkits;
            arena = g.Arena;
            boss = g.Boss;
            oil = g.OilFlight;

            var sample = cues == 0 ? null : SelectCues(cues);
            // A volley counts once, even if it takes out the entire line.
            if (foeDown && liveFrame && quietDeaths>0) quietDeaths--;
            else if (foeDown && liveFrame && g.Chapter >= 2 && !g.Duel
                && (cues & Bit(Cue.Wilhelm))==0 && !g.Arena && reactionDelay <= 0 && sample != null)
            {
                // Preserve blood and impact sounds when there's still room in the three-cue mix.
                // The Wilhelm cue is a one-shot event, not a reason to silence subsequent deaths.
                if(sample.Contains("g1_foe_down"))
                    sample=sample.Replace("g1_foe_down",Reactions[reaction]);
                else if(sample.Contains("g1_fx_splat")&&sample.Split(',').Length<3)
                    sample+=","+Reactions[reaction];
                else return sample;
                reactionDelay=2.9f;
                quietDeaths=2+(reaction*2+g.ShotNumber)%4;
                reaction=(reaction+1)%Reactions.Length;
            }
            return sample;
        }

        private static ulong Bit(Cue cue) => 1UL << (int)cue;

        private string SelectCues(ulong cues)
        {
            // The kill counter already gates this cue. Reserve a channel even in a busy blast.
            string first = null, second = null;
            if((cues & Bit(Cue.Wilhelm))!=0){
                first=Sounds[(int)Cue.Wilhelm].Name;
                cues &= ~Bit(Cue.Wilhelm);
            }
            for (int i = 0; i < Sounds.Length; i++)
            {
                if ((cues & (1UL << i)) == 0 || clock < readyAt[i])
                    continue;
                var sound = Sounds[i];
                if (i == (int)Cue.Roll && (rollIndex++ & 1) != 0) sound.Name = "g1_fx_roll1";
                if (i == (int)Cue.Swarm && crowdRight) sound.Name = "g1_fx_swarmR";
                readyAt[i] = clock + sound.Interval;
                if (first == null)
                    first = sound.Name;
                else if (second == null)
                    second = sound.Name;
                else
                    return $"{first},{second},{sound.Name}";
            }
            return second == null ? first : string.Concat(first, ",", second);
        }
    }
}
