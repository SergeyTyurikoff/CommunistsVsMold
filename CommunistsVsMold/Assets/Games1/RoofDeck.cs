using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        private const float RoofCarLength = 480f;
        private const float RoofPoleSpacing = 520f;

        private void RoofDeck(SliceGame g)
        {
            RoofTelegraph(g.CameraX * 0.68f + g.TrainOffset/41f * 72f);

            float wind = g.CameraX * 0.2f + g.TrainOffset/41f * 194f;
            RoofWind(30f - wind, 489f, 48f);
            RoofWind(238f - wind, 521f, 68f);
            RoofWind(252f - wind, 526f, 30f);
            RoofWind(642f - wind * 0.82f, 509f, 57f);
            RoofWind(934f - wind * 0.82f, 477f, 36f);
            RoofWind(1147f - wind, 534f, 72f);

            Box(0f, 544f, 1280f, 78f, "24343C");
            Box(0f, 546f, 1280f, 4f, "AC8E65");
            Box(0f, 550f, 1280f, 8f, "55767A");
            Box(0f, 558f, 1280f, 5f, "ABB8A0");
            Box(0f, 560f, 1280f, 2f, "F8DA9B");
            Box(0f, 563f, 1280f, 13f, "819E9B");
            Box(0f, 576f, 1280f, 16f, "587D80");
            Box(0f, 592f, 1280f, 13f, "46636D");
            Box(0f, 605f, 1280f, 7f, "314952");
            Box(0f, 608f, 1280f, 2f, "647F80");
            Box(0f, 611f, 1280f, 1f, "91A299");
            Box(0f, 612f, 1280f, 2f, "D8BE88");
            Box(0f, 614f, 1280f, 2f, "674849");
            Box(0f, 616f, 1280f, 6f, "293641");
            Box(0f, 618f, 1280f, 1f, "997657");

            float firstCar = -RoofOffset(g.CameraX, RoofCarLength);
            for (float car = firstCar; car < 1320f; car += RoofCarLength)
            {
                if (car > -12f)
                    RoofJoint(car);

                float vent = car + 196f;
                if (vent > -96f && vent < 1292f)
                    RoofVent(vent);

                for (float offset = 120f; offset < RoofCarLength; offset += 120f)
                {
                    float rib = car + offset;
                    if (rib > -8f && rib < 1310f)
                        RoofRib(rib);
                }
            }
        }

        private static float RoofOffset(float distance, float period)
        {
            float offset = distance % period;
            return offset < 0f ? offset + period : offset;
        }

        private void RoofTelegraph(float distance)
        {
            float firstPole = -RoofOffset(distance + 16f, RoofPoleSpacing) - 16f;
            for (float pole = firstPole; pole < 1304f; pole += RoofPoleSpacing)
            {
                float middle = pole + RoofPoleSpacing * 0.5f;
                float next = pole + RoofPoleSpacing;
                Stroke(pole - 10f, 398f, middle - 10f, 407f, 1f, "858471");
                Stroke(middle - 10f, 407f, next - 10f, 398f, 1f, "858471");
                Stroke(pole + 12f, 405f, middle + 12f, 414f, 1f, "888875");
                Stroke(middle + 12f, 414f, next + 12f, 405f, 1f, "888875");

                Stroke(pole + 1f, 389f, pole - 9f, 552f, 8f, "735D4A");
                Stroke(pole - 2f, 391f, pole - 12f, 551f, 2f, "B19069");
                Stroke(pole - 16f, 409f, pole + 18f, 409f, 5f, "655B49");
                Stroke(pole - 17f, 407f, pole + 17f, 407f, 1f, "B6A37B");
                Stroke(pole - 10f, 398f, pole - 10f, 408f, 4f, "626758");
                Stroke(pole + 12f, 404f, pole + 12f, 408f, 4f, "626758");
            }
        }

        private void RoofWind(float offset, float y, float length)
        {
            float x = RoofOffset(offset + 96f, 1472f) - 96f;
            Stroke(x, y, x + length, y - 2f, 1f, "E8E2B78C");
        }

        private void RoofJoint(float x)
        {
            Stroke(x, 548f, x - 27f, 605f, 12f, "293740");
            Stroke(x - 6f, 546f, x - 34f, 609f, 2f, "BA9971");
            Stroke(x + 7f, 547f, x - 21f, 609f, 2f, "A5B6A8");
            Stroke(x + 2f, 552f, x - 22f, 604f, 2f, "56626A");
            Box(x - 36f, 614f, 14f, 8f, "202A32");
        }

        private void RoofVent(float x)
        {
            Stroke(x + 2f, 545f, x + 90f, 548f, 9f, "455E63");
            Box(x - 10f, 538f, 101f, 9f, "2D444C");
            Box(x - 8f, 538f, 97f, 2f, "BDA67B");
            Box(x, 518f, 82f, 20f, "31474F");
            Box(x + 5f, 515f, 72f, 3f, "E4C18A");
            Box(x + 1f, 518f, 80f, 5f, "A69F7D");
            Box(x + 2f, 523f, 5f, 14f, "788980");
            Stroke(x + 12f, 526f, x + 74f, 526f, 2f, "172E37");
            Stroke(x + 12f, 530f, x + 74f, 530f, 2f, "172E37");
            Stroke(x + 12f, 534f, x + 74f, 534f, 2f, "172E37");
            Stroke(x + 13f, 527.5f, x + 73f, 527.5f, 1f, "A7A689");
        }

        private void RoofRib(float x)
        {
            Stroke(x, 547f, x - 27f, 609f, 2f, "344D55");
            Stroke(x - 3f, 550f, x - 17f, 582f, 1.5f, "D7CA98");
            Stroke(x + 13f, 554f, x + 63f, 554f, 1f, "9DB1A1");
            Box(x - 17f, 584f, 3f, 2f, "DBC99A");
            Box(x - 24f, 600f, 3f, 2f, "A9A08A");
        }

        void RoofCoverDeck(SliceGame g)
        {
            float start=g.RoofCover.Left-g.CameraX,end=g.RoofCover.Right-g.CameraX;
            float left=Math.Max(0,start),right=Math.Min(1280,end);
            if(right<=left)return;
            const float top=612-SliceGame.RoofCoverHeight;
            Box(left,top,right-left,23,"253940");
            Box(left,top,right-left,3,"C4D8A5");
            Box(left,top+7,right-left,3,"719169");
            for(float x=start+12;x<end-16;x+=45){
                if(x< -18||x>1280)continue;
                Stroke(x,top+5,x+15,top+20,3,"A7BC8D");
                Box(x+20,top+15,4,3,"91A88A");
            }
        }
    }
}
