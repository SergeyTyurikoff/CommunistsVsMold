#if LONG_LEVELS
using System;
using System.Linq;

namespace Kommunisty.Games1
{
    internal static class SquareChecks
    {
        private const float ThrowStart = 3400f;
        private const float PartnerStart = 4100f;
        private const float HorizontalEnd = ThrowStart - 2560f;
        private const float VerticalApex = 1440f;

        internal static void Run(CampaignData data)
        {
            VerifyMenu(data);
            var frameRates = new[] { 15, 30, 60 };
            foreach (int fps in frameRates)
            {
                CheckLeader(data, fps);
                CheckFlight(data, fps, throwLeft: true, vertical: false);
                CheckFlight(data, fps, throwLeft: false, vertical: false);
                CheckFlight(data, fps, throwLeft: true, vertical: true);
                CheckFlight(data, fps, throwLeft: false, vertical: true);
            }

            Console.WriteLine($"Square checks passed at {string.Join(", ", frameRates.Select(fps => $"{fps} fps"))}.");
        }

        static void VerifyMenu(CampaignData data)
        {
            var s=new GameSession(data);
            void Key(string key)=>s.Advance(.02f,0,key,null,0,0,false);
            Key("chapters");Key("chapter4");
            for(int i=0;i<20&&!s.Game.OnRoad;i++)Key("next");
            s.Pause();Key("save");
            string slot=s.TakeSave();
            Require(slot!=null&&s.Saved,"manual slot");
            var restore=new GameSession(data,slot);
            restore.Advance(0,0,"continue",null,0,0,false);
            Require(restore.Game.Coins==s.Game.Coins&&restore.Game.Flow.Selected==s.Game.Flow.Selected&&
                restore.Game.Id==s.Game.Id&&restore.Game.Ammo==s.Game.Ammo,"money, weapon and stage after reload");
            Key("home");
            Require(s.Draw().Any(m=>m.action=="squareDuo"),"duo ticket");
            Key("squareDuo");
            var w=s.SharedRace;
            Require(w!=null&&w.Square,"menu start");
            var run=new SharedRaceInput{Axis=1,Run=true,Strike=true};
            bool up=false,back=false;
            for(int i=0;i<60*90&&!w.Ended;i++){
                SharedRaceInput Input(SharedRaceWorld.Hero h){
                    var k=run;
                    var e=w.Enemies.Where(t=>t.Wave==w.Wave&&t.Body.Health>0).OrderBy(t=>Math.Abs(t.Body.World-h.World)).FirstOrDefault();
                    if(e!=null){
                        float gap=e.Body.World-h.World;
                        k.Axis=gap< -15?-1:gap>178?1:h.Facing<0?1:0;
                        if(e.Giant&&!(e.Upper?up:back))k.Strike=false;
                    }
                    k.Jump=h.Height<0;
                    return k;
                }
                w.Step(1f/60,Input(w.Left),Input(w.Right));
                foreach(var h in new[]{w.Left,w.Right})if(h.Flying){
                    if(h.Vertical)up=true;else back=true;
                }
                if(i%30==0)Require(s.Draw().All(m=>float.IsFinite(m.x+m.y+m.w+m.h)),"finite stage");
            }
            Require(up&&back&&w.Ended&&w.Elapsed<240&&w.Defeated==w.Enemies.Count,
                $"complete route wave={w.Wave} pos={w.Left.World}/{w.Right.World} up={up} left={back} hp={string.Join(",",w.Enemies.Select(e=>e.Body.Health))}");
            Require(s.Draw().Any(m=>m.text=="ИТОГИ БОЯ")&&s.TakeSave()==null,"scoreboard, no save");
            w.Left.Damage=w.Right.Damage=w.Left.Kills=w.Right.Kills=w.Left.Deaths=w.Right.Deaths=0;
            w.Left.FinishBonus=w.Right.FinishBonus=0;
            Require(s.Draw().Any(m=>m.text=="НИЧЬЯ ПО ОЧКАМ"),"tie board");
            s.RestartSquare();
            Require(s.SharedRace.Leader==0&&!s.SharedRace.Ended,"fresh score");
            s.LeaveSquare();Key("continue");
            Require(s.Game.Checkpoint()==restore.Game.Checkpoint(),"same solo data after match");
            Console.WriteLine("PASS 185 manual checkpoint, match, two hostile throws, finish, tie, retry, return to story");
        }

        private static SharedRaceWorld StartRace(CampaignData data, float dt, float leftX, float rightX)
        {
            var s = GameSession.StartSharedRace(data, true);
            var w = s.SharedRace;
            Require(w.Square, "Expected a square shared race.");
            foreach (var e in w.Enemies)
            {
                e.Body.Health = 0;
            }

            for (int i=0;i<5;i++)w.Step(dt,default,default);
            w.Left.World = leftX;
            w.Right.World = rightX;
            w.Left.Height = 0f;
            w.Right.Height = 0f;
            for (int step = 0; step < 5; step++)
            {
                w.Step(dt, default, default);
            }

            return w;
        }

