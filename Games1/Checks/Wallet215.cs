using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        public static void Wallet215(CampaignData data)
        {
            void Expect(bool condition, string label)
            {
                if (!condition) throw new Exception("215 " + label);
            }

            SliceGame Road(string scene, int start = 220)
            {
                var game = new SliceGame(data);
                Expect(game.Flow.RestoreCheckpoint(scene, "obrez", false, false), scene);
                game.ResetStage();
                game.WorldX = start;
                game.StartRoad();
                return game;
            }

            Foe Defeat(SliceGame game, bool reinforcement = false)
            {
                var foe = new Foe((int)game.WorldX + 250, Foe.Courier) { Reinforcement = reinforcement };
                game.Damage(foe, 9);
                Expect(foe.Health == 0, "test foe defeated");
                return foe;
            }

            var early = Road("02.03", 3750);
            int startingCash = early.Coins;
            Expect(early.Input("store") && early.WaterPrice == 8 && early.Input("buyWater") &&
                early.Coins == startingCash - 8 && early.Drinks == 1, "opening water is affordable");
            Expect(early.Input("close"), "leave opening shop");
            int beforeKills = early.Coins;
            for (int i = 0; i < 3; i++) Defeat(early);
            Expect(early.Coins == beforeKills + 4, "opening defeats and tutorial combo keep their payout");

            var road = Road("04.01");
            road.Coins = 250;
            road.RareMask = RareTag;
            road.SaveBag();
            string entry = road.Checkpoint();
            const int reinforcements = 34;
            for (int i = 0; i < reinforcements; i++) Defeat(road, true);
            Expect(road.Coins == 250 && road.DropCount == 0 && road.Wins == reinforcements &&
                road.Chain == reinforcements && road.ComboPulse > 0 && road.PrizeLeft == 0,
                "reinforcements keep combat progression without advancing cash milestones");
            for (int i = 1; i <= 20; i++)
            {
                Foe foe = Defeat(road);
                int expected = 250 + i / 4 + 2 * (i / 3) + (i >= 8 ? 1 : 0) + (i >= 10 ? 1 : 0);
                Expect(road.Coins == expected, "ordinary victory payout " + i);
                road.Damage(foe, 9);
                Expect(road.Coins == expected && road.Chain == reinforcements + i, "duplicate defeat " + i);
            }
            int afterStreak = road.Coins;
            road.SpoilsStep(road.WorldX, ChainWindow + .01f);
            Expect(road.Chain == 0 && road.Coins == afterStreak, "streak expires without a payment");
            for (int i = 0; i < 8; i++) Defeat(road);
            Expect(road.ChainPrize == 1 && road.Coins == afterStreak + 9, "new streak can earn its own payout");
            Expect(road.Checkpoint() == entry && road.Input("retry") && road.Coins == 250 &&
                road.Chain == 0 && road.Wins == 0, "retry rolls back purse and victory cadence");
            var loaded = new SliceGame(data);
            Expect(loaded.RestoreCheckpoint(entry) && loaded.Checkpoint() == entry, "checkpoint round trip");
            for (int i = 0; i < 3; i++)
            {
                Defeat(road);
                Defeat(loaded);
            }
            Expect(road.Coins == 252 && loaded.Coins == road.Coins, "reward cadence after retry and reload");

            var markedRoad = Road("04.02", 3380);
            var mark = new Foe(6950, 0) { TacticRole = TacticRank.Mark };
            int beforeMark = markedRoad.Coins;
            markedRoad.Damage(mark, 9);
            Expect(markedRoad.OrderDone && mark.Paid == 6 &&
                markedRoad.Coins == beforeMark + 6 + OrderCoins(4), "elite and named order payouts");

            var shop = Road("06.01");
            shop.RareMask = RareTag;
            shop.run.wins = WatchmakerWins;
            shop.Coins = 21;
            var tag = marketRares[1];
            Expect(shop.Input("store") && shop.Input("guest2") && shop.ForgePrice(tag, 2) == 22,
                "late workshop discount");
            Expect(!shop.Input(tag.ForgeAction(2)) && shop.ForgeLevel(tag) == 1 && shop.Coins == 21,
                "unaffordable upgrade is rejected");
            shop.Coins++;
            Expect(shop.Input(tag.ForgeAction(2)) && shop.Coins == 0 && shop.ForgeLevel(tag) == 2 &&
                !shop.Input(tag.ForgeAction(2)), "exact purchase and duplicate action");
            Console.WriteLine("PASS 215 wallet: opening help, reinforcements, repeat rewards, checkpoints, order and forge");
        }
    }
}
