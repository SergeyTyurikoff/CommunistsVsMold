using System;
using System.Text;
using System.IO;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    // Pure command-line contract, also exercised by the standalone C# QA.
    internal static class ManualTestProfile
    {
        internal const string Flag="-games1-test-profile";
        internal static bool TryResolve(string[] args,out string suffix,out string error){
            suffix=null;error=null;
            int index=-1;
            for(int i=1;i<args.Length;i++){
                string arg=args[i];
                // Recognise accidental equals, doubled dash and case variants so
                // malformed test launches cannot silently use the ordinary save.
                string normalized=arg.StartsWith("--",StringComparison.Ordinal)?arg.Substring(1):arg;
                if(!normalized.Equals(Flag,StringComparison.OrdinalIgnoreCase)&&
                   !normalized.StartsWith(Flag+"=",StringComparison.OrdinalIgnoreCase))continue;
                if(arg!=Flag||index>=0){error="Expected exactly one "+Flag+" <guid:N>";return false;}
                index=i;
            }
            if(index<0)return true;
            if(Array.IndexOf(args,"-games1-check")>=0||index+1>=args.Length||
               args[index+1].Length!=32||!Guid.TryParseExact(args[index+1],"N",out var id)||id==Guid.Empty){
                error="Expected "+Flag+" <nonzero guid:N>, without -games1-check";return false;
            }
            suffix=".manual."+id.ToString("N");return true;
        }
    }

    public sealed partial class GameSession
    {
        readonly string[] slots=new string[3];
        internal readonly string[] Labels=new string[3];
        internal int Slot {get;private set;}
        internal bool Finished=>SavedScene=="12.08";
        internal const string Defaults="ADWS!FEQTRIBCMVHX";
        public string Bindings {get;private set;}=Defaults;
        public bool Binding=>Screen=="keys"&&binding>=0;
        internal int binding=-1,tab,folio=1;
        string returnTo;
        internal static readonly string[] Commands={"left","right","jump","slide","dash","fire","secret","switch","turbo","retry","bag","store","stats","journal","mutation","deal","pounce"};
        internal static readonly string[] LabelsKey={"Влево","Вправо","Прыжок","Подкат / спуск","Рывок / бег","Атака","Действие","Смена предмета","Гриб / навык","Повтор участка","Рюкзак","Лавка","Развитие","Журнал","Гриб (дубль)","Взять премию","Наскок"};
        static readonly string[] SlotKeys={"slot1","slot2","slot3","close"};
        static readonly string[] EndKeys={"plus","home","close"};
        static readonly string[] KeyChoices=Buttons("bind",17,"defaults","close");
        static readonly string[] Pages=Buttons("folio",12,"journalMap","journalFoes","journalNews","journalOrders","journalGuide","closeJournal");
        static string[] Buttons(string prefix,int n,params string[] extra){
            var v=new string[n+extra.Length];
            for(int i=0;i<n;i++)v[i]=prefix+(i+1);
            Array.Copy(extra,0,v,n,extra.Length);
            return v;
        }
        internal static string KeyName(char c)=>c=='!'?"Shift":c.ToString();
        internal char FireKey=>Bindings[5];
        public char StrikeKey=>Bindings[16];
        public string Physical(char c){
            if(Binding)return "raw"+c;
            int k=Bindings.IndexOf(c);
            if(k==4&&Game!=null&&Game.EarlyControls)return null; // hold to run
            return k<2?null:Commands[k];
        }
        // Keep every existing assignment and recover the same spare key as version 190.
        static string UpgradeKeys(string keys){
            if(keys!=null&&keys.Length==16)
                foreach(char c in "XZGJLUKOPYNABCDEFGHIJKLMNOPQRSTUVWXYZ")
                    if(keys.IndexOf(c)<0)return keys+c;
            return keys;
        }
        static bool ValidKeys(string keys){
            if(keys==null||keys.Length!=Defaults.Length)return false;
            for(int i=0;i<keys.Length;i++){
                char c=keys[i];
                if((c<'A'||c>'Z')&&c!='!'||keys.IndexOf(c)!=i)return false;
            }
            return true;
        }

        // Settings and records are shared. Each slot contains its own checksummed checkpoint.
        static readonly Encoding ProfileUtf8=new UTF8Encoding(false,true);
        const int FirstSlotField=7;
        const int FirstTailField=FirstSlotField+3;

        static int ProfileVersion(string header)=>header switch{
            "G1"=>1,"G2"=>2,"G3"=>3,"G4"=>4,"G5"=>5,"G6"=>6,_=>0
        };
        static int TimesField(string[] fields,int version){
            int tail=fields.Length-(version==6?4:1);
            return tail>=FirstTailField&&fields[tail].IndexOf('~')>=0?tail:FirstTailField;
        }

        // PlayerPrefs remains authoritative. Keep the last confirmed profile outside
        // the preferences file so a torn write cannot take both copies with it.
        static bool CompleteProfile(string payload,bool allowSplitSlots=true){
            if(string.IsNullOrEmpty(payload)||payload.Length>65536)return false;
            var p=payload.Split('|');
            int version=ProfileVersion(p[0]);
            if(version==0)return p.Length>=4&&p[0].StartsWith("G",StringComparison.Ordinal);
            if(version<5)return p.Length>=(version==4?FirstTailField:version+3);
            int times=TimesField(p,version);
            if((!allowSplitSlots&&times!=FirstTailField)||p.Length!=times+(version==6?4:1))return false;
            int divider=p[times].IndexOf('~');
            if(divider<=0||divider==p[times].Length-1)return false;
            bool Range(int index,int limit)=>int.TryParse(p[index],out int value)&&value>=0&&value<=limit;
            return Range(1,100)&&Range(2,1)&&Range(3,2)&&Range(4,2)&&ValidKeys(UpgradeKeys(p[6]))&&
                (version==5||Range(times+1,100)&&Range(times+2,100)&&Range(times+3,100));
        }
        static string BackupStamp(string payload){
            using var sha=System.Security.Cryptography.SHA256.Create();
            return Convert.ToBase64String(sha.ComputeHash(ProfileUtf8.GetBytes(payload)));
        }
        internal static void MirrorProfile(string path,string payload){
            if(!CompleteProfile(payload,allowSplitSlots:false)||
                !(payload.StartsWith("G5|",StringComparison.Ordinal)||payload.StartsWith("G6|",StringComparison.Ordinal)))return;
            string temp=path+".writing";
            var bytes=ProfileUtf8.GetBytes(BackupStamp(payload)+"\n"+payload);
            using(var output=new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None)){
                output.Write(bytes,0,bytes.Length);
                output.Flush(true);
            }
            if(File.Exists(path))File.Replace(temp,path,null);
            else File.Move(temp,path);
        }
        internal static string RecoverProfile(string primary,string path){
            if(CompleteProfile(primary))return primary;
            try{
                var file=new FileInfo(path);
                if(!file.Exists||file.Length>131072)return primary;
                var text=File.ReadAllText(path,ProfileUtf8);
                int separator=text.IndexOf('\n');
                if(separator!=44)return primary;
                var payload=text.Substring(separator+1);
                return CompleteProfile(payload,allowSplitSlots:false)&&text.Substring(0,separator)==BackupStamp(payload)?payload:primary;
            }catch(IOException){return primary;}
            catch(UnauthorizedAccessException){return primary;}
            catch(DecoderFallbackException){return primary;}
        }

        void RestoreProfile(string payload){
            var p=payload.Split('|');
            int version=ProfileVersion(p[0]);
            if(version==0)return;
            string Field(int i)=>i<p.Length?p[i]:null;

            int times=version>=5?TimesField(p,version):FirstTailField;
            int extra=(version==4?p.Length:times)-FirstTailField;
            if(version>=5&&!string.IsNullOrEmpty(Field(times)))LoadTimes(p[times]);
            if(version>=3&&!string.IsNullOrEmpty(Field(5)))LoadRecord(p[5]);

            if(int.TryParse(Field(1),out int volume)&&volume>=0&&volume<=100)Volume=volume;
            if(Field(2)=="0")Camera=false;
            if(version>=2&&int.TryParse(Field(4),out int level)&&level>=0&&level<=2)Difficulty=level;
            Game.Difficulty=Difficulty;

            if(version<4){
                RestoreSlot(0,Field(3));
                SelectSlot(0);
                return;
            }

            var keys=UpgradeKeys(Field(6));
            if(ValidKeys(keys))Bindings=keys;
            if(extra>0)RestoreSplitSlots(p,extra);
            else{
                for(int i=0;i<slots.Length;i++)RestoreSlot(i,Field(FirstSlotField+i));
            }
            if(version==6){
                MusicVolume=ReadChannelVolume(Field(times+1));
                VoiceVolume=ReadChannelVolume(Field(times+2));
                EffectsVolume=ReadChannelVolume(Field(times+3));
            }
            SelectSlot(int.TryParse(Field(3),out int slot)&&slot>=0&&slot<slots.Length?slot:0);
        }

        void RestoreSplitSlots(string[] fields,int extra){
            // If one slot gained delimiters, try each position for the damaged field.
            // A checkpoint is retained only when all viable layouts agree on its slot.
            bool found=false;
            var values=new string[slots.Length];
            var labels=new string[slots.Length];
            for(int damaged=0;damaged<slots.Length;damaged++){
                Array.Clear(values,0,values.Length);
                Array.Clear(labels,0,labels.Length);
                bool valid=true;
                for(int i=0;i<slots.Length;i++){
                    if(i==damaged)continue;
                    int field=FirstSlotField+i+(i>damaged?extra:0);
                    if(ReadSlot(fields[field],out values[i],out labels[i]))continue;
                    valid=false;
                    break;
                }
                if(!valid)continue;
                for(int i=0;i<slots.Length;i++){
                    if(!found){slots[i]=values[i];Labels[i]=labels[i];}
                    else if(slots[i]!=values[i]){slots[i]=null;Labels[i]=null;}
                }
                found=true;
            }
        }

        void RestoreSlot(int slot,string encoded){
            ReadSlot(encoded,out slots[slot],out Labels[slot]);
        }

        bool ReadSlot(string encoded,out string value,out string label){
            value=label=null;
            if(string.IsNullOrEmpty(encoded))return true;
            if(encoded.Length>512)return false;
            try{
                string decoded=ProfileUtf8.GetString(Convert.FromBase64String(encoded));
                if(!ReadCheckpoint(decoded,out label))return false;
                value=decoded;
                return true;
            }catch(FormatException){return false;}
            catch(DecoderFallbackException){return false;}
        }
        bool ReadCheckpoint(string value,out string label){
            var savedGame=new SliceGame(data){Difficulty=Difficulty};
            bool restored=savedGame.RestoreCheckpoint(value);
            label=restored?savedGame.Id:null;
            return restored;
        }
        static int ReadChannelVolume(string value)=>int.TryParse(value,out int volume)&&volume>=0&&volume<=100?volume:DefaultChannelVolume;
        void SelectSlot(int slot){
            Slot=slot;checkpoint=slots[slot];SavedScene=Labels[slot];
        }
        void Store(){
            if(InPractice)return;
            if(checkpoint!=slots[Slot]){
                if(!ReadCheckpoint(checkpoint,out var label)){
                    SelectSlot(Slot);
                    return;
                }
                SavedScene=label;
            }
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
                if(i>=0&&i<12){folio=i+1;focus=k;if(tab==4)tab=0;}
                else if(i>=12&&i<=16){tab=i-12;focus=k;}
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

        internal bool UsingPad=>padActive;
        List<StageMark> Hints(List<StageMark> list){
            if(Screen!=null||(!padActive&&Bindings==Defaults))return list;
            foreach(var m in list){
                if(m.lessonKey){m.text=SliceStage.CurrentKey(Game,Bindings,padActive);continue;}
                if(string.IsNullOrEmpty(m.text)||m.balloon||m.literalText)continue;
                if(Game.EarlyControls&&!padActive&&m.text.StartsWith("A / D  —")){
                    m.text=KeyName(Bindings[0])+" / "+KeyName(Bindings[1])+"  —  влево / вправо\n"+
                        KeyName(Bindings[4])+" (держать)  —  бег\nПробел / "+KeyName(Bindings[2])+"  —  прыжок\n"+
                        "ЛКМ / "+FireKey+"  —  атака    ·    "+KeyName(Bindings[6])+" — действие";
                    continue;
                }
                if(m.action=="pounce"&&padActive){
                    m.text=m.text.Replace("X  /",Game.Tempted?"Клик":"↑  /").Replace("X\n","↑\n");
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
                        "ЛКМ / F   ·   ВЫСТРЕЛ"=>"RT   ·   ВЫСТРЕЛ",
                        "Пробел / W — прыжок"=>"A  /  Прыжок",
                        "Держи D и иди"=>"Стик вправо",
                        "Жми W и прыгай"=>"A  /  Прыжок",
                        "Жми Shift и рвани"=>"RB  /  Рывок",
                        "Держи Shift и беги"=>"RB  /  Бег",
                        "Жми S для спуска"=>"B  /  Спуск",
                        "Жми S и скользи"=>"B  /  Подкат",
                        _=>m.text
                    };
                    continue;
                }
                var words=m.text.Replace("\n"," \n ").Split(' ');
                bool changed=false;
                for(int i=0;i<words.Length;i++){
                    var w=words[i];
                    int ix=w=="Shift"||w=="SHIFT"?4:w.Length==1?Defaults.IndexOf(w[0]):-1;
                    if(ix<0||w=="!"||Defaults[ix]==Bindings[ix])continue;
                    words[i]=KeyName(Bindings[ix]);changed=true;
                }
                if(changed)m.text=string.Join(" ",words).Replace(" \n ","\n");
            }
            return list;
        }
    }

    public sealed partial class SliceStage
    {
        bool ExtraPage(GameSession s){
            if(s.Screen=="journal"){
                if(s.tab==3)OrdersPrint(s.Game,s.folio);
                else Journal(s.Game,s.tab,s.folio,s.Game.Chapter,s.Game.NewsMask,s);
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
                    int x=150+500*(i/9),y=181+i%9*45;
                    Box(x,y,338,41,"27201A",GameSession.LabelsKey[i],19);
                    B(x+342,y,135,41,s.binding==i?"…":GameSession.KeyName(s.Bindings[i]),"bind"+(i+1));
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
                    "Самогонка    "+g.GreenDoses+" доз    •    Наскоки    "+g.PounceHistory+"    •    Осталось    "+g.Coins+" мон."};
                for(int i=0;i<4;i++)Box(144,245+i*57,992,51,null,lines[i],i==3?24:21,i==3?Gold:Ivory);
                Box(144,491,992,46,null,"Новая игра + сохранит уровень, таланты и улучшения. Враги станут сильнее.",18,Lime);
                B(161,563,307,64,"Новая игра +","plus");B(482,563,307,64,"В меню","home");B(803,563,307,64,"Вернуться","close");
            }
            return true;
        }
    }
}
