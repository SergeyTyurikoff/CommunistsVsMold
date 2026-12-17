using System;
using System.Text;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class GameSession
    {
        readonly string[] slots=new string[3];
        internal readonly string[] Labels=new string[3];
        internal int Slot {get;private set;}
        internal bool Finished=>SavedScene=="12.08";
        internal const string Defaults="ADWS!FEQTRIBCMVH";
        public string Bindings {get;private set;}=Defaults;
        public bool Binding=>Screen=="keys"&&binding>=0;
        internal int binding=-1,tab,folio=1;
        string returnTo;
        internal static readonly string[] Commands={"left","right","jump","slide","dash","fire","secret","switch","turbo","retry","bag","store","stats","journal","mutation","deal"};
        internal static readonly string[] LabelsKey={"Влево","Вправо","Прыжок","Подкат / спуск","Рывок / бег","Атака","Действие","Смена предмета","Способность","Повтор участка","Рюкзак","Лавка","Развитие","Журнал","Мутация","Взять премию"};
        static readonly string[] SlotKeys={"slot1","slot2","slot3","close"};
        static readonly string[] EndKeys={"plus","home","close"};
        static readonly string[] KeyChoices=Buttons("bind",16,"defaults","close");
        static readonly string[] Pages=Buttons("folio",12,"journalMap","journalFoes","journalNews","journalOrders","closeJournal");
        static string[] Buttons(string prefix,int n,params string[] extra){
            var v=new string[n+extra.Length];
            for(int i=0;i<n;i++)v[i]=prefix+(i+1);
            Array.Copy(extra,0,v,n,extra.Length);
            return v;
        }
        internal static string KeyName(char c)=>c=='!'?"Shift":c.ToString();
        // Reserve the first unused key without changing the saved sixteen bindings.
        public char StrikeKey {
            get {
                foreach(char c in "XZGJLUKOPYNABCDEFGHIJKLMNOPQRSTUVWXYZ")
                    if(Bindings.IndexOf(c)<0)return c;
                return 'X';
            }
        }
        public string Physical(char c){
            if(Binding)return "raw"+c;
            if(c==StrikeKey)return "pounce";
            int k=Bindings.IndexOf(c);
            return k<2?null:Commands[k];
        }
        static bool ValidKeys(string keys){
            if(keys==null||keys.Length!=Defaults.Length)return false;
            for(int i=0;i<keys.Length;i++){
                char c=keys[i];
                if((c<'A'||c>'Z')&&c!='!'||keys.IndexOf(c)!=i)return false;
            }
            return true;
        }

        // Settings and records are shared. Each base64 field contains an independently signed checkpoint.
        void RestoreProfile(string payload){
            var p=payload.Split('|');
            bool old=p.Length==4&&p[0]=="G1",third=p.Length==6&&p[0]=="G3",fourth=p.Length==10&&p[0]=="G4",fifth=p.Length==11&&p[0]=="G5";
            bool sixth=p.Length==14&&p[0]=="G6";
            if(fifth||sixth){LoadTimes(p[10]);fourth=true;}
            if(!old&&!third&&!fourth&&(p.Length!=5||p[0]!="G2"))return;
            if(third||fourth)LoadRecord(p[5]);
            if(int.TryParse(p[1],out int volume)&&volume>=0&&volume<=100)Volume=volume;
            if(sixth){
                MusicVolume=ReadChannelVolume(p[11]);
                VoiceVolume=ReadChannelVolume(p[12]);
                EffectsVolume=ReadChannelVolume(p[13]);
            }
            Camera=p[2]!="0";
            if(!old&&int.TryParse(p[4],out int level)&&level>=0&&level<=2)Difficulty=level;
            Game.Difficulty=Difficulty;
            if(fourth&&ValidKeys(p[6]))Bindings=p[6];
            for(int i=0;i<(fourth?3:1);i++){
                string b=p[fourth?7+i:3];
                if(b.Length==0||b.Length>512)continue;
                try{
                    string value=Encoding.UTF8.GetString(Convert.FromBase64String(b));
                    var savedGame=new SliceGame(data);
                    if(!savedGame.RestoreCheckpoint(value))continue;
                    slots[i]=value; Labels[i]=savedGame.Id;
                }catch(FormatException){}
            }
            SelectSlot(fourth&&int.TryParse(p[3],out int slot)&&slot>=0&&slot<3?slot:0);
        }
        static int ReadChannelVolume(string value)=>int.TryParse(value,out int volume)&&volume>=0&&volume<=100?volume:DefaultChannelVolume;
        void SelectSlot(int slot){
            Slot=slot;checkpoint=slots[slot];SavedScene=Labels[slot];
        }
        void Store(){
            if(InPractice)return;
            slots[Slot]=checkpoint;Labels[Slot]=SavedScene;
            string Pack(int i)=>Convert.ToBase64String(Encoding.UTF8.GetBytes(slots[i]??""));
            bool hasMix=MusicVolume!=DefaultChannelVolume||VoiceVolume!=DefaultChannelVolume||EffectsVolume!=DefaultChannelVolume;
            string version=hasMix?"G6":"G5";
            pending=$"{version}|{Volume}|{(Camera?1:0)}|{Slot}|{Difficulty}|{Record}|{Bindings}|{Pack(0)}|{Pack(1)}|{Pack(2)}|"+string.Join(",",classic)+"~"+string.Join(",",best);
            if(hasMix)pending+=$"|{MusicVolume}|{VoiceVolume}|{EffectsVolume}";
        }
        void TakeBinding(string key){
            if(key=="close"){binding=-1;return;}
            if(key.Length!=4||!key.StartsWith("raw",StringComparison.Ordinal))return;
            char c=key[3];
            char[] map=Bindings.ToCharArray();
            int conflict=Bindings.IndexOf(c);
            if(conflict>=0)map[conflict]=map[binding];
            map[binding]=c;
            var result=new string(map);
            if(ValidKeys(result)){Bindings=result;focus="bind"+(binding+1);binding=-1;Store();}
        }
        bool ExtraMenu(string k){
            if(Screen=="keys"){
                if(k=="close"){Show("settings","keys");return true;}
                if(k=="defaults"){Bindings=Defaults;Store();}
                int i=Array.IndexOf(KeyChoices,k);
                if(i>=0&&i<Commands.Length){focus=k;binding=i;}
                return true;
            }
            if(Screen=="slots"){
                int i=Array.IndexOf(SlotKeys,k);
                if(i>=0&&i<3){SelectSlot(i);Store();Show("home");}
                if(k=="close")Show("home","slots");
                return true;
            }
            if(Screen=="journal"){
                int i=Array.IndexOf(Pages,k);
                if(k=="close"||k=="closeJournal"||k=="journal"){Show(returnTo,returnTo==null?null:"journal");return true;}
                if(i>=0&&i<12){folio=i+1;focus=k;}
                else if(i>=12&&i<=15){tab=i-12;focus=k;}
                return true;
            }
            if(Screen=="epilogue"){
                if(k=="close")Show(null);
                if(k=="home")Show("home");
                if(k=="plus")Begin("plus");
                return true;
            }
            if(Screen=="home"&&k=="slots"){Show("slots","slot"+(Slot+1));return true;}
            if(Screen=="home"&&k=="plus"&&Finished){Begin("plus");return true;}
            if(Screen=="settings"&&k=="keys"){Show("keys","bind1");return true;}
            if(Screen=="pause"&&k=="journal"){OpenBook();return true;}
            return false;
        }
        void OpenBook(bool orders=false){
            returnTo=Screen;folio=Game.Chapter;tab=orders?3:0;
            Show("journal","folio"+folio);
        }

        List<StageMark> Hints(List<StageMark> list){
            if(Screen!=null||(!padActive&&Bindings==Defaults))return list;
            foreach(var m in list){
                if(string.IsNullOrEmpty(m.text)||m.balloon||m.literalText)continue;
                if(m.action=="pounce"){
                    m.text=m.text.Replace("X  /",padActive?(Game.Tempted?"Клик":"↑  /"):StrikeKey+"  /");
                    continue;
                }
                if(padActive){
                    if(Game.Mounted){
                        if(m.text.StartsWith("R "))m.text="СНАЧАЛА";
                        else if(m.text.StartsWith("A ТОРМОЗ"))m.text="← ТОРМОЗ  /  → РАЗГОН";
                        else m.text=m.text.Replace("ЛКМ","RT").Replace("Q ","Y ").Replace("W ","A ")
                            .Replace("T  /  КРОКОДИЛ","LT  /  КРОКОДИЛ").Replace("F ","RB ");
                    }
                    if(m.action=="skip")m.text="Пропустить   /   Y";
                    else if(m.action=="deal")m.text="↑   /   Приказ № 0   ·   Получить 60 монет";
                    else if(Game.Training)m.text=m.text switch {
                        "Держи D и иди"=>"Стик вправо",
                        "Жми W и прыгай"=>"A  /  Прыжок",
                        "Жми Shift и рвани"=>"RB  /  Рывок",
                        "Жми S для спуска"=>"B  /  Спуск",
                        "Жми S и скользи"=>"B  /  Подкат",
                        _=>m.text
                    };
                    continue;
                }
                var words=m.text.Split(' ');
                bool changed=false;
                for(int i=0;i<words.Length;i++){
                    var w=words[i];
                    int ix=w=="Shift"||w=="SHIFT"?4:w.Length==1?Defaults.IndexOf(w[0]):-1;
                    if(ix<0||w=="!"||Defaults[ix]==Bindings[ix])continue;
                    words[i]=KeyName(Bindings[ix]);changed=true;
                }
                if(changed)m.text=string.Join(" ",words);
            }
            return list;
        }
    }

    public sealed partial class SliceStage
    {
        bool ExtraPage(GameSession s){
            if(s.Screen=="journal"){
                if(s.tab==3)OrdersPrint(s.Game,s.folio);
                else Journal(s.Game,s.tab,s.folio,s.Game.Chapter,s.Game.NewsMask);
                var m=marks.Find(v=>v.action==s.Selection);
                if(m!=null)Box(m.x,m.y+m.h-4,m.w,4,Gold);
                return true;
            }
            bool keys=s.Screen=="keys",slots=s.Screen=="slots";
            if(!keys&&!slots&&s.Screen!="epilogue")return false;
            Box(0,0,1280,720,"120D0BE3");
            Box(120,43,1040,634,Gold);
            Box(123,46,1034,628,Soot);
            Box(123,46,1034,76,SupplyRed,keys?"УПРАВЛЕНИЕ":slots?"ЛИЧНЫЕ ДЕЛА":"ВЫПИСКА ИЗ ПРОТОКОЛА",31);
            void B(int x,int y,int w,int h,string text,string key){
                bool hot=s.Selection==key;
                Box(x,y,w,h,hot?Gold:"3D3126",text,19,hot?Black:Ivory,key);
            }
            if(keys){
                Box(134,126,1012,54,null,s.Binding?"Нажмите букву или Shift    /    Esc отменяет назначение":"A–Z и Shift   •   Занятые клавиши меняются местами. Стрелки, пробел и Esc остаются.",18,Gold);
                for(int i=0;i<GameSession.Commands.Length;i++){
                    int x=150+500*(i/8),y=183+i%8*50;
                    Box(x,y,338,44,"27201A",GameSession.LabelsKey[i],19);
                    B(x+342,y,135,44,s.binding==i?"…":GameSession.KeyName(s.Bindings[i]),"bind"+(i+1));
                }
                B(150,600,477,51,"Сбросить назначения","defaults");
                B(650,600,477,51,"Назад","close");
            }else if(slots){
                Box(151,145,978,48,null,"Выберите дело. Игра сохраняется при переходе к следующему участку.",20,Gold);
                for(int i=0;i<3;i++){
                    int y=218+i*112;
                    Box(166,y,132,88,i==s.Slot?SupplyRed:DarkBrass,"№ 0"+(i+1),28);
                    var scene=s.Labels[i];
                    B(304,y,805,88,(scene==null?"Свободно":scene=="12.08"?"Финал    /    Доступна новая игра +":"Контрольная точка   "+scene)+(s.Slot==i?"      •      Выбрано":""),"slot"+(i+1));
                }
                B(392,581,496,58,"Назад","close");
            }else{
                var g=s.Game;
                Box(168,151,944,72,Black,"Дело № "+(s.Slot+1)+"    /    Круг "+(1+g.CycleNumber)+"    /    "+g.PathName,24,Gold);
                string[] lines={"Победы на маршруте    "+g.Wins+"     •     Уровень    "+g.Level,
                    "Газеты    "+SliceGame.CountBits(g.NewsMask)+" / 12      •      Тайники    "+SliceGame.CountBits(g.CacheMask)+" / 12",
                    "Разговоры    "+SliceGame.CountBits(g.TalkMask)+"     •     Премии    "+g.Deals+"     •     Задания    "+SliceGame.CountBits(g.OrderMask)+" / 12",
                    "В графе «подпись» два одинаковых росчерка."};
                for(int i=0;i<4;i++)Box(144,245+i*57,992,51,null,lines[i],i==3?24:21,i==3?Gold:Ivory);
                Box(144,491,992,46,null,"Новая игра + сохранит уровень, таланты и улучшения. Враги станут сильнее.",18,Lime);
                B(161,563,307,64,"Новая игра +","plus");B(482,563,307,64,"В меню","home");B(803,563,307,64,"Вернуться","close");
            }
            return true;
        }
    }
}
