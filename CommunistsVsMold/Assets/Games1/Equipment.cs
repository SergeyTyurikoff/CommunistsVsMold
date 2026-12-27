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
        internal bool InventoryOpen=>(BagOpen||StoreOpen)&&!StreetOpen&&!CellarOpen&&!StatsOpen;
        internal int Equipped=>Array.IndexOf(Equipment,Flow.Selected);
        internal bool OwnsGear(int id){
            if(id<0||id>=Equipment.Length||Flow.Campaign.ItemsConfiscated)return false;
            string item=Equipment[id];
            return ValidCheckpointSelection(Id,item)&&(Flow.Selected==item||
                (item=="special"?Flow.Campaign.Skills.Contains(item):Flow.Campaign.Items.Contains(item)));
        }
        internal bool QuickBar=>(OnRoad||Arena||Id=="03.04")&&!PanelOpen&&!Lost&&!Flow.Done&&!TwinScene&&
            !Mounted&&!ShawarmaWon&&Id!="03.12"&&Flow.Campaign.Items.Contains("pistol")&&CanUseGear;
        internal string WheelGear(int direction){
            if(!QuickBar||direction==0||!CanSwitch)return null;
            int current=Equipped;
            for(int i=1;i<Equipment.Length;i++){
                int next=(current+Math.Sign(direction)*i+Equipment.Length)%Equipment.Length;
                if(OwnsGear(next))return "quick:"+Equipment[next];
            }
            return null;
        }
        internal bool QuickEquip(string item){
            int id=Array.IndexOf(Equipment,item);
            if(!QuickBar||!OwnsGear(id)||item==Flow.Selected||!CanSwitch||StunLeft>0||DraftOpen)return false;
            Flow.RestoreSelection(item);
            CancelReload();burst=0;change=.08f;
            return true;
        }
        internal void SyncPack(){
            int mask=0;
            for(int i=0;i<Equipment.Length;i++)if(OwnsGear(i))mask|=1<<i;
            for(int i=0;i<marketRares.Length;i++)if(HasRare(marketRares[i].Bit))mask|=1<<(7+i);
            Pack.Sync(mask);
            if(Pack.Cell(PackPin)<0)PackPin=-1;
        }
        internal const int GridX=682,GridY=384,CellW=55,CellH=48;
        internal static int GridCell(float x,float y){
            if(x<GridX||x>=GridX+CellW*PackGrid.Cols||y<GridY||y>=GridY+CellH*PackGrid.Rows)return -1;
            return (int)((y-GridY)/CellH)*PackGrid.Cols+(int)((x-GridX)/CellW);
        }
        internal static int WeaponClip(string item)=>item switch{"obrez"=>2,"pistol"=>8,"mosin"=>5,"maxim"=>24,_=>0};
        internal int RoundsFor(string item)=>magazineRounds.TryGetValue(item,out int n)?n:WeaponClip(item);
        internal string ItemName(int id)=>id>=7?marketRares[id-7].Name:EquipmentNames[id];
        internal string ItemDetail(int id){
            if(id>=7){
                var rare=marketRares[id-7];
                return rare.Effect+"   ·   ур. "+ForgeLevel(rare);
            }
            if(id>=4)return id==4?"Облако газа":id==5?"Удар с отбрасыванием":"Удар вблизи";
            string item=Equipment[id];
            bool enhanced=(MasterMask&(1<<Array.IndexOf(MasterIds,item)))!=0;
            int power=PowerBonus+(id==2?(enhanced?3:2):1);
            return $"Урон {power}    ·    Патроны {RoundsFor(item)}/{WeaponClip(item)}";
        }
    }

    public sealed partial class SliceStage
    {
        // Use the same artwork as the held items, including their ink transparency.
        void ItemIcon(int id,float cx,float cy,float width,float height){
            void Sprite(string name,float aspect,int l=0,int t=0,int r=0,int b=0){
                float h=Math.Min(height,width/aspect);
                Art(name,cx,cy+h*.5f,h,l,t,r,b,width:h*aspect);
                marks[marks.Count-1].equipmentIcon=true;
            }
            switch(id){
                case 0: Sprite("arms",2.5f,434,236,991,424);break;
                case 1: Sprite("arms",1.56f,448,684,798,918);break;
                case 2: Sprite("arms",3.42f,362,1204,1008,1420);break;
                case 3: Sprite("maxim",1.93f,450,162,1530,708);break;
                case 4: Sprite("bellows",1.07f);break;
                case 5: Sprite("inspector",.68f);break;
                case 6: Sprite("snapjaw",2.05f);break;
                default: MarketRareSeal((int)cx,(int)cy,SliceGame.MarketRares[id-7].Bit);break;
            }
        }
        void QuickRack(SliceGame g){
            if(!g.QuickBar)return;
            int count=0;
            for(int i=0;i<SliceGame.Equipment.Length;i++)if(g.OwnsGear(i))count++;
            if(count<2)return;
            int width=count<=3?80:63;
            int x=1266-count*width;
            const int y=552;
            Box(x-4,y-4,count*width+6,70,"130F0EE8",key:"panel");
            for(int i=0;i<SliceGame.Equipment.Length;i++){
                if(!g.OwnsGear(i))continue;
                string item=SliceGame.Equipment[i];
                bool held=g.Flow.Selected==item;
                Box(x,y,width-2,62,held?"FFD66C":"88643F",key:held?"panel":"quick:"+item);
                Box(x+2,y+2,width-6,58,held?"68411E":"201A17");
                ItemIcon(i,x+width/2-1,y+22,width-9,38);
                Box(x+2,y+42,width-6,18,held?MarketGold:"352C22",i switch{
                    0=>"Обрез",1=>"Пистолет",2=>"Мосина",3=>"Максим",4=>"Газомёт",5=>"Удар",_=>"Навык"
                },i==1&&width<70?12:14,held?MarketInk:MarketIvory);
                x+=width;
            }
        }
    }
}
