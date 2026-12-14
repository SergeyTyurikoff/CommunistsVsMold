using System.Linq;

namespace Kommunisty.Games1
{
    public sealed class SliceFlow
    {
        private static readonly string[] TrainingActions = { "move", "jump", "dash", "slide", "water" };
        private const string Training = "02.02";
        private const string Clear = "02.03";
        private const string Finale = "02.09";

        private int trainingStep;
        private bool completed;

        public SliceFlow(CampaignData data)
        {
            Campaign = new CampaignFlow(data);
        }

        public CampaignFlow Campaign { get; }
        public bool Done => completed || Campaign.IsFinished;
        public bool FoundSecret { get; private set; }
        public string Selected { get; private set; } = "";

        private string Scene => Campaign.CurrentScene.id;

        public string Pending => Scene switch
        {
            Training => TrainingActions[trainingStep],
            Clear => "clear",
            _ => ""
        };

        public bool Next()
        {
            if (Done || Pending.Length != 0)
                return false;

            if (Scene == Finale)
            {
                completed = true;
                return true;
            }

            if (!Campaign.Advance())
                return false;

            if (Scene == "01.06")
                Selected = "obrez";
            else if (Scene == "02.06")
                Selected = "pistol";

            return true;
        }

        public bool Choose(bool wake) => !Done && Campaign.ChooseIntro(wake);

        public bool Signal(string action)
        {
            if (Done)
                return false;

            switch (Scene)
            {
                case Training when action == Pending:
                    if (++trainingStep == TrainingActions.Length)
                    {
                        trainingStep = 0;
                        return Campaign.Advance();
                    }
                    return true;
                case Clear when action == Pending:
                    return Campaign.Advance();
                case Finale when action == "secret" && !FoundSecret:
                    FoundSecret = true;
                    return true;
                default:
                    return false;
            }
        }

        public void Restart()
        {
            Campaign.Restart();
            trainingStep = 0;
            completed = false;
            FoundSecret = false;
            Selected = "";
        }

        public bool RetryTraining()
        {
            if (Done || (Scene != Training && Scene != Clear))
                return false;

            Campaign.JumpToScene(Training);
            trainingStep = 0;
            return true;
        }

        public bool Cycle()
        {
            if (Done || !Campaign.Items.Contains("pistol"))
                return false;

            Selected = Selected == "pistol" ? "obrez" : "pistol";
            return true;
        }
    }
}
