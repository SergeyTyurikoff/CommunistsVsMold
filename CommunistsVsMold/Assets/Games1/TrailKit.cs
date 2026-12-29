using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal const int KitStart=PackGrid.LegacyCount, PouchId=KitStart, ShockId=12, ScopeId=13, FlareId=14;
        internal static readonly (string name,string benefit,int cost,int chapter)[] Kits={
            ("Подсумок","Три попадания подряд ускоряют перезарядку на 20%",32,4),
            ("Амортизаторы","После тяжёлого удара оглушение короче на 35%",38,6),
            ("Оптическая насадка","При наведении на миг отмечает уязвимое место",44,8),
            ("Сигнальная ракета","На 2 секунды отвлекает рядовых. Запас до двух",12,4)
        };

        // The layout is a preference. Ownership, slots and ammunition belong to the run.
        struct KitState
        {
            internal int Owned, Active, Flares;
            internal int Code=>Owned | Active<<3 | Flares<<6;
            internal static bool TryDecode(int code,out KitState kit){
                kit=new KitState {Owned=code&7,Active=(code>>3)&7,Flares=code>>6};
                return kit.Flares is >=0 and <=2 && (kit.Owned&kit.Active)==kit.Active && kit.Active!=7;
            }
        }
        internal bool KitPage {get;private set;}
        internal int Flares=>run.kit.Flares;
        internal int ActiveKitCount=>CountBits(run.kit.Active);
        internal bool KitActive(int id)=>id>=KitStart&&id<FlareId&&(run.kit.Active&(1<<(id-KitStart)))!=0;
        internal bool OwnKit(int id)=>id==FlareId?Flares>0:id>=KitStart&&id<FlareId&&(run.kit.Owned&(1<<(id-KitStart)))!=0;
        internal string KitDetail(int id)=>id switch{
            PouchId=>"3 попадания подряд\nПерезарядка на 20% быстрее",
            ShockId=>"Тяжёлый удар\nОглушение короче на 35%",
            ScopeId=>"Метка при наведении\nУрон не меняется",
            _=>$"В наличии  {Flares} / 2\nОтвлекает рядовых на 2 с"
        };

        internal string KitBlock(int id){
            var kit=Kits[id-KitStart];
            if(kit.chapter>Chapter)return "С главы "+kit.chapter;
            if(id==FlareId?Flares==2:OwnKit(id))return id==FlareId?"Запас полон":"Куплено";
            if(!Pack.CanAdd(id))return "Нет места";
            if(kit.cost>Coins)return "Не хватает "+(kit.cost-Coins)+" мон.";
            return null;
        }
        internal bool CanLaunch=>BagAvailable&&OnRoad&&!StoreOpen&&!Arena&&!RivalActive&&!Mounted&&
            !ShawarmaFight&&!Talking&&StunLeft<=0&&FlareLeft<=0&&Flares>0&&Array.Exists(Enemies,CanDistract);
        bool CanDistract(Foe e)=>e.Health>0&&Visible(e)&&!Hidden(e)&&!Entering(e)&&
            e.Kind is LastKind.Plain or LastKind.Lizard or LastKind.Dumpling or LastKind.Hood &&
            !e.Crew&&!e.PackLeader&&!e.Cloudpants&&!e.Dormant&&!e.Walker&&!WaitingForLastLine(e);

        bool KitInput(string key){
            if(!InventoryOpen||PickingReserve)return false;
            if(StoreOpen&&!WorkshopOpen&&key=="kitPage"){
                KitPage=!KitPage;
                return true;
            }
            if(StoreOpen&&KitPage&&key!=null&&key.StartsWith("orderKit:",StringComparison.Ordinal)
                &&int.TryParse(key.Substring(9),out int id)&&id>=KitStart&&id<=FlareId){
                SyncPack();
                if(KitBlock(id)!=null)return false;
                Coins-=Kits[id-KitStart].cost;
                if(id==FlareId)run.kit.Flares++;
                else{
                    int bit=1<<(id-KitStart);
                    run.kit.Owned|=bit;
                    if(ActiveKitCount<2)run.kit.Active|=bit;
                }
                PackPin=id;
                SyncPack();
                return true;
            }
            if(key=="fitKit"&&PackPin>=KitStart&&PackPin<FlareId&&OwnKit(PackPin)){
                if(!KitActive(PackPin)&&ActiveKitCount>=2)return false;
                run.kit.Active^=1<<(PackPin-KitStart);
                if(!KitActive(PouchId))pouchHits=0;
                if(!KitActive(ScopeId))scopeTarget=null;
                return true;
            }
            if(key=="launchKit"&&BagOpen&&PackPin==FlareId&&CanLaunch){
                run.kit.Flares--;
                FlareLeft=2;
                flareWorld=WorldX;
                PackPin=-1;SyncPack();
                SetSupplyPanel(SupplyPanel.Closed);
                return true;
            }
            return false;
        }

        internal float DoseLineLeft {get;private set;}
        internal string DoseLine=>GreenDoses switch{
            1=>"Согревает. А почему руки зелёные?",
            2=>"Второй раз уже почти вкусно.",
            _=>"Товарищи, кто здесь кому лекарство?"
        };
        internal float FlareLeft {get;private set;}
        internal float flareWorld;
        internal int pouchHits;
        internal Foe scopeTarget;
        internal float scopeLeft;
        float reloadDuration;
        void ResetKitTimers(){
            pouchHits=0;
            scopeTarget=null;
            scopeLeft=FlareLeft=DoseLineLeft=0;
        }
        void StepKit(float dt){
            DoseLineLeft=Math.Max(0,DoseLineLeft-dt);
            FlareLeft=Math.Max(0,FlareLeft-dt);
            if(!OnRoad||!Tracking||!KitActive(ScopeId)||Flow.Campaign.ItemsConfiscated||Mounted||ShawarmaFight){
                scopeTarget=null;return;
            }
            Foe best=null;
            float closest=156;
            foreach(var e in Enemies){
                if(e.Health<=0||!Visible(e)||Hidden(e)||Entering(e)||e.Dormant||WaitingForLastLine(e))continue;
                float dist=Math.Abs(CursorX-(e.World-CameraX))+Math.Max(0,Math.Max(CursorY-e.Foot,e.Top-CursorY));
                if(dist<closest){best=e;closest=dist;}
            }
            if(best!=scopeTarget){scopeTarget=best;scopeLeft=.78f;}
            scopeLeft=Math.Max(0,scopeLeft-dt);
        }
        bool Distract(Foe e,float dt){
            if(FlareLeft<=0||!CanDistract(e)||e.PounceFlight||e.Hop>0||e.Ceiling)return false;
            e.Direction=flareWorld<e.World?-1:1;
            e.Windup=e.Sprint=e.Slam=0;
            e.Cooldown=Math.Max(.28f,e.Cooldown);
            e.Stagger=Math.Max(0,e.Stagger-dt);
            return true;
        }
    }

    public sealed partial class SliceStage
    {
        static readonly (int l,int t,int r,int b)[] kitCuts={
            (55,103,574,538),(835,9,1046,619),(2,797,624,1086),(682,677,1196,1224)
        };
        void KitPrint(int id,float cx,float cy,float width,float height){
            var (l,t,r,b)=kitCuts[id-SliceGame.KitStart];
            float h=Math.Min(height,width*(b-t)/(r-l));
            Art("g1kit",cx,cy+h/2,h,l,t,r,b);
            marks[marks.Count-1].equipmentIcon=true;
        }
        void KitShop(SliceGame g){
            MarketFrame(15,"СНАРЯЖЕНИЕ",g.Coins+" мон.    ·    Надето "+g.ActiveKitCount+" / 2");
            Box(38,81,576,38,MarketSlate,"Два места на поясе. Ракеты хранятся отдельно.",16,MarketIvory);
            for(int i=0;i<4;i++){
                int id=SliceGame.KitStart+i,y=126+122*i;
                var kit=SliceGame.Kits[i];
                string reason=g.KitBlock(id);
                Box(38,y,576,116,MarketCut);
                Box(40,y+2,572,112,MarketInk);
                Box(42,y+4,111,108,"171514");
                KitPrint(id,98,y+58,99,97);
                Box(157,y+4,453,31,MarketPaper,kit.name+"   ·   "+kit.cost+" мон.",18,MarketInk);
                Box(157,y+37,453,35,null,kit.benefit,15,MarketIvory);
                Box(157,y+77,188,27,MarketSlate,id==SliceGame.FlareId?$"Запас  {g.Flares} / 2":
                    g.KitActive(id)?"На поясе":g.OwnKit(id)?"В рюкзаке":PackGrid.Width(id)+" × "+PackGrid.Height(id),15,MarketCut);
                MarketTradeButton(351,y+77,259,reason??"Купить",reason==null?"orderKit:"+id:null);
            }
            Box(38,620,576,34,MarketInk,"Выберите предмет в рюкзаке справа, чтобы надеть или снять.",15,MarketCut);
            Box(38,660,576,29,MarketPine,"←    К товарам",16,MarketIvory,"kitPage");
        }
        void KitAction(SliceGame g){
            bool rocket=g.PackPin==SliceGame.FlareId;
            bool busy=!rocket&&!g.KitActive(g.PackPin)&&g.ActiveKitCount>=2;
            string label=rocket?(g.StoreOpen?"Откройте рюкзак в бою":g.CanLaunch?"Запустить ракету":"Нет цели для ракеты"):
                g.KitActive(g.PackPin)?"Снять с пояса":busy?"Сначала снимите другой предмет":"Надеть на пояс";
            string action=rocket?(g.CanLaunch?"launchKit":null):busy?null:"fitKit";
            Box(962,580,270,54,action==null?MarketSlate:MarketPine,label,15,MarketIvory,action??"panel");
        }
        void KitSignals(SliceGame g){
            if(!g.OnRoad||g.Lost||g.PanelOpen)return;
            if(g.scopeTarget is { Health: >0 } e&&g.scopeLeft>0&&g.Visible(e)&&g.KitActive(SliceGame.ScopeId)){
                float x=e.World-g.CameraX, y=e.Top+15;
                for(int s=-1;s<=1;s+=2){
                    Stroke(x+17*s,y-9,x+17*s,y+9,3,"9AF5F2");
                    Stroke(x+17*s,y-9,x+8*s,y-9,3,"9AF5F2");
                }
            }
            if(g.FlareLeft<=0)return;
            float fx=g.flareWorld-g.CameraX,fy=370+Math.Max(0,g.FlareLeft-1.6f)*420;
            Stroke(fx,fy,fx-18,fy+67,5,"EC5925");
            Blot(fx,fy,21+4*(float)Math.Sin(g.Time*24),"F4331D94");
            Blot(fx,fy,11,"FFDA7D");
            Blot(fx,fy,5,Cream);
        }
    }
}
