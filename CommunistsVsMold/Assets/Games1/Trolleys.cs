using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        float passiveTravel;
        internal int TrolleyCount {get; private set;}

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
    }

    public sealed partial class SliceStage
    {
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
