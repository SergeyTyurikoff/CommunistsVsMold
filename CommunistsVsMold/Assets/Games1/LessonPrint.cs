namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void LessonPrint(SliceGame g)
        {
            int currentStep = g.LessonStep;
            int playedSteps = g.LessonMask;
            string cue;
            switch (currentStep)
            {
                case 0:
                    cue = "Держи D и иди";
                    break;
                case 1:
                    cue = g.EarlyControls?"Пробел / W — прыжок":"Жми W и прыгай";
                    break;
                case 2:
                    cue = g.EarlyControls?"Держи Shift и беги":"Жми Shift и рвани";
                    break;
                case 3:
                    cue = g.OnDeck ? "Жми S для спуска" : "Жми S и скользи";
                    break;
                default:
                    cue = g.WorldX < g.Goal ? "Кипяток справа" :
                          g.WorldX > g.Goal ? "Кипяток слева" : "Кипяток здесь";
                    break;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            cue=currentStep switch{0=>"Стик вправо",1=>"Кнопка «Прыжок»",2=>"Бег вправо",3=>g.OnDeck?"Спуск":"Подкат",_=>cue};
#endif
            Box(332, 17, 250, 50, Cream);
            Box(334, 15, 246, 54, Cream);
            Box(336, 21, 4, 42, Red);
            Box(344, 20, 230, 44, null, cue, 23, Black);

            DrawStep(0, "Ход");
            DrawStep(1, "Прыжок");
            DrawStep(2, g.EarlyControls?"Бег":"Рывок");
            DrawStep(3, "Подкат");
            DrawStep(4, "Кипяток");

            void DrawStep(int index, string label)
            {
                const int width = 76;
                int x = 591 + index * 82;
                int center = x + width / 2;
                bool active = index == currentStep;
                bool played = index < 4 && (playedSteps & (1 << index)) != 0;
                string paper = active ? Red : played ? Cream : "362D25";
                string ink = active ? Cream : played ? Black : "DFC9A5";

                Box(x, 17, width, 50, paper);
                Box(x + 2, 15, width - 4, 54, paper);
                Box(x, 39, width, 25, null, label, 16, ink);

                if (active)
                {
                    Box(center - 5, 23, 3, 12, Gold);
                    Box(center - 2, 25, 3, 8, Gold);
                    Box(center + 1, 27, 3, 4, Gold);
                    float band = 12 + 48 * g.LessonPulse;
                    Box(center - band / 2, 65, band, 2, Gold);
                }
                else if (played)
                {
                    Box(center - 7, 28, 3, 3, Red);
                    Box(center - 4, 31, 3, 3, Red);
                    Box(center - 1, 28, 3, 3, Red);
                    Box(center + 2, 25, 3, 3, Red);
                    Box(center + 5, 22, 3, 3, Red);
                }
                else
                {
                    Box(center - 5, 28, 10, 2, "A58765");
                }
            }
        }
    }
}
