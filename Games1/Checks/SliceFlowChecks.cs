using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public static class SliceFlowChecks
    {
        public static void Run(CampaignData data)
        {
            var flow = new SliceFlow(data);
            At(flow, "01.01");
            Check(!flow.Choose(true) && !flow.Cycle() && flow.Selected == "", "initial controls");
            Step(flow, "01.02");
            Step(flow, "01.03");
            Check(!flow.Next() && !flow.Signal("wake") && flow.Pending == "", "choice gate");
            At(flow, "01.03");
            Check(flow.Choose(false) && flow.Done && !flow.Next() && !flow.Choose(true), "sleep ending");
            At(flow, "01.04");

            ReachTraining(flow);
            Check(flow.Signal("move") && flow.Pending == "jump", "first training action");
            Check(flow.RetryTraining() && flow.Pending == "move", "retry during training");
            FinishTraining(flow);
            Check(flow.RetryTraining() && flow.Pending == "move", "retry from clear gate");
            At(flow, "02.02");
            Check(!flow.Signal("clear"), "clear before training");
            FinishTraining(flow);
            Check(flow.Signal("clear"), "clear accepted");
            At(flow, "02.04");
            Check(flow.Pending == "" && !flow.RetryTraining() && !flow.Cycle(), "after clear");
            ReachFinale(flow);
            Check(!flow.Signal("clear") && !flow.FoundSecret, "finale before secret");
            Check(flow.Signal("secret") && flow.FoundSecret && !flow.Done, "secret accepted");
            At(flow, "02.09");
            Check(!flow.Signal("secret"), "duplicate secret");
            FinishSlice(flow);

            ReachTraining(flow);
            FinishTraining(flow);
            Check(flow.Signal("clear"), "clear after restart");
            ReachFinale(flow);
            FinishSlice(flow);
            Check(!flow.FoundSecret, "secret is optional");
        }

        private static void ReachTraining(SliceFlow flow)
        {
            flow.Restart();
            At(flow, "01.01");
            Check(!flow.Done && !flow.FoundSecret && flow.Selected == "" && flow.Pending == "" &&
                  flow.Campaign.Items.Count == 0, "restart");
            Step(flow, "01.02");
            Step(flow, "01.03");
            Check(flow.Choose(true), "wake");
            At(flow, "01.05");
            Step(flow, "01.06");
            Check(flow.Selected == "obrez" && !flow.Cycle() && flow.Selected == "obrez", "obrez selection");
            foreach (string scene in new[] { "01.07", "01.08", "01.09", "01.10", "01.11", "02.01", "02.02" })
                Step(flow, scene);
        }

        private static void FinishTraining(SliceFlow flow)
        {
            foreach (string action in new[] { "move", "jump", "dash", "slide", "water" })
            {
                At(flow, "02.02");
                Check(flow.Pending == action && !flow.Next() && !flow.Signal("clear") &&
                      !flow.Signal(null) && flow.Pending == action, "training gate for " + action);
                Check(flow.Signal(action) && !flow.Signal(action), "accept once: " + action);
            }

            At(flow, "02.03");
            Check(flow.Pending == "clear" && !flow.Next() && !flow.Signal("water"), "clear gate");
            At(flow, "02.03");
        }

        private static void ReachFinale(SliceFlow flow)
        {
            Step(flow, "02.05");
            Check(!flow.Cycle() && !flow.Signal("secret"), "before pistol and finale");
            Step(flow, "02.06");
            Check(flow.Selected == "pistol" && flow.Cycle() && flow.Selected == "obrez", "pistol selection");
            Step(flow, "02.07");
            Check(flow.Selected == "obrez" && flow.Cycle() && flow.Selected == "pistol", "selection persists");
            Step(flow, "02.08");
            Step(flow, "02.09");
            Check(!flow.Done && flow.Pending == "" && flow.Cycle() && flow.Selected == "obrez", "finale controls");
        }

        private static void FinishSlice(SliceFlow flow)
        {
#if LONG_LEVELS
            Step(flow, "03.01");
            Step(flow, "03.02");
            Step(flow, "03.03");
            Step(flow, "03.04");
            Check(!flow.Next() && flow.Selected == "mosin" && flow.Cycle() && flow.Cycle() &&
                  flow.Cycle() && flow.Selected == "mosin" && flow.Signal("target"), "third slot");
            Check(!flow.Next() && flow.Signal("supply"), "shop");
            Step(flow, "03.07");
            Step(flow, "03.08");
            Check(!flow.Campaign.ThirstActive && flow.Campaign.Skills.Contains("turbo"), "cure and turbo");
            Step(flow, "03.09");
            Step(flow, "03.10");
            Check(!flow.Next() && flow.Signal("turbo"), "activation");
            Step(flow, "03.12");
            Check(!flow.Next() && flow.Signal("cross"), "cross");
            Step(flow, "03.14");
            foreach(string id in new[]{"04.01","04.02","04.03","04.04","04.05","04.06"})
                Step(flow,id);
            Check(!flow.Next() && flow.Signal("battle") && !flow.Signal("battle"),"single victory");
            At(flow,"04.07");
            Step(flow,"05.01"); Step(flow,"05.02");
            Check(flow.Campaign.Skills.Contains("bounce"),"bounce unlock");
            Step(flow,"05.03"); Step(flow,"05.04"); Step(flow,"05.05");
            foreach(var pair in new[]{(6,9),(7,8),(8,4)})
                for(int n=1;n<=pair.Item2;n++)Step(flow,$"0{pair.Item1}.0{n}");
            Check(!flow.Campaign.Items.Contains("conductor")&&flow.Campaign.Items.Contains("gas"),"restored gear");
            foreach(var part in new[]{(9,5),(10,16),(11,7),(12,8)})
                for(int n=1;n<=part.Item2;n++)Step(flow,$"{part.Item1:00}.{n:00}");
            Check(flow.Done &&flow.Campaign.Blackout&& !flow.Next() && !flow.Signal("secret") && !flow.Cycle(), "quarry");
#else
            Check(flow.Next() && flow.Done && !flow.Next() && !flow.Signal("secret") &&
                  !flow.Cycle() && !flow.RetryTraining(), "slice ending");
            At(flow, "02.09");
#endif
        }

        private static void Step(SliceFlow flow, string scene)
        {
            if(scene==SliceFlow.ShawarmaMeal)
                Check(!flow.Next() && flow.FinishShawarma() && !flow.FinishShawarma(), "single shawarma victory");
            else Check(flow.Next(), "advance to " + scene);
            At(flow, scene);
        }

        private static void At(SliceFlow flow, string scene)
        {
            Check(flow.Campaign.CurrentScene.id == scene, "expected scene " + scene);
        }

        private static void Check(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
