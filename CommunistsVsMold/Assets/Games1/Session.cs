using System;
using System.Collections.Generic;
using System.Text;

namespace Kommunisty.Games1
{
    // One session per player. Hosts only persist opaque snapshots and route input.
    public sealed class GameSession
    {
        readonly CampaignData data;
        Soundscape sounds = new Soundscape();
        string checkpoint, pending, lastCue, back;
        public string Screen {get; private set;} = "home";
        public SliceGame Game {get; private set;}
        public bool Saved => !string.IsNullOrEmpty(checkpoint);
        public int Volume {get; private set;} = 60;
        public bool Camera {get; private set;} = true;
        public string Audio {get; private set;}
        public bool CanAim => Screen==null && !Game.PanelOpen && !Game.Lost && !Game.Flow.Done &&
            (Game.OnRoad||Game.Arena||Game.Id=="03.04"||Game.Id=="02.09");
        public string TakeSave(){var result=pending;pending=null;return result;}
        public GameSession(CampaignData campaign,string saved=null){
            data=campaign;
            Game=new SliceGame(data);
            if(string.IsNullOrEmpty(saved)||saved.Length>65536)return;
            var p=saved.Split('|');
            if(p.Length!=4||p[0]!="G1"||!int.TryParse(p[1],out int volume)||volume<0||volume>100)return;
            Volume=volume; Camera=p[2]!="0";
            if(p[3].Length==0)return;
            try{
                string value=Encoding.UTF8.GetString(Convert.FromBase64String(p[3]));
                if(new SliceGame(data).RestoreCheckpoint(value))checkpoint=value;
            }catch(FormatException){}
        }
        void Store(){
            pending="G1|"+Volume+"|"+(Camera?1:0)+"|"+Convert.ToBase64String(Encoding.UTF8.GetBytes(checkpoint??""));
        }
        void Save(){
            var value=Game.Checkpoint();
            if(string.IsNullOrEmpty(value))return;
            checkpoint=value;Store();
        }
        void Begin(string action){
            var next=new SliceGame(data);
            if(action=="continue"){
                if(!Saved||!next.RestoreCheckpoint(checkpoint))return;
            }else if(action.StartsWith("chapter")&&action!="chapter1")next.Input(action);
            if(next.Id=="01.01")next.EnterFromMenu();
            Game=next;
            Screen=null;lastCue=null;sounds=new Soundscape();
            sounds.Sample(next);
            if(action!="continue")Save();
        }
        public void Pause(){
            if(Screen==null)Screen="pause";
            Audio=null;
        }
        void Menu(string k){
            if(string.IsNullOrEmpty(k))return;
            if(k=="next"||k=="restart")k=Screen=="home"?(Saved?"continue":"new"):Screen=="pause"?"resume":"close";
            switch(k){
                case "close":
                    Screen=Screen switch{"pause"=>null,"confirm" or "home"=>"home",_=>back};
                    break;
                case "resume":Screen=null;break;
                case "home":Screen="home";break;
                case "settings":case "chapters":back=Screen;Screen=k;break;
                case "quieter":case "louder":Volume=Math.Max(0,Math.Min(100,Volume+(k=="louder"?10:-10)));Store();break;
                case "camera":Camera=!Camera;Store();break;
                case "new":if(Saved)Screen="confirm";else Begin(k);break;
                case "fresh":case "continue":case "chapter1":case "chapter2":case "chapter3":case "chapter4":Begin(k);break;
            }
        }
        public void Advance(float dt,int axis,string key,string click,float x,float y,bool pointer){
            Audio=null;
            if(Screen!=null){Menu(click??key);return;}
            if(key=="pause"||click=="pause"||key=="close"&&!Game.PanelOpen){Pause();return;}
            var g=Game;
            var id=g.Id;bool road=g.OnRoad, done=g.Flow.Done, panel=g.PanelOpen,secret=g.Flow.FoundSecret;
            bool track=CanAim&&pointer&&!g.Mushroom&&x>=0&&x<1280&&y>=76&&y<622;
            g.Point(track,x,y);
            if(!string.IsNullOrEmpty(key))g.Input(key);
            if(id==g.Id&&!panel&&!g.PanelOpen){
                if(click=="aim"&&track)g.AimFire(x,y);
                else if(click=="fire")g.Input("fire");
                else if(key==null&&click!=null&&click!="aim")g.Input(click);
            }else if(panel&&key==null&&click!=null)g.Input(click);
            g.Tick(dt,axis);
            g.MovingBackwards=axis*g.Facing<0;
            if(g.Id!=id||road!=g.OnRoad||done!=g.Flow.Done||secret!=g.Flow.FoundSecret)Save();
            string cue=g.SoundCue;
            Audio=sounds.Sample(g);
            if(cue!=null&&cue!=lastCue)Audio=cue;
            lastCue=cue;
        }
        public List<StageMark> Draw()=>SliceStage.SessionView(this);
    }

