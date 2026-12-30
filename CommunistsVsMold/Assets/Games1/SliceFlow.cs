using System.Linq;

namespace Kommunisty.Games1
{
    public sealed class SliceFlow
    {
        private static readonly string[] TrainingActions = { "move", "jump", "dash", "slide", "water" };
        private const string Training = "02.02";
        private const string Clear = "02.03";
        private const string Finale = "12.08";
        internal const string Shawarma = "09.04";
        internal const string ShawarmaMeal = "09.05";

        internal int LessonMask { get; private set; }
        internal int LessonStep {
            get {
                for (int i=0;i<4;i++) if ((LessonMask & (1<<i))==0)return i;
                return 4;
            }
        }
        private bool completed;
        internal string LastPracticeScene { get; set; }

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
            Training => TrainingActions[LessonStep],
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
            if (Done || Scene == Shawarma || Pending.Length != 0)
                return false;

            if (Scene == Finale || Scene == LastPracticeScene || Scene == ShawarmaMeal && LastPracticeScene == Shawarma)
            {
                completed = true;
                return true;
            }

            return Advance();
        }

        internal bool FinishShawarma() => !Done && Scene == Shawarma && Advance();

        private bool Advance()
        {
            if (!Campaign.Advance())
                return false;

            if(Scene=="09.01"&&Selected=="gas")Selected="obrez";
            if(Scene=="06.01")Selected="maxim";
            else if(Scene=="06.06")Selected="";
            else if(Scene=="07.03")Selected="special";
            else if(Scene=="07.08"||Scene=="08.01")Selected="maxim";
            else if(Scene==ShawarmaMeal)Selected="conductor";
            else if(Scene=="08.02")Selected="gas";
            else if (Scene == "01.06")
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
                case Training:
                    int index = System.Array.IndexOf(TrainingActions, action);
                    if (index < 0 || (LessonMask & (1<<index)) != 0) return false;
                    if (index == 4) {
                        if (LessonStep != 4) return false;
                        LessonMask = 0;
                        return Campaign.Advance();
                    }
                    LessonMask |= 1<<index;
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
            LessonMask = 0;
            completed = false;
            FoundSecret = false;
            Selected = "";
        }

        public bool RetryTraining()
        {
            if (Done || (Scene != Training && Scene != Clear))
                return false;

            Campaign.JumpToScene(Training);
            LessonMask = 0;
            return true;
        }

        internal void RestoreSelection(string item) => Selected=item;

        internal bool RestoreCheckpoint(string scene, string selected, bool foundSecret, bool done)
        {
            if ((scene == "01.04" && !done) || (done && scene != "01.04" && scene != "04.07" && scene != "05.05" && scene != "08.04" && scene != Finale))
                return false;
            if(selected=="conductor"&&string.CompareOrdinal(scene,"09.05")<0)selected="maxim";
            if (!Campaign.JumpToScene(scene))
                return false;

            LessonMask = 0;
            completed = done && scene == Finale;
            FoundSecret = foundSecret;
            Selected = selected;
            return true;
        }

        internal void FinishTraining()
        {
            if(Scene!=Training)return;
            LessonMask=0;
            Advance();
        }

        internal void StartSquare()
        {
            Restart();
            Campaign.JumpToScene("02.01");
            Selected = "obrez";
        }

        internal void StartLast(int chapter)
        {
            Restart();
            Campaign.JumpToScene(chapter.ToString("00",System.Globalization.CultureInfo.InvariantCulture)+".01");
            Selected="obrez";
        }

        internal void StartRoof()
        {
            Restart();
            Campaign.JumpToScene("05.01");
            Selected = "mosin";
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

        internal void StartLine(int chapter)
        {
            Restart();
            Campaign.JumpToScene(chapter==6?"06.01":chapter==7?"07.01":"08.01");
            Selected=chapter==6?"maxim":chapter==7?"":"maxim";
        }

        public bool Cycle()
        {
            if (Done || !Campaign.Items.Contains("pistol"))
                return false;

            Selected = Selected switch
            {
                "pistol" when Campaign.Items.Contains("mosin") => "mosin",
                "mosin" when Campaign.Items.Contains("maxim") => "maxim",
                "maxim" when Campaign.Items.Contains("conductor") => "conductor",
                "maxim" or "conductor" when Campaign.Items.Contains("gas") => "gas",
                "conductor" or "gas" when Campaign.Skills.Contains("special") => "special",
                "pistol" or "mosin" or "maxim" or "conductor" or "gas" or "special" => "obrez",
                _ => "pistol"
            };
            return true;
        }
    }
}
