using System;
using System.Linq;

namespace Kommunisty.Games1
{
    // Match input and deterministic edge cases use the same code as both players.
    public sealed partial class SliceGame
    {
        internal static void StyleChecks(CampaignData data){
            void Expect(bool ok,string label){
                if(!ok)throw new Exception("19-21: "+label);
            }

            var road=new SliceGame(data);
            road.Input("chapter4");road.Input("next");road.Input("next");
            for(int i=1;i<=10;i++){
                var victim=new Foe(490+i*24,0);
                road.Damage(victim,9);
                int paid=road.Coins;
                road.Damage(victim,9);
                Expect(road.Coins==paid&&road.Chain==i,"one payout per defeat");
                Expect(road.ChainPrize==i/8,"series tiers");
                Expect((road.ComboPulse>0)==(i>=8),"blast starts on the eighth consecutive kill");
                if(i<3)Expect(road.SprayLeft==0,"no continuous spatter");
                if(i==3){
                    road.Tick(.18f,0);
                    Expect(road.SprayLeft>0&&road.Splatter==0,"victory effect independent of player wounds");
                    bool Stain(StageMark m)=>m.paper?.StartsWith("700810")==true&&m.polygon!=null;
                    Expect(SliceStage.Compose(road).Any(Stain)&&!SliceStage.Compose(road,false).Any(Stain),"camera switch");
                }
            }
            Expect(road.SprayLeft<SprayDuration,"no restart during mass defeat");
            road.Tick(.25f,0);
            Expect(road.Input("retry")&&road.Chain==0&&road.SprayLeft==0&&road.PrizeLeft==0,"retry clears effects");
            foreach(int bout in new[]{3,4,5}){
                var test=new SliceGame(data);
                test.EnterBout(bout);
                var enemy=test.Enemies.Single();
                enemy.Cooldown=.55f;
                test.Tick(.02f,0);
                Expect(enemy.LockedPhase==1,"windup intent");
                enemy.Health=enemy.MaxHealth/4;
                test.Tick(.22f,0);
                Expect(enemy.LockedPhase==1,"do not switch mid warning");
                test.Tick(.24f,0);test.Tick(.11f,0);
                Expect(enemy.Volley==1&&enemy.LockedPhase==0,"release one volley");
                Expect(test.Hazards.Any(h=>h.kind==(bout==3?1:bout==4?3:4)),"committed first phase pattern");
            }
            var s=new GameSession(data);
            void Key(string key)=>s.Advance(.02f,0,key,null,0,0,false);
            Key("chapter4");Key("next");Key("next");
            Expect(s.Game.OnRoad&&s.CutLeft>0,"transition");
            s.Advance(.15f,1,null,null,0,0,false);
            Expect(s.Game.WorldX>220&&s.Draw().Any(m=>m.paper?.StartsWith("243D3B")==true),"moving through the cut");
            Key("pause");float freeze=s.CutLeft;Key(null);
            Expect(s.CutLeft==freeze,"freeze cut");Key("resume");
            for(int i=0;i<30;i++)Key(null);
            Expect(s.CutLeft==0,"exit cut");
            var quiet=new GameSession(data);
            foreach(string k in new[]{"settings","camera","close","chapter4","next","next"})
                quiet.Advance(.02f,0,k,null,0,0,false);
            Expect(!quiet.Camera&&quiet.Game.OnRoad&&quiet.CutLeft==0,"camera off");

            var saved=s.TakeSave().Split('|');
            saved[6]=saved[6].Replace('D','L');
            var remapped=new GameSession(data,string.Join("|",saved));
            foreach(string k in new[]{"bill","bout4","fight"})
                remapped.Advance(.02f,0,k,null,0,0,false);
            Expect(remapped.Bindings[1]=='L'&&remapped.Draw().Any(m=>m.literalText&&m.text=="D"),"D grade with remapped keys");

            var g=new SliceGame(data);
            g.EnterBout(4);g.Tick(.02f,0);
            var boss=g.Enemies.Single();
            g.Damage(boss,2);g.Damage(boss,2);
            Expect(g.HitChain==1,"group burst");
            g.Tick(.2f,0);g.Tick(.1f,0);g.Damage(boss,1);
            Expect(g.HitChain==2,"link after gap");
            g.HurtPlayer(5,false);
            Expect(g.HitChain==0&&g.LongestChain==2,"contact breaks chain");
            g.Damage(boss,1);
            g.StyleTick(LinkTime+.01f);
            Expect(g.HitChain==0,"idle break");
            for(int i=0;i<5;i++){
                g.StyleTick(1.2f);g.RiposteHit=0;g.DodgeReply();g.Damage(boss,1);
            }
            Expect(g.RiskReplies==2,"cap risk per phase");

            // Restore a real station gate and play through the upper ledge, then claim once.
            var gate=new SliceGame(data);
            gate.EnterBout(1);
            var game=new SliceGame(data);
            Expect(game.RestoreCheckpoint(gate.Checkpoint())&&game.Arena&&!game.Exhibition,"campaign gate");
            game.Input("fire");game.OilHit(5);Expect(game.HitChain==0,"oil breaks chain");
            game.Input("retry");
            void Step(int axis=0)=>game.Tick(1f/60,axis);
            for(int i=0;i<1100&&!game.Lost&&game.BossPhase==1;i++){
                if(DuelChecks.Oil(game))game.Input("jump");
                game.Input("fire");Step();
            }
            for(int i=0;i<75&&!game.Grounded;i++)Step();
            Expect(game.BossPhase==2&&game.Input("jump"),"jump for star");
            for(int i=0;i<90&&!game.StarTaken;i++)Step(game.X<604?1:0);
            Expect(game.StarTaken&&game.arenaCanopies[1].CoinTaken,"station star and platform coin");
            for(int i=0;i<1200&&!game.Shield&&!game.Lost;i++){
                if(DuelChecks.Oil(game))game.Input("jump");
                game.Input("fire");Step();
            }
            for(int i=0;i<30;i++)Step();
            int coins=game.Coins;
            Expect(game.Shield&&!game.Lost&&game.Input("turbo"),"station finisher");
            for(int i=0;i<120&&game.Arena;i++)Step(1);
            Expect(game.Id=="04.07"&&game.StyleCoins>0&&game.Coins==coins+game.StyleCoins,$"risk payout {game.Id} coins {coins}->{game.Coins} bonus {game.StyleCoins} style {game.StyleRank}/{game.StylePoints} replies {game.RiskReplies} star {game.StarTaken} hp {game.Life}");
            coins=game.Coins;
            game.AwardRelic(0);
            Expect(game.Coins==coins&&game.StarTaken,"only once");
            var restored=new SliceGame(data);
            Expect(restored.RestoreCheckpoint(game.Checkpoint())&&restored.Coins==coins&&restored.Relic(0),"trophy + coins");
            Console.WriteLine("PASS 19–21: transition, pause, camera off, burst, contact, expiry, cap, station star, one payout and restore");
        }
    }
}
