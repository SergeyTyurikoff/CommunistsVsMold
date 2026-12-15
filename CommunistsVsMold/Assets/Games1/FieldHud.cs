using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal bool TurboCue => !OnRoad && (Id=="03.10"||Id=="03.11"||Id=="03.13");
        internal bool Dashing => dash>0;
        internal bool CanJump => Grounded && !Sliding;
        internal bool CanDash => !Mushroom && !Sliding && !Flash && dash<=0;
        internal bool CanSlide => !Mushroom && !Flash && CanJump && Height==0;
        internal bool CanDrop => (OnRoad||Arena) && !PanelOpen && !Lost && !Flow.Done && !Flash && Height>0 && Grounded;
        internal bool CanTransform => Shield && Charge>=1 && !Flash && !Switching && !Sliding;
        internal bool CanSwitch => !Mushroom && !Switching && !Flash && Flow.Campaign.Items.Contains("pistol");

        // Resolve keyboard digits here so the introduction and the scripted shop keep their choices.
        private string NumberAction(int digit) => Id=="03.05" ? (digit==1?"drink":"medkit")
            : OnRoad||Arena ? (digit==1?"quickWater":"quickMedkit") : (digit==1?"wake":"sleep");
    }

    public sealed partial class SliceStage
    {
        const string Brass="AD7E42", DarkBrass="604A33", Soot="151513", Ivory="FFE7B0";

        void FieldHud(SliceGame g)
        {
            bool field=g.OnRoad||g.Arena, tutorial=g.Id=="03.10", primed=tutorial||g.Id=="03.11";
            bool mold=g.Mushroom, learned=g.Flow.Campaign.Skills.Contains("turbo");
            string accent=mold?Lime:Gold;
            float hurt=field&&!mold&&!g.Lost?g.Hurt:0;
            // Hurt starts at .37 s. Reserve the first .13 s for the pain frame.
            bool impact=hurt>0, pain=hurt>.24f;
            Box(0,622,1280,98,Soot,key:"panel");
            Box(0,622,1280,3,Brass);
            Box(0,625,1280,2,"443020");
            Box(0,717,1280,3,DarkBrass);
            // The portrait sits slightly above the rail, with a second keyline at the print edge.
            Box(9,598,120,120,Soot,key:"panel");
            Box(11,600,116,116,pain?"E76A49":accent);
            Box(13,602,112,112,Black);
            int face=(mold||(impact&&!pain))?887:0;
            Art(impact?"hudimpact":"hudfaces",69,711,106,face+3,3,face+884,884);
            if(g.Lost)Box(16,605,106,106,"471A1AB5");
            Box(141,627,232,25,null,"В. И. ЛЕНИН",18,accent);
            Gauge(653,g.Life/100,"Жизнь    "+(int)Math.Ceiling(g.Life)+" / 100",g.Life<25?"C02C20":"972F25");
            float duration=g.Arena?3:6;
            Gauge(685,primed?1:mold?g.TurboTime/duration:g.Charge,
                primed?"Турбо    /    готово":
                mold?"Турбо    "+g.TurboTime.ToString("0.0")+" с":
                learned?"Турбо    "+(int)(100*g.Charge)+" %":"Турбо    /    закрыто",mold?Leaf:"236356");

            Divider(387);
            Box(403,626,160,24,null,"ИНВЕНТАРЬ",16,Ivory);
            Box(566,626,133,24,null,g.Coins+" мон.",17,Gold);
            bool heal=g.BagAvailable&&g.Life<100;
            Slot(403,4,"1","quickWater",heal&&g.Drinks>0,count:g.Drinks);
            Slot(479,5,"2","quickMedkit",heal&&g.Medkits>0,count:g.Medkits);
            Slot(555,6,"I","bag",g.BagAvailable);
            Slot(631,7,"B","store",g.StoreAvailable);

            Divider(710);
            Box(725,626,293,24,null,"СПОСОБНОСТИ",16,Ivory);
            Slot(725,0,"W","jump",field&&g.CanJump,!g.Grounded||g.Flow.Pending=="jump");
            Slot(801,1,"Shift","dash",field&&g.CanDash,g.Dashing||g.Flow.Pending=="dash");
            bool canDrop=g.CanDrop;
            Slot(877,2,canDrop?"S Спуск":"S","slide",canDrop||(field&&g.CanSlide),g.Sliding||g.Flow.Pending=="slide");
            Slot(953,3,"T","turbo",tutorial||g.CanTransform,primed||mold||g.CanTransform);
            Divider(1033);

            if(!field){
                Box(1046,627,220,24,null,tutorial?"НОВЫЙ НАВЫК":"ПРЕВРАЩЕНИЕ",16,accent);
                Box(1047,653,219,59,tutorial?Leaf:Black,tutorial?"T    /    Турбо":"Enter    /    Дальше",
                    18,Cream,tutorial?"turbo":"next");
                return;
            }

            string item=g.Flow.Selected switch{
                "obrez"=>"Обрез","pistol"=>"Пистолет","mosin"=>"Винтовка Мосина",_=>"Без оружия"
            };
            Box(1046,627,220,24,null,mold?"ПРЕВРАЩЕНИЕ":"В РУКАХ",16,accent);
            Box(1047,653,219,59,mold?"24352B":"2A231C",key:g.CanSwitch&&!g.Lost?"switch":"panel");
            Box(1047,653,4,59,mold?Lime:Red);
            Box(1055,655,205,29,null,mold?"Ленин-гриб":item,20);
            string detail=mold?(g.Arena?"К РОТшильду!":"Разогнано   "+g.Scattered+" / 3")
                :(g.Flow.Selected switch{
                    "mosin"=>"Q    /    Навылет","pistol"=>"Q    /    Быстрый",
                    "obrez"=>g.CanSwitch?"Q    /    Веер":"ЛКМ    /    Веер",_=>"A / D    Идти"
                })
                +(g.Ammo>0?"    × "+g.Ammo:"");
            Box(1055,683,205,24,null,detail,16,accent);
            Box(1100,20,180,44,Black,"R    /    Снова",17,Gold,"retry");
            if(g.Lost)Box(0,598,1280,122,"140B0938",key:"panel");
        }

        void Gauge(int y,float amount,string label,string color)
        {
            Box(141,y,232,27,"362D25");
            Box(143,y+2,228*Unit(amount),23,color);
            Box(143,y+2,228*Unit(amount),2,"FFF2BE39");
            Box(141,y,232,27,null,label,16);
        }

        void Divider(int x)
        {
            Box(x,633,2,77,DarkBrass);
            Box(x-1,634,4,4,Brass);
            Box(x-1,705,4,4,Brass);
        }

        void HudIcon(int index,float cx,float foot,int size)
        {
            int col=(index%4)*443, row=index<4?0:444;
            Art("hudicons",cx,foot,size,col+5,row+5,col+439,row+438);
        }

        void Slot(int x,int index,string keycap,string action,bool ready,bool active=false,int count=-1)
        {
            // Consume unavailable clicks as well, so they cannot fall through to the scene.
            string border=active?(index==3?Lime:Gold):ready?Brass:DarkBrass;
            Box(x,650,65,64,border,key:ready?action:"panel");
            HudIcon(index,x+32.5f,712,60);
            if(!ready&&!active)Box(x+2,652,61,60,"120F0BAB");
            int keyWidth=keycap.Length==1?21:keycap.Length<=5?43:65;
            Box(x,694,keyWidth,20,active?border:"382A1C",keycap,15,active?Black:Cream);
            if(count>=0)Box(x+43,650,22,21,count>0?Red:Black,count.ToString(),16);
        }
    }
}
