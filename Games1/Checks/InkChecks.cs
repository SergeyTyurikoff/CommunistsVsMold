#if LONG_LEVELS
using System;
using System.Linq;
namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static void InkChecks(CampaignData data)
        {
            void Require(bool ok,string part){if(!ok)throw new Exception("182 "+part);}
            const float lensLifetimeSeconds=LensInk.Lifetime;
            foreach(int fps in new[]{15,30,60}){
                float dt=1f/fps;
                int lensLifetimeFrames=(int)Math.Round(lensLifetimeSeconds*fps);
                var ink=new GroundInk();
                bool solid=true;
                float Floor(float x,float y)=>solid&&y>=90?90:-72;
                ink.Spill(60,144,1,71,true);
                for(int n=0;n<fps*3;n++)ink.Tick(1f/fps,Floor);
                Require(ink.Drops.Any(p=>p.Pool&&p.Y==90),"pool on deck");
                float x=ink.Drops[0].X;
                ink.Tick(0,Floor);
                Require(ink.Drops[0].X==x,"pause");
                solid=false;
                bool draining=false;
                for(int n=0;n<fps*2;n++){
                    ink.Tick(1f/fps,Floor);
                    draining|=ink.Drops.Any(p=>p.Y<90&&p.Y>-72);
                }
                Require(draining,"collapse starts draining");
                Require(ink.Drops.Count>0,"drained drops reach pit");
                Require(ink.Drops.All(p=>p.Y==-72),"collapse drains into pit");
                ink.Clear();
                ink.Spill(0,120,1,17,true);
                for(int n=0;n<fps*4;n++)ink.Tick(1f/fps,(a,b)=>a<105&&b>=90?90:0);
                Require(ink.Drops.Any(p=>p.Y==0&&p.X>105)&&ink.Drops.Any(p=>p.Y==90),"ledge runoff");
                for(int n=0;n<100;n++)ink.Spill(n,60,1,n,true);
                Require(ink.Drops.Count==64,"bounded drops");
                ink.Tick(19,Floor);
                Require(ink.Drops.Count==0,"expiry");

                float FlatFloor(float a,float b)=>0;
                ink.Spill(60,100,1,71,true);
                Require(ink.Drops.Any(p=>p.VY>380),"lethal splash launch");
                var airborne=ink.Drops.Select(p=>new {p.X,p.Y,p.VY}).ToArray();
                ink.Tick(0,FlatFloor);
                Require(ink.Drops.Select(p=>new {p.X,p.Y,p.VY}).SequenceEqual(airborne),"airborne pause");
                bool highSplash=false;
                for(int n=0;n<fps*3;n++){
                    ink.Tick(dt,FlatFloor);
                    highSplash|=ink.Drops.Any(p=>p.Y>300);
                }
                Require(highSplash,"lethal splash above 300");

                LensInk lens=new GroundInk().Lens;
                lens.Burst(60,100,1,71,false);
                Require(lens.Count>0,"lens wound burst");
                for(int n=0;n<64;n++){
                    lens.Burst(60,100,1,n,true);
                    Require(lens.Count<=18,"lens cap per burst");
                }
                Require(lens.Count==18,"lens cap reached");
                for(int n=0;n<lensLifetimeFrames-1;n++)lens.Tick(dt);
                int lensCount=lens.Count;
                Require(lensCount>0,"lens still visible before expiry");
                for(int n=0;n<fps;n++)lens.Tick(0);
                Require(lens.Count==lensCount,"lens pause");
                lens.Tick(dt);
                lens.Tick(dt);
                Require(lens.Count==0,"lens expired after expiry");
                lens.Burst(60,100,-1,17,true);
                Require(lens.Count>0,"lens lethal burst");
                lens.Clear();
                Require(lens.Count==0,"lens clear");

                var game=new SliceGame(data);
                Require(game.Flow.Campaign.JumpToScene("02.03"),"square");
                game.Flow.RestoreSelection("obrez");game.WorldX=3750;game.StartRoad();
                float entry=game.WorldX;
                var lamp=new Fixture{World=entry+80,Kind=MaterialPrint.Lamp};
                game.Shatter(lamp,1);
                float origin=lamp.FireScreenX(game), sky=game.SkylineOffset;
                game.WorldX+=2560;
                Require(Math.Abs(lamp.FireScreenX(game)-origin+game.SkylineOffset-sky)<.01f,"background lock");
                game.WorldX=entry;
                Require(Math.Abs(lamp.FireScreenX(game)-origin)<.01f,"backtrack lock");
                var enemy=game.Enemies.First();
                enemy.World=game.WorldX+140;
                enemy.Health=2;
                game.Damage(enemy,1,true);
                Require(game.Blood.Drops.Count>0&&!enemy.DetachedArm&&game.ArmLineLeft==0,"wound only");
                Require(game.Blood.Lens.Count>0,"wound reaches lens");
                for(int n=0;n<lensLifetimeFrames-1;n++)game.InkStep(dt);
                int woundLensCount=game.Blood.Lens.Count;
                Require(woundLensCount>0,"wound lens visible before expiry");
                game.InkStep(0);
                Require(game.Blood.Lens.Count==woundLensCount,"InkStep preserves lens during pause");
                game.InkStep(dt);
                game.InkStep(dt);
                Require(game.Blood.Lens.Count==0,"InkStep expires wound lens");
                game.Damage(enemy,1,true);
                Require(enemy.DetachedArm&&game.ArmLineLeft==0,"first loss is silent");
                var lines=new GroundInk();
                for(int i=1;i<=12;i++)Require(lines.TryArmLine()==(i==4),"one rare line per attempt");
                Require(game.Blood.Lens.Count>0,"death reaches lens");
                game.InkStep(.21f);
                float left=game.ArmLineLeft;
                int lensBeforeRepeat=game.Blood.Lens.Count;
                var dropsBeforeRepeat=game.Blood.Drops.Select(p=>new {p.X,p.Y,p.VY,p.Pool}).ToArray();
                game.Damage(enemy,1,true);
                Require(game.ArmLineLeft==left,"no repeated line");
                Require(game.Blood.Lens.Count==lensBeforeRepeat,"no repeated lens burst");
                Require(game.Blood.Drops.Select(p=>new {p.X,p.Y,p.VY,p.Pool}).SequenceEqual(dropsBeforeRepeat),"no repeated ground blood");
                game.InkStep(2f);
                Require(game.ArmLineLeft==0,"end of line");
                for(int n=0;n<=lensLifetimeFrames;n++)game.InkStep(dt);
                Require(game.Blood.Lens.Count==0,"death lens expired");
                game.Damage(enemy,1,true);
                Require(game.Blood.Lens.Count==0,"dead enemy cannot refill lens");
                game.PrepareEncounters();
                Require(game.Blood.Drops.Count==0,"reset");
                game.Flow.RestoreSelection("pistol");
                var other=game.Enemies.First();
                other.World=game.WorldX+130;
                game.Damage(other,10,true);
                Require(!other.DetachedArm&&game.ArmLineLeft==0,"light fall");
                Require(game.Blood.Drops.Count>0&&game.Blood.Lens.Count>0,"blood present before reset");
                game.PrepareEncounters();
                Require(game.Blood.Drops.Count==0&&game.Blood.Lens.Count==0,"reset clears ground and lens blood");
                Console.WriteLine($"PASS 182 {fps} fps: wound, arm, line, pit, ledge, cap, expiry, retry, high splash, lens");
            }
        }
    }
}
#endif
