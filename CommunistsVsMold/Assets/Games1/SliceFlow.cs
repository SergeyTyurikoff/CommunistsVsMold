using System.Linq;

namespace Kommunisty.Games1
{
    public sealed class SliceFlow
    {
        private static readonly string[] TrainingActions = { "move", "jump", "dash", "slide", "water" };
        private const string Training = "02.02";
        private const string Clear = "02.03";
        private const string Finale = "04.07";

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
            "03.04" => "target",
            "03.05" => "supply",
            "03.10" => "turbo",
            "03.12" => "cross",
            "04.06" => "battle",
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

            return Advance();
        }

        private bool Advance()
        {
            if (!Campaign.Advance())
                return false;

            if (Scene == "01.06")
                Selected = "obrez";
            else if (Scene == "02.06")
                Selected = "pistol";
            else if (Scene == "03.04" || Scene == "03.14")
                Selected = "mosin";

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
                case "03.04" when action == "target":
                case "03.05" when action == "supply":
                case "03.10" when action == "turbo":
                case "03.12" when action == "cross":
                case "04.06" when action == "battle":
                    return Advance();
                case "02.09" when action == "secret" && !FoundSecret:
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

        internal void RestoreSelection(string item) => Selected=item;

        internal bool RestoreCheckpoint(string scene, string selected, bool foundSecret, bool done)
        {
            if ((scene == "01.04" && !done) || (done && scene != "01.04" && scene != Finale))
                return false;
            if (!Campaign.JumpToScene(scene))
                return false;

            trainingStep = 0;
            completed = done && scene == Finale;
            FoundSecret = foundSecret;
            Selected = selected;
            return true;
        }

        internal void FinishTraining()
        {
            if(Scene!=Training)return;
            trainingStep=0;
            Advance();
        }

        internal void StartSquare()
        {
            Restart();
            Campaign.JumpToScene("02.01");
            Selected = "obrez";
        }

        internal void StartStation()
        {
            Restart();
            Campaign.JumpToScene("04.01");
            Selected = "mosin";
        }

        internal void StartExhibition()
        {
            Restart();
            Campaign.JumpToScene("03.01");
            Selected = "pistol";
        }

        public bool Cycle()
        {
            if (Done || !Campaign.Items.Contains("pistol"))
                return false;

            Selected = Selected switch
            {
                "pistol" when Campaign.Items.Contains("mosin") => "mosin",
                "pistol" or "mosin" => "obrez",
                _ => "pistol"
            };
            return true;
        }
    }
}
