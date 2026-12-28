using System;
using System.Linq;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal static readonly string[] Equipment={"obrez","pistol","mosin","maxim","gas","conductor","special"};
        internal static readonly string[] EquipmentNames={"Обрез","Пистолет","Винтовка Мосина","Максим","Газомёт","Бортпроводница","Особый навык"};
        internal readonly PackGrid Pack=new PackGrid();
        internal int PackHover=-1,PackPin=-1,PackDrag=-1,PackTarget=-1;
        internal float PackX=0,PackY=0;
        internal bool PickingReserve { get; private set; }
        internal bool InventoryOpen=>(BagOpen||StoreOpen)&&!StreetOpen&&!CellarOpen&&!StatsOpen;
        internal int Equipped=>Array.IndexOf(Equipment,Flow.Selected);
        internal int ReserveGear {
            get {
                if(!OwnsGear(Pack.Reserve))return -1;
                int target=Pack.Reserve==Equipped?Pack.Partner:Pack.Reserve;
                return OwnsGear(target)?target:-1;
            }
        }
        internal static bool ReserveSlot(float x,float y)=>x>=1110&&x<1224&&y>=107&&y<192;
        internal bool CanAssignReserve(int id)=>InventoryOpen&&id!=Equipped&&OwnsGear(id);
        internal bool TryAssignReserve(int id){
            if(!CanAssignReserve(id))return false;
            Pack.SetPair(id,OwnsGear(Equipped)?Equipped:-1);
            PickingReserve=false;
            return true;
        }
        private bool ReserveInput(string key){
            if(!InventoryOpen)return false;
            if(key=="reserve:pick"){
                PickingReserve=!PickingReserve;
                return true;
            }
            if(key=="reserve:clear"&&PickingReserve&&Pack.Reserve>=0){
                Pack.SetPair(-1,-1);
                PickingReserve=false;
                return true;
            }
            return false;
        }
        internal bool OwnsGear(int id){
            if(id<0||id>=Equipment.Length||Flow.Campaign.ItemsConfiscated)return false;
            string item=Equipment[id];
            return ValidCheckpointSelection(Id,item)&&(Flow.Selected==item||
                (item=="special"?Flow.Campaign.Skills.Contains(item):Flow.Campaign.Items.Contains(item)));
        }
        internal bool QuickBar=>(OnRoad||Arena||Id=="03.04")&&!PanelOpen&&!Lost&&!Flow.Done&&!TwinScene&&
            !Mounted&&!ShawarmaWon&&Id!="03.12"&&!Flow.Campaign.ItemsConfiscated&&
            Flow.Campaign.Items.Contains("pistol")&&CanUseGear;
        internal bool QuickRackVisible {
            get {
                if(!QuickBar)return false;
                int count=0;
                for(int id=0;id<Equipment.Length;id++)
                    if(OwnsGear(id)&&++count==2)return true;
                return false;
            }
        }
        internal string WheelGear(int direction){
            if(!QuickBar||direction==0||!CanSwitch)return null;
            int current=Equipped;
            for(int i=1;i<Equipment.Length;i++){
                int next=(current+Math.Sign(direction)*i+Equipment.Length)%Equipment.Length;
                if(OwnsGear(next))return "quick:"+Equipment[next];
            }
            return null;
        }
        internal bool CanQuickEquip(int id)=>QuickBar&&OwnsGear(id)&&id!=Equipped&&CanSwitch&&StunLeft<=0&&!DraftOpen;
        internal bool QuickEquip(string item){
            if(item=="reserve"){
                if(!QuickRackVisible||!BagAvailable||!CanInspect||ReserveGear>=0||!BagInput("bag"))return false;
                return ReserveInput("reserve:pick");
            }
            bool pair=item=="swap";
            int previous=Equipped;
            int id=pair?ReserveGear:Array.IndexOf(Equipment,item);
            if(!CanQuickEquip(id))return false;
            Flow.RestoreSelection(Equipment[id]);
            CancelReload();burst=0;change=.08f;
            if(pair&&id==Pack.Reserve)
                Pack.SetPair(id,OwnsGear(previous)?previous:Pack.Partner);
            return true;
        }
        internal void SyncPack(){
            if(Flow.Campaign.ItemsConfiscated)return;
            int mask=0;
            for(int i=0;i<Equipment.Length;i++)if(OwnsGear(i))mask|=1<<i;
            for(int i=0;i<marketRares.Length;i++)if(HasRare(marketRares[i].Bit))mask|=1<<(PackGrid.WeaponCount+i);
            Pack.Sync(mask);
            if(Pack.Cell(PackPin)<0)PackPin=-1;
        }
        internal const int GridX=682,GridY=384,CellW=55,CellH=48;
        internal static int GridCell(float x,float y){
            if(x<GridX||x>=GridX+CellW*PackGrid.Cols||y<GridY||y>=GridY+CellH*PackGrid.Rows)return -1;
            return (int)((y-GridY)/CellH)*PackGrid.Cols+(int)((x-GridX)/CellW);
        }
        internal static int BaseWeaponClip(string item)=>item switch{"obrez"=>2,"pistol"=>8,"mosin"=>5,"maxim"=>24,_=>0};
        internal int WeaponClip(string item)=>BaseWeaponClip(item)+MagazineKitBonus(Array.IndexOf(Equipment,item));
        internal int RoundsFor(string item)=>magazineRounds.TryGetValue(item,out int n)?Math.Min(n,WeaponClip(item)):WeaponClip(item);
        internal string ItemName(int id)=>id>=PackGrid.WeaponCount?marketRares[id-PackGrid.WeaponCount].Name:
            id==2&&MagazineKitBonus(id)>0?"Мосина «Семёрка»":EquipmentNames[id];
        internal string ShortItemName(int id)=>id switch{
            2=>MagazineKitBonus(id)>0?"«Семёрка»":"Мосина",5=>"Удар",6=>"Навык",_=>ItemName(id)
        };
        internal string ItemGrade(int id)=>id switch{
            >=PackGrid.WeaponCount=>"Редкость",
            2 when MagazineKitBonus(id)>0=>"Уникальное",
            _ when MagazineKitBonus(id)>0||HasMastery(Equipment[id])=>"Улучшено",
            _=>"Штатное"
        };
        internal string ItemDetail(int id){
            if(id>=PackGrid.WeaponCount){
                var rare=marketRares[id-PackGrid.WeaponCount];
                return $"Редкость · ур. {ForgeLevel(rare)}\n{RareEffect(rare)}";
            }
            string item=Equipment[id];
            bool mastered=HasMastery(item);
            if(id>=4)return id switch{
                4=>$"Облако · радиус {(mastered?643:506)}",
                5=>$"Удар · толчок {(mastered?200:131)}",
                _=>mastered?"Удар вблизи · +1 к силе":"Удар вблизи"
            };
            string shot=id switch{
                0=>HumanRoadCombat?"3 луча · угол ±12°":"3 луча · угол ±8°",
                1=>"Одна цель",
                2=>HumanRoadCombat?"Навылет · попадание в голову":"Навылет",
                _=>Chapter>=6?"Автоогонь · очередь "+(mastered?4:3):"Автоогонь"
            };
            string reach=Arena?"":$" · дальн. {(item==Flow.Selected?RoadReach:WeaponReach(item))}";
            return $"{shot}\nУрон {WeaponPower(item,mastered)} · {RoundsFor(item)}/{WeaponClip(item)} патр.{reach}";
        }
        private int WeaponReach(string item)=>RivalActive||ArmedMold?1150:item switch{
            "obrez" when HumanRoadCombat=>380,
            "obrez" when EarlyControls=>480,
            "obrez" when Chapter>=4=>760,
            "pistol"=>880,"mosin"=>1100,"maxim"=>980,_=>800
        };
        private int WeaponPower(string item,bool mastered){
            int power=PowerBonus+(item=="mosin"?(mastered?3:2):1);
            if(Arena)power+= (item=="obrez"?1:0)+(Ammo>0?1:0);
            return power*(ArmedMold?(Chapter==12||Arena?3:4):1);
        }
    }

    public sealed partial class SliceStage
    {
        void ItemIcon(int id,float cx,float cy,float width,float height){
            if(id<PackGrid.WeaponCount)WeaponSeal(id,cx,cy,width,height);
            else MarketRareSeal((int)cx,(int)cy,SliceGame.MarketRares[id-PackGrid.WeaponCount].Bit);
        }

        void WeaponSeal(int id,float cx,float cy,float width,float height){
            float scale=Math.Min(width/72,height/34);
            float x=cx-36*scale,y=cy-17*scale;
            int start=marks.Count;
            void Ink(float left,float top,float w,float h,string color)=>
                Box(x+left*scale,y+top*scale,w*scale,h*scale,color);
            void Print(params float[] points){
                for(int i=0;i<points.Length;i++)points[i]*=scale;
                Cutout(x,y,72*scale,34*scale,MarketPaper,points);
            }
            switch(id){
                case 0:
                    Print(3,24,16,15,28,14,32,8,66,8,66,19,29,20,13,31,3,31);
                    Ink(34,12,32,2,MarketInk);
                    Ink(43,15,16,2,MarketInk);
                    Ink(20,21,4,5,MarketGold);
                    break;
                case 1:
                    Print(14,7,59,7,59,17,37,17,31,33,16,33,20,16,14,15);
                    Ink(27,10,26,2,MarketInk);
                    Ink(20,22,10,2,MarketInk);
                    Ink(19,27,9,2,MarketInk);
                    Ink(34,17,9,3,MarketGold);
                    break;
                case 2:
                    Print(1,21,18,14,28,13,32,9,71,9,71,13,54,13,51,17,37,17,29,21,17,20,4,29);
                    Ink(56,6,3,4,MarketGold);
                    Ink(30,18,4,7,MarketGold);
                    Ink(34,14,15,2,MarketInk);
                    break;
                case 3:
                    Print(4,8,18,6,23,10,51,10,51,13,70,13,70,17,51,17,51,20,27,20,21,31,15,31,19,20,4,18);
                    Ink(23,13,25,2,MarketInk);
                    Ink(23,17,25,1,MarketInk);
                    for(int i=0;i<4;i++)Ink(29+5*i,21+i,3,4,MarketGold);
                    break;
                case 4:
                    Print(7,10,16,5,39,5,48,11,48,15,67,15,67,21,48,21,38,28,16,28,7,23);
                    for(int i=0;i<4;i++)Ink(17+6*i,9,2,15,MarketInk);
                    Ink(55,12,10,2,MarketGold);
                    break;
                case 5:
                    Print(8,28,38,13,43,6,56,2,64,5,66,12,58,18,44,19,13,33);
                    Ink(46,8,13,2,MarketInk);
                    Ink(43,13,14,2,MarketInk);
                    break;
                case 6:
                    Print(6,15,23,9,30,4,45,5,66,12,65,19,51,17,42,19,36,16,28,24,16,25,11,30,5,25);
                    Ink(38,9,4,3,MarketInk);
                    Ink(47,20,14,3,MarketGold);
                    break;
            }
            for(int i=start;i<marks.Count;i++)marks[i].equipmentIcon=true;
        }

        void QuickRack(SliceGame g){
            if(!g.QuickRackVisible)return;
            const int left=1046, width=220, y=650;
            int equipped=g.Equipped,reserve=g.ReserveGear;
            int count=0;
            for(int i=0;i<SliceGame.Equipment.Length;i++)if(g.OwnsGear(i))count++;
            int card=width/count;
            int x=left;
            Box(left,626,width,90,MarketInk,key:"panel");
            Box(left,627,106,21,MarketSlate,equipped<0?"В РУКЕ":g.ShortItemName(equipped),14,MarketGold,
                g.CanSwitch?"switch":"panel");
            string pair=reserve>=0?"↔  "+g.ShortItemName(reserve):"В запас";
            bool setPair=reserve<0&&g.BagAvailable&&g.CanInspect;
            Box(1155,627,111,21,g.CanQuickEquip(reserve)||setPair?MarketPine:MarketSlate,pair,
                14,MarketIvory,g.CanQuickEquip(reserve)?"quick:swap":setPair?"quick:reserve":"panel");
            for(int i=0;i<SliceGame.Equipment.Length;i++){
                if(!g.OwnsGear(i))continue;
                string item=SliceGame.Equipment[i];
                bool held=i==equipped, spare=i==reserve;
                Box(x,y,card-2,37,held?"FFD66C":spare?"80C9AB":"88643F",key:held?"panel":"quick:"+item);
                Box(x+2,y+2,card-6,33,held?"68411E":spare?MarketPine:"201A17");
                ItemIcon(i,x+(card-2)/2f,y+11,card-7,18);
                int capacity=g.WeaponClip(item);
                int rounds=g.RoundsFor(item);
                string ammo=capacity==0?"—":$"{rounds}/{capacity}";
                Box(x+1,y+20,card-4,15,null,ammo,12,capacity>0&&rounds==0?"FF9C7D":MarketIvory);
                x+=card;
            }
            string status=g.Reloading?"Перезарядка":g.CanReload?"TAB / Перезарядить":
                g.MagazineCapacity>0?"Магазин заряжен":equipped>=0?"ЛКМ / Атака":"";
            int reloadWidth=g.Ammo>0?156:width;
            Box(left,690,reloadWidth,23,g.CanReload?MarketPine:MarketSlate,key:g.CanReload?"reload":"panel");
            if(g.Reloading)Box(left,690,reloadWidth*Unit(g.ReloadProgress),23,MarketPine);
            Box(left,690,reloadWidth,23,null,status,14,MarketIvory);
            if(g.Ammo>0)Box(left+reloadWidth+2,690,width-reloadWidth-2,23,MarketSlate,$"Бонус ×{g.Ammo}",13,MarketGold);
        }
    }
}
