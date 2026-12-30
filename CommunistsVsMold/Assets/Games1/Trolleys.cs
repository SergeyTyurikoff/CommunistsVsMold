using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        float passiveTravel;
        internal int TrolleyCount {get; private set;}
        internal const float DeckWarningDuration = .72f;
        internal const float DeckRepairDuration = 2.4f;

        void SetTrolleys(){
            TrolleyCount=0;
            if(!DoubleEnabled)return;
            var decks=ActiveCanopies;
            float previous=origin-900;
            foreach(var deck in decks){
                // The high crossings are optional. Keep the low stairs and scripted perches fixed.
                if(deck.Height<195||deck.Height>385||deck.Home-previous<850||
                   deck.Left<origin+235||deck.Right>goal-290)continue;
                float range=62;
                foreach(var other in decks){
                    if(deck==other||Math.Abs(deck.Height-other.Height)>53)continue;
                    range=Math.Min(range,Math.Abs(deck.Home-other.Home)-deck.Half-other.Half-other.Sweep-32);
                }
                if(range<30)continue;
                deck.Sweep=range;
                previous=deck.Home;TrolleyCount++;
            }

            // These are optional Skyways shelves. Configuration leaves the starting bounds intact.
            (float lift, float fragile) = Id switch
            {
                "02.03" => (5515f, 4960f),
                "02.08" => (11460f, 11045f),
                "03.03" => (3440f, 4070f),
                "03.04" => (7235f, 6780f),
                "04.02" => (5310f, 4620f),
                _ => (0f, 0f)
            };
            if (lift == 0f) return;
            foreach (var deck in decks)
            {
                if (deck.Sweep != 0f) continue;
                if (deck.Home == lift) deck.LiftRange = 46f;
                if (deck.Home == fragile) deck.Fragile = true;
            }
        }

        void MoveTrolleys(){
            if(!DoubleEnabled||TrolleyCount==0)return;
            foreach(var deck in ActiveCanopies){
                if(deck.Sweep==0)continue;
                float old=deck.Center;
                deck.Move(Time);
                foreach(var e in Enemies){
                    if(e.Health<=0||e.Ceiling||e.Walker||e.Kind!=LastKind.Plain)continue;
                    // Keep the intended landing local to the moving deck for the whole arc.
                    if(e.Hop>0){
                        if(e.HopToY==deck.Height&&Math.Abs(e.HopToX-old)<=deck.Half+.01f)
                            e.HopToX+=deck.Delta;
                    }else if(e.Rise==deck.Height&&Math.Abs(e.World-old)<=deck.Half+.01f)
                        e.World+=deck.Delta;
                }
            }
        }

        void StepSpecialDecks(Canopy[] decks, float dt)
        {
            Canopy lift = null, fragile = null;
            foreach (var deck in decks)
            {
                if (deck.LiftRange > 0f)
                {
                    lift = deck;
                    deck.MoveLift(Time);
                }
                if (!deck.Fragile) continue;
                fragile = deck;
                if (deck.RepairLeft > 0f)
                    deck.RepairLeft = Math.Max(0f, deck.RepairLeft - dt);
                else if (deck.WarningLeft > 0f)
                {
                    deck.WarningLeft = Math.Max(0f, deck.WarningLeft - dt);
                    if (deck.WarningLeft == 0f) deck.RepairLeft = DeckRepairDuration;
                }
            }
            if (lift == null && fragile == null) return;
            foreach (var enemy in Enemies)
                StepDeckFoe(enemy, decks, lift, fragile, dt);
        }

        static Canopy StepDeckFall(Canopy[] decks, float x, float dt, ref float height, ref float speed, float floor=0f)
        {
            float end = RoadHeightAt(height, speed, dt);
            Canopy landing = null;
            foreach (var deck in decks)
            {
                if (!deck.Contains(x) || height < deck.PreviousHeight || end > deck.Height) continue;
                if (landing == null || deck.Height > landing.Height) landing = deck;
            }
            height = landing?.Height ?? Math.Max(floor, end);
            speed = landing != null || height == floor ? 0f : speed - RoadGravity * dt;
            return landing;
        }
    }

    public sealed partial class SliceStage
    {
        void DrawLift(SliceGame.Canopy deck, float x, float y, float width)
        {
            float top = RoadFloor - deck.HomeHeight - deck.LiftRange;
            for (int side = -1; side <= 1; side += 2)
            {
                float post = x + side * (width * .5f - 18f);
                ContactShadow(post, 23);
                Box(post - 4, top - 7, 8, RoadFloor - top + 7, Black);
                Box(post - 2, top - 2, 2, RoadFloor - top - 3, Brass);
                Box(post - 7, top - 7, 14, 5, Gold);
                Box(post - 7, y + 8, 14, 18, Black);
                Box(post - 5, y + 10, 10, 14, Brass);
            }
            Box(x - 15, y + 6, 30, 21, Black);
            for (int direction = -1; direction <= 1; direction += 2)
            {
                float tip = y + 16 - direction * 7;
                string ink = deck.LiftDelta * direction > 0f ? Cream : Brass;
                Stroke(x - 6, tip + direction * 5, x, tip, 2, ink);
                Stroke(x, tip, x + 6, tip + direction * 5, 2, ink);
            }
        }

        void DrawFragileCanopy(SliceGame.Canopy deck, float x, float y, float width)
        {
            bool warning = deck.WarningLeft > 0f;
            Box(x - width / 2 + 7, y + 6, width - 14, 11, Black);
            for (float stripe = x - width / 2 + 13; stripe < x + width / 2 - 13; stripe += 17)
                Stroke(stripe - 3, y + 15, stripe + 3, y + 8, 3, warning ? Gold : Brass);
            if (!warning) return;
            Box(x - 8, y - 25, 16, 20, Red);
            Box(x - 1, y - 22, 2, 8, Cream);
            Box(x - 1, y - 11, 2, 2, Cream);
            Box(x - width / 2, y + 20, width, 4, Black);
            Box(x - width / 2, y + 20, width * deck.WarningLeft / SliceGame.DeckWarningDuration, 4, Gold);
        }

        void DrawCollapsedCanopy(SliceGame.Canopy deck, float x, float y, float width)
        {
            float elapsed = SliceGame.DeckRepairDuration - deck.RepairLeft;
            if (elapsed < .38f)
            {
                for (int i = -2; i <= 2; i++)
                {
                    float px = x + i * (width / 5 + elapsed * 18);
                    float py = y + elapsed * elapsed * (380 + 65 * (i + 2));
                    Stroke(px - 8, py, px + 8, py + elapsed * i * 18, 5, i % 2 == 0 ? Brass : Black);
                }
            }
            for (float dash = x - width / 2; dash < x + width / 2 - 9; dash += 15)
                Box(dash, y + 4, 9, 2, "8C714E99");
            if (deck.RepairLeft < .55f)
            {
                float span = width * (1f - deck.RepairLeft / .55f);
                Box(x - span / 2, y + 7, span, 4, "E5AC4A99");
            }
        }

        void DrawTrolley(SliceGame g,SliceGame.Canopy deck,float y){
            float home=deck.Home-g.CameraX, x=deck.Center-g.CameraX, a=home-deck.Sweep;
            // Bronze running rail with fixed end stops, striped carriage and direction arrows.
            Box(a-6,y+28,deck.Sweep*2+12,7,Black);
            Box(a-4,y+29,deck.Sweep*2+8,2,Brass);
            for(int d=-1;d<=1;d+=2){
                float end=home+d*deck.Sweep;
                Box(end-5,y+24,10,14,Black);
                Box(end-3,y+26,6,6,Gold);
            }
            Box(x-38,y+1,76,23,Black);
            Box(x-36,y+3,72,19,Red);
            Box(x-4,y+4,8,17,Gold);
            Box(x-10,y+23,20,10,Black);
            Box(x-6,y+25,12,5,Brass);
            for(int d=-1;d<=1;d+=2){
                string ink=d*deck.Delta>0?Cream:Brass;
                for(int k=0;k<2;k++){
                    float tip=x+d*(17+12*k);
                    Stroke(tip-7*d,y+6,tip,y+12,3,ink);
                    Stroke(tip-7*d,y+18,tip,y+12,3,ink);
                }
            }
        }
    }
}
