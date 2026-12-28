using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void EnemyActing(SliceGame g, SliceGame.Foe e, int start, float x, bool flip)
        {
            if (e.Health <= 0 && e.Strain == SliceGame.FoeStrain.Explosive)
                DrawBlast(e, x, SliceGame.BlastFuse);
            if (e.Health <= 0 || e.Crew || e.Ceiling || e.Walker || e.Kind != LastKind.Plain || marks.Count <= start)
                return;

            // Both foe draw paths emit the body after their warning marks.
            var body = marks[marks.Count - 1];
            if (body.art == null || body.w <= 0f || body.h <= 0f)
                return;

            float direction = flip ? 1f : -1f;
            float distance = g.WorldX - e.World;
            float stride = (float)Math.Sin(e.Travel * Math.PI / (e.Style == SliceGame.Foe.Courier ? 46f : 34f));
            float lean;
            float size = 1f;
            if (e.PounceWindup)
            {
                lean=-9f*e.PounceProgress;
                size-=.13f*e.PounceProgress;
            }
            else if (e.PounceFlight)
            {
                lean=8+22*e.PounceProgress;
            }
            else if (e.PounceImpact > 0f)
            {
                lean = 13f * (1f - e.PounceProgress);
                size -= .17f * (1f - e.PounceProgress);
            }
            else if (e.Hop > 0f)
            {
                float phase = 1f - Unit(e.Hop / .49f);
                lean = 22f * (phase - .5f) * (float)Math.Sin(phase * Math.PI);
            }
            else if (e.Windup > 0f)
            {
                float charge=e.ChargeUp;
                lean=-2f-(e.WindingWave||e.Lob?12f:6f)*charge*charge;
            }
            else if (e.Tactic == SliceGame.TacticPhase.Windup)
            {
                float warning = SliceGame.TacticAttack(e.TacticRole).Lead * g.WarningScale;
                float charge = 1f - Unit(e.TacticTime / warning);
                lean = -3f - 9f * charge;
                size -= .08f * charge;
            }
            else if (e.Slam > 0f || e.Sprint > 0f)
            {
                lean = e.Slam > 0f ? 10f * Unit(e.Slam / .29f) : 8f + 2f * stride;
            }
            else if (e.Style == SliceGame.Foe.Spitter && !e.Returning && e.OrbTime > 2.08f)
            {
                lean = 7f * Unit((e.OrbTime - 2.08f) / .12f);
            }
            else
            {
                float stop = e.Style switch { SliceGame.Foe.Brute => 93f, SliceGame.Foe.Spitter => distance > 0f ? 190f : 605f, _ => 53f };
                float pace = e.Active && !e.Braced && !e.Dormant && e.Rise <= 0f && e.Stagger <= 0f
                    ? Unit((Math.Abs(distance) - stop) / 32f) : 0f;
                float breath = (float)Math.Sin(g.Time * 3.2f + e.World * .013f);
                lean = 1.4f * breath * (1f - pace) + (4f + 2.5f * stride) * pace;
                size += .01f * breath * (1f - pace) + .018f * stride * pace;
            }

            float hit = Unit(e.HitPulse / .14f);
            float recoil = distance > 0f ? -1f : 1f;
            float angle = direction * lean * (1f - hit) + recoil * 9f * hit;
            double radians = angle * Math.PI / 180.0;
            float sine = (float)Math.Sin(radians), cosine = (float)Math.Cos(radians);

            // Preserve the registered foot, including the atlas cell's original lift.
            float footX = body.x + body.w * .5f, footY = body.y + body.h;
            body.w *= size;
            body.h *= size;
            body.x = footX - cosine * body.w * .5f + sine * body.h;
            body.y = footY - sine * body.w * .5f - cosine * body.h;
            body.angle = angle;

            if (e.SkywayTell > 0f || e.SkywayStrike || e.SkywayGuard && e.EarlySkywayDropSide != 0)
            {
                float edge=e.SkywayEdge-g.CameraX,y=612f-e.SkywayLanding;
                float reach=SliceGame.SkywayDropReach;
                Box(edge-reach,y-6,reach*2,6,Red);
                Box(edge-reach,y-4,reach*2*Unit(1-e.SkywayTell/(SliceGame.SkywayDropLead*g.WarningScale)),2,Gold);
                Stroke(edge,y-12,edge,y-29,3,Gold);
            }
            if (e.Strain == SliceGame.FoeStrain.Commander)
            {
                Stroke(x-26,e.Foot-18,x,e.Foot-31,5,Gold);
                Stroke(x,e.Foot-31,x+26,e.Foot-18,5,Gold);
            }
            else if (g.CommanderFor(e)!=null)
            {
                Box(x-17,e.Foot-12,34,4,Gold);
            }
            if(e.Strain==SliceGame.FoeStrain.Absorber)
                Blot(x,e.Top+55,e.StrainTime>0f?11:17,e.StrainTime>0f?Cream:Lime);

            if(e.Slam>0f||e.Sprint>0f){
                // A short expanding fan of dust follows the planted boot, on either tier.
                float t=1-Unit(e.Slam>0?e.Slam/.29f:e.Sprint/.46f);
                for(int i=0;i<5;i++){
                    float side=e.Slam>0&&i%2==0?direction:-direction;
                    float px=x+side*(17+(51+13*i)*t);
                    float py=e.Foot-4-(10+6*(i%3))*4*t*(1-t);
                    float width=(1-t)*14;
                    Stroke(px,py,px+side*width,py-3,3,i%2==0?Gold:Cream);
                }
            }
            if (e.Stagger > .16f)
            {
                // Three spinning flecks distinguish a stun from ordinary recoil.
                for (int i=0; i<3; i++)
                {
                    double orbit=g.Time*11+i*2.0944;
                    float px=x+29*(float)Math.Cos(orbit);
                    float py=e.Top+10+7*(float)Math.Sin(orbit);
                    Cutout(px-6,py-6,12,12,Black,6,0,12,6,6,12,0,6);
                    Cutout(px-4,py-4,8,8,Gold,4,0,8,4,4,8,0,4);
                }
            }

            if (hit <= 0f || e.Windup > 0f || e.Slam > 0f)
                return;

            float inkX = x + recoil * (body.w * .43f + (1f - hit) * 16f * e.Scale);
            float inkY = footY - body.h * .48f;
            float ink = hit * e.Scale;
            Stroke(inkX, inkY, inkX + recoil * 26f * ink, inkY - 11f * ink, 5f * ink, Red);
            Stroke(inkX, inkY + 9f * e.Scale, inkX + recoil * 17f * ink, inkY + 5f * e.Scale, 3f * ink, Gold);
        }
    }
}
