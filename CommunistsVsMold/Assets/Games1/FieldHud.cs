using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal bool TurboCue => !OnRoad && (Id=="03.10"||Id=="03.11"||Id=="03.13");
        internal bool Dashing => dash>0;
        internal bool CanJump => Grounded && !Sliding || CanKick;
        internal bool CanDash => !Mushroom && !Sliding && (!Flash||RivalActive) && dash<=0 && CanBurst;
        internal bool CanSlide => Chapter>1 && !Mushroom && (!Flash||RivalActive) && Grounded && !Sliding && Height==0;
        internal bool CanDrop => (OnRoad||Arena) && !PanelOpen && !Lost && !Flow.Done && !Flash && (Height>0||HasCellars&&Height<0&&Height>PitBottom) && Grounded;
        internal bool CanTransform => Shield && Charge>=1 && !Flash && !Switching && !Sliding;
        internal bool CanSwitch => CanUseGear && !Switching && (!Flash||Automatic||Streaming) && Flow.Campaign.Items.Contains("pistol");

        // Resolve keyboard digits here so the introduction and the scripted shop keep their choices.
        private string NumberAction(int digit) => Id=="03.05" ? (digit==1?"drink":"ammo")
            : OnRoad||Arena ? (digit==1?"quickWater":"quickMoon") : (digit==1?"wake":"sleep");
    }

    public sealed partial class SliceStage
    {
        const string Brass="AD7E42", DarkBrass="604A33", Soot="151513", Ivory="FFE7B0";

        void FieldHud(SliceGame g,bool underAttack,bool lowLife)
        {
            bool field=g.OnRoad||g.Arena, tutorial=g.Id=="03.10", primed=tutorial;
            bool mold=g.Mushroom||g.Chapter==12, learned=g.Flow.Campaign.Skills.Contains("turbo");
            bool sick=mold||g.Infection>=.66f;
            string accent=sick?Lime:g.Capital?"FFE197":Gold;
            float hurt=field&&!mold&&!g.Lost?g.Hurt:0;
            // Hurt starts at .37 s. Reserve the first .13 s for the pain frame.
            bool impact=hurt>0, pain=hurt>.24f;
            if(g.StunLeft>0){
                float x=Math.Max(10,Math.Min(1090,g.X-90));
                Box(x,156,180,30,Soot,"ОГЛУШЕНИЕ",16,Gold);
                Box(x,186,180*g.StunLeft/1.6f,5,Gold);
            }
            Box(0,622,1280,98,sick?"162619":g.Capital?"342411":Soot,key:"panel");
            Box(0,622,1280,3,sick?Leaf:g.Capital?Gold:Red);
            Box(0,625,1280,2,"443020");
            Box(0,717,1280,3,sick?Leaf:g.Capital?Gold:SupplyRed);
            // The portrait sits slightly above the rail, with a second keyline at the print edge.
            bool level=(g.Points>0||g.Unclaimed>0)&&g.CanInspect;
            if(level&&!underAttack){
                float pulse=2.5f+2f*(float)Math.Sin(g.Time*5);
                Box(9-pulse,598-pulse,120+2*pulse,120+2*pulse,"FFD46E77");
            }
            Box(9,598,120,120,level?Gold:Soot,key:level?"stats":"panel");
            Box(11,600,116,116,pain?"E76A49":accent);
            Box(13,602,112,112,Black);
            int face=(mold||g.Infection>=.83f||g.LockedFace||g.Flicker||g.AutoMold||(impact&&!pain))?887:0;
            Art(impact?"hudimpact":"hudfaces",69,711,106,face+3,3,face+884,884);
            if(!impact)InfectedPlate(g);
            for(int i=0;i<Math.Min(g.GreenDoses,5);i++)
                Blot(24+15*i,706,4,"B3E059");
            if(g.Lost)Box(16,605,106,106,"471A1AB5");
            if(level&&!underAttack)Box(85,603,39,26,Gold,"+"+Math.Max(g.Points,g.Unclaimed),17,Black,"stats");
            RankBar(g,accent);
            if(!underAttack&&!g.FieldAction&&g.Points>0&&g.CanInspect&&!g.PanelOpen&&g.OnRoad)
                Box(862,20,216,44,Gold,"C   /   Улучшить   +"+g.Points,18,Black,"stats");
            float duration=g.Arena?3:g.MoldRoad?SliceGame.RamDuration:6;
            if(g.Chapter==12)Gauge(685,1,"Плесень",Leaf);
            else if(g.MoldHunt)Gauge(685,Math.Max(g.Mutation,g.TurboTime)/(g.MoldRoad?duration:9.3f),"ОХОТА    "+Math.Ceiling(Math.Max(g.Mutation,g.TurboTime))+" с",Leaf);
            else if(g.Chapter>=6)Gauge(685,g.AutoMold?g.Croc/5:g.Id=="07.03"?g.Charge:1,
                g.Id=="07.03"?(g.AutoMold?"Крокодил   "+Math.Ceiling(g.Croc)+" с":g.CanSnap?"T    /    Крокодил":g.Mastered?"Второе дыхание  ·  +1 к удару":"Достоинство"):g.Baggage?"Без багажа":g.WhiteMarch?"Газомёт    /    E":"Смена    /    Q",Leaf);
            else if(g.Chapter==5)Gauge(685,g.BounceKnown?1-g.BounceDelay/2.5f:0,!g.BounceKnown?"Подскок    /    скоро":g.BounceDelay>0?"Подскок    "+g.BounceDelay.ToString("0.0")+" с":"Т    /    Подскок",Leaf);
            else if(g.Arena&&!g.Shield)Gauge(685,0,"Таран    /    финал боя","236356");
            else if(g.Id=="03.13"&&!g.OnRoad)Gauge(685,1,"Гриб   /   T",Leaf);
            else if(g.CanRam||g.CanTransform)Gauge(685,1,"T    /    Гриб готов",Leaf);
            else if(g.Id=="03.11"&&!mold)Gauge(685,1,"Превращение…",Leaf);
            else if(!mold&&learned&&g.Charge>=1)Gauge(685,1,"Гриб  /  "+g.FungusBlock,DarkBrass);
            else Gauge(685,primed?1:mold?g.TurboTime/duration:g.Charge,
                primed?"Гриб    /    готово":
                g.Id=="03.11"?"Гриб":mold?"Гриб    "+Math.Max(g.TurboTime,g.Mutation).ToString("0.0")+" с":
                learned?"Гриб    "+(int)(100*g.Charge)+" %  ·  "+Math.Ceiling((1-g.Charge)*7)+" с":"Гриб    /    закрыто",mold?Leaf:"236356");

            Divider(387);
            bool needWater=g.BagAvailable&&!g.Lost&&g.Life<=g.MaxLife*.46f;
            bool useMoon=g.PreferMoon;
            string supplies=needWater?(useMoon?"2  /  САМОГОНКА":g.Drinks>0?"1  /  КИПЯТОК":"НАЙДИТЕ ЛЕЧЕНИЕ"):"ЗАПАСЫ";
            if(needWater||!underAttack)
                Box(403,626,160,24,needWater?"852F27":null,supplies,15,needWater?Cream:"D6BC93",
                    needWater?(useMoon?"quickMoon":g.Drinks>0?"quickWater":null):null);
            if(lowLife)Box(566,626,133,24,"852F27","МАЛО ОЗ",15,Cream);
            else if(!underAttack)Box(566,626,133,24,null,g.Coins+" мон.",17,Gold);
            bool heal=g.BagAvailable&&g.Life<g.MaxLife;
            Slot(403,4,"1","quickWater",heal&&g.Drinks>0,count:g.Drinks);
            if(g.MoonshineUnlocked)Slot(479,5,"2","quickMoon",g.CanDrinkMoon,useMoon,count:g.Medkits);
            Slot(555,6,"I","bag",g.BagAvailable);
            Slot(631,7,"B","store",g.StoreAvailable);

            if(g.Chapter==7&&!g.BagAvailable)Box(403,653,296,58,Black,"БАГАЖ ИЗЪЯТ",18,Gold);
            Divider(710);
            if(g.StrikeUnlocked){
                Box(725,625,303,26,g.CanPounce?Leaf:DarkBrass,
                    "X  /  НАСКОК"+(g.StrikeCooldown>0?"    "+g.StrikeCooldown.ToString("0.0")+" с":""),
                    16,g.CanPounce?Cream:Gold,"pounce");
            }else if(!underAttack)Box(725,626,293,24,null,"СПОСОБНОСТИ",15,"D6BC93");
            Slot(725,0,g.EarlyControls?"W/Space":"W","jump",field&&g.CanJump,!g.Grounded||g.Flow.Pending=="jump");
            if(g.EarlyControls)Slot(801,1,"Shift",null,false,g.SprintHeld);
            else Slot(801,1,g.DoubleEnabled&&!g.Grounded?"В воздухе":"Shift","dash",field&&g.CanDash,g.Dashing||g.Flow.Pending=="dash");
            bool canDrop=g.CanDrop;
            if(g.Chapter>1||canDrop)Slot(877,2,canDrop?"S Спуск":"S","slide",canDrop||(field&&g.CanSlide),g.Sliding||g.Flow.Pending=="slide");
            if(learned||g.CanSnap||g.CanBounce)Slot(953,3,g.Id is "03.10" or "03.11" or "03.12"?"?":"T","turbo",g.CanSnap||g.CanBounce||g.CanFungus&&!g.SpecialContext,g.CanSnap||g.AutoMold||g.CanBounce||primed||mold||g.CanRam||g.CanTransform);
            Divider(1033);

            if(g.QuickRackVisible){
                if(field&&!g.FieldAction)Box(1100,20,180,44,Black,"R    /    Снова",17,Gold,"retry");
                return;
            }
            int capacity=g.MagazineCapacity;
            if(!field&&capacity==0){
                Box(1046,627,220,24,null,tutorial?"НОВЫЙ НАВЫК":"ПРЕВРАЩЕНИЕ",16,accent);
                Box(1047,653,219,59,tutorial?Leaf:Black,tutorial?"Нажать кнопку":g.Mushroom?"ГРИБ":"ОБЫЧНАЯ ФОРМА",
                    18,Cream,tutorial?"turbo":null);
                return;
            }

            string item=HeldName(g);
            if(capacity>0){
                int rounds=g.MagazineRounds;
                Box(1046,627,g.Ammo>0?136:220,24,null,$"МАГАЗИН   {rounds} / {capacity}",16,rounds==0?"E76A49":Gold);
                if(g.Ammo>0)Box(1182,627,84,24,null,"Бонус ×"+g.Ammo,14,accent);
            }else Box(1046,627,220,24,null,g.ArmedMold?(g.Chapter==12?"ПЛЕСЕНЬ   /   ×3":"ГРИБ   /   ×4"):mold?"ПРЕВРАЩЕНИЕ":"В РУКАХ",15,mold?accent:"D6BC93");
            Box(1047,653,219,59,mold?"24352B":"2A231C",key:g.CanSwitch&&!g.Lost?"switch":"panel");
            Box(1047,653,4,59,mold?Lime:Red);
            bool companion=g.Flow.Selected=="conductor";
            if(companion)Art("shaurmator",1069,677,18,0,200,1536,850,width:38);
            Box(companion?1085:1055,655,companion?174:205,capacity>0?20:29,null,mold&&!g.ArmedMold?"Ленин-гриб":item+(g.PowerBonus>0&&g.Flow.Selected!=""&&!companion?"  +"+g.PowerBonus:""),companion?17:19);
            string detail=g.Mounted?"ЛКМ Огонь / F Таран":g.ArmedMold?(g.Arena?"D    /    Таран":"Q    /    Смена"):mold?(g.Arena?"К РОТшильду!":g.RoadRam?"Таран   × "+g.Scattered:"Разогнано   "+g.Scattered+" / "+SliceGame.RushPoints.Length)
                :(g.Flow.Selected switch{
                    "maxim"=>"Держи ЛКМ / F","gas"=>"ЛКМ    /    Облако","conductor"=>"ЛКМ / F    Навесом",
                    "special"=>g.CanSnap?"T   /   Крокодил":"ЛКМ    /    Удар","mosin"=>"ЛКМ    /    Навылет","pistol"=>"ЛКМ / Быстрый огонь",
                    "obrez"=>"ЛКМ    /    Веер",_=>"A / D    Идти"
                })
                +(capacity==0&&g.Ammo>0?"    × "+g.Ammo:"");
            Box(1055,capacity>0?675:683,205,capacity>0?17:24,null,detail,16,accent);
            if(g.Reloading){
                Box(1055,693,205,17,"3D3125",key:"panel");
                Box(1055,693,205*Unit(g.ReloadProgress),17,"655340");
                Box(1055,693,205,17,null,"Перезарядка",14,Cream);
            }else if(g.CanReload){
                Box(1055,693,205,17,DarkBrass,"TAB / Перезарядить",14,Cream,"reload");
            }
            if(field&&!g.FieldAction)Box(1100,20,180,44,Black,"R    /    Снова",17,Gold,"retry");
            if(g.Lost)Box(0,598,1280,122,"140B0938",key:"panel");
        }

        static string HeldName(SliceGame g)=>g.Flow.Selected switch{
                "maxim"=>"Максим","conductor"=>"Шаурматор","gas"=>"Газомёт",
                "special"=>g.AutoMold?"Крокодил":g.Chapter==7?"Достоинство":"Член","obrez"=>"Обрез","pistol"=>"Пистолет","mosin"=>"Винтовка Мосина",_=>"Без оружия"
            };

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
            string border=active?(index==3?Lime:Gold):ready?"655340":"362E25";
            Box(x,650,65,64,border,key:ready?action:"panel");
            Box(x+1,651,63,62,"211D19");
            if(index==5)MarketBottle(x+32,654,MoonGreen);
            else HudIcon(index,x+32.5f,694,42);
            if(!ready&&!active)Box(x+1,651,63,44,"120F0BA8");
            Box(x+1,695,63,18,active?border:ready?"3D3125":"29241F",keycap,14,active?Black:ready?Cream:"AF9F8C");
            if(count>0)Box(x+44,650,21,21,Black,count.ToString(),16,Gold);
        }
    }
}