        private static void CheckLeader(CampaignData data, int fps)
        {
            float dt = 1f / fps;
            var w = StartRace(data, dt, 2700f, 2700f);
            Require(w.Leader == 0, $"{fps} fps: expected an initial tie, got {w.Leader}.");

            w.Left.Damage = 2;
            w.Step(dt, default, default);
            Require(w.Leader == -1, $"{fps} fps: expected P1 to lead, got {w.Leader}.");

            w.Right.Damage = 4;
            w.Step(dt, default, default);
            Require(w.Leader == 1, $"{fps} fps: expected P2 to take the lead, got {w.Leader}.");

            w.Left.Damage = 4;
            w.Step(dt, default, default);
            Require(w.Leader == 0, $"{fps} fps: expected a tie after P1 caught up, got {w.Leader}.");
        }

        private static void CheckFlight(CampaignData data, int fps, bool throwLeft, bool vertical)
        {
            float dt = 1f / fps;
            string context = $"{fps} fps, {(throwLeft ? "P1" : "P2")} {(vertical ? "vertical" : "horizontal")} throw";
            var w = StartRace(data, dt, throwLeft ? ThrowStart : PartnerStart, throwLeft ? PartnerStart : ThrowStart);
            var hero = throwLeft ? w.Left : w.Right;
            var partner = throwLeft ? w.Right : w.Left;
            Require(!hero.Flying && hero.World == ThrowStart && hero.Height == 0f, $"{context}: incorrect launch position.");
            CheckPartner(partner, context);
            CheckVisibility(w, context);

            w.Throw(hero, vertical);
            int flightFrames = vertical ? 2 * fps : 8 * fps / 5;
            float apex = 0f;
            // Allow one frame for rounding in the accumulated float timestep.
            for (int frame = 1; frame <= flightFrames + 1; frame++)
            {
                w.Step(dt, default, default);
                string frameContext = $"{context}, frame {frame}";
                if (frame < flightFrames)
                {
                    Require(hero.Flying, $"{frameContext}: landed before frame {flightFrames}.");
                }

                if (vertical)
                {
                    Require(hero.World == ThrowStart, $"{frameContext}: horizontal position changed to {hero.World}.");
                    apex = Math.Max(apex, hero.Height);
                }
                else
                {
                    Require(hero.World >= HorizontalEnd-.001f && hero.World <= ThrowStart,
                        $"{frameContext}: horizontal position {hero.World} is outside [{HorizontalEnd}, {ThrowStart}].");
                }

                CheckPartner(partner, frameContext);
                CheckVisibility(w, frameContext);
                if (frame == flightFrames / 4)
                {
                    CheckPause(w, hero, partner, fps, frameContext);
                }
            }

            if (vertical)
            {
                Require(Math.Abs(apex - VerticalApex) <= 3f, $"{context}: expected apex {VerticalApex} ± 3 px, got {apex}.");
            }
            else
            {
                Require(hero.World == HorizontalEnd, $"{context}: expected landing x={HorizontalEnd}, got {hero.World}.");
            }

            Require(!hero.Flying && hero.Height == 0f, $"{context}: did not land at height zero, got height {hero.Height} and Flying={hero.Flying}.");
        }

        private static void CheckPause(SharedRaceWorld w, SharedRaceWorld.Hero hero, SharedRaceWorld.Hero partner, int fps, string context)
        {
            float x = hero.World;
            float height = hero.Height;
            float dt = 1f / fps;
            w.Paused = true;
            for (int step = 1; step <= fps; step++)
            {
                w.Step(dt, default, default);
                string pauseContext = $"{context}, paused step {step}";
                Require(hero.Flying && hero.World == x && hero.Height == height, $"{pauseContext}: flight changed during pause.");
                CheckPartner(partner, pauseContext);
                CheckVisibility(w, pauseContext);
            }

            w.Paused = false;
        }

        private static void CheckPartner(SharedRaceWorld.Hero partner, string context)
        {
            Require(!partner.Flying && partner.World == PartnerStart && partner.Height == 0f,
                $"{context}: partner left x={PartnerStart}, height=0. Got x={partner.World}, height={partner.Height}, Flying={partner.Flying}.");
        }

        private static void CheckVisibility(SharedRaceWorld w, string context)
        {
            Require(w.Zoom > 0f && w.Zoom <= 1f, $"{context}: zoom {w.Zoom} is outside (0, 1].");
            CheckHeroVisibility(w, w.Left, $"{context}, P1");
            CheckHeroVisibility(w, w.Right, $"{context}, P2");
        }

        private static void CheckHeroVisibility(SharedRaceWorld w, SharedRaceWorld.Hero hero, string context)
        {
            var x = w.ScreenX(hero.World);
            var feet = w.ScreenY(hero.Height);
            var head = feet - 200f * w.Zoom;
            Require(x >= 0f && x <= 1280f, $"{context}: screen x={x} is outside [0, 1280].");
            Require(feet >= 110f && feet <= 624f, $"{context}: feet y={feet} is outside [110, 624].");
            Require(head >= 100f, $"{context}: head y={head} is above the visible area.");
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
            {
                throw new InvalidOperationException(message);
            }
        }
    }
}
#endif