    public sealed partial class SliceStage
    {
        internal static List<StageMark> SessionView(GameSession s){
            var page=new SliceStage();
            if(s.Screen==null||s.Screen=="pause"){
                page.marks.AddRange(Compose(s.Game,s.Camera));
                if(s.Screen==null){
                    if(!s.Game.PanelOpen&&!s.Game.AtIntro)page.Box(28,85,54,38,Black,"II",19,Gold,"pause");
                    return page.marks;
                }
            }else page.Art("cover",640,720,720,width:1280);
            page.MenuPage(s);
            return page.marks;
        }
        void MenuPage(GameSession s){
            void Tab(float x,float y,float w,string text,string key,bool main=false){
                Box(x,y,w,54,"120F0DEC");
                Box(x+2,y+2,w-4,50,main?"F8BE33":"261F1B",text,21,main?Black:key==null?"978D7A":Cream,key);
                Box(x+2,y+2,5,50,key==null?"544B42":"D4331B");
            }
            if(s.Screen=="home"){
                Tab(38,546,260,"НОВАЯ ИГРА","new",!s.Saved);
                Tab(306,546,260,"ПРОДОЛЖИТЬ",s.Saved?"continue":null,s.Saved);
                Tab(38,608,260,"ВЫБОР ГЛАВЫ","chapters");
                Tab(306,608,260,"НАСТРОЙКИ","settings");
                return;
            }
            Box(0,0,1280,720,"100D0AB8");
            Box(347,104,586,512,Gold);
            Box(351,108,578,504,Black);
            string title=s.Screen switch{"chapters"=>"ГЛАВЫ   /   I — IV","settings"=>"НАСТРОЙКИ","confirm"=>"НАЧАТЬ ЗАНОВО?",_=>"ПАУЗА"};
            Box(351,108,578,77,Red,title,32);
            void Row(int n,string label,string key,bool hot=false)=>Tab(395,213+n*72,490,label,key,hot);
            switch(s.Screen){
                case "chapters":
                    Row(0,"I    Мавзолей","chapter1");Row(1,"II    Красная площадь","chapter2");
                    Row(2,"III    Гриб будущего","chapter3");Row(3,"IV    Московский вокзал","chapter4");
                    Box(370,475,540,27,null,"Выбор главы заменит контрольную точку",17,Gold);break;
                case "confirm":
                    Box(370,238,540,56,null,"Прежняя контрольная точка будет заменена.",20);
                    Row(2,"Начать новую игру","fresh",true);break;
                case "settings":
                    Tab(395,213,74,"−","quieter");Tab(811,213,74,"+","louder");
                    Box(471,213,338,54,null,"ЗВУК     "+s.Volume+" %",22);
                    Box(395,287,490,7,"4C4032");Box(395,287,4.9f*s.Volume,7,Gold);
                    Row(2,"Движение камеры    /    "+(s.Camera?"ВКЛ":"ВЫКЛ"),"camera");
                    Box(374,432,532,47,null,"A, D   ход    ·    W   прыжок    ·    ЛКМ   прицел и выстрел",17,Gold);break;
                default:
                    Row(0,"Продолжить","resume",true);Row(1,"Настройки","settings");
                    Row(2,"Выбор главы","chapters");Row(3,"Главное меню","home");break;
            }
            Row(4,"Esc    /    Назад","close");
        }
    }
}
