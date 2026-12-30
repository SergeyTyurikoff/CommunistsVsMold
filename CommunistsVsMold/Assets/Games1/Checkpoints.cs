using System;
using System.Globalization;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        private const string CheckpointVersion = "7";
        private const int CheckpointRoad = 1, CheckpointDone = 2, CheckpointSecret = 4, CheckpointTea = 8;

        // Capture at an Input or Tick boundary after Id, OnRoad or Flow.Done changes.
        internal string Checkpoint()
        {
            bool activeSegment = OnRoad || Arena;
            var (coins, water, medicine) = activeSegment ? bagCheckpoint : (Coins, drinks, medkits);
            float position = OnRoad ? origin : Arena ? StationEnd : Id==SliceFlow.ShawarmaMeal ? LastStart(Id) : WorldX;
            float life = activeSegment ? checkpointLife : Life;
            int ammo = Arena ? startAmmo : Ammo;
            float charge = Arena ? 1 : Id == "03.12" ? 0 : MoldRoad ? entryCharge : Charge;
            string selected = Arena ? startItem : Flow.Selected;
            int flags = (OnRoad ? CheckpointRoad : 0) | (Flow.Done ? CheckpointDone : 0)
                | (Flow.FoundSecret ? CheckpointSecret : 0) | (TeaTaken ? CheckpointTea : 0);
            var stats=activeSegment?savedGrowth:growth;
            int prints=activeSegment?savedPrints:Upgrades;

            string body = FormattableString.Invariant(
                $"{CheckpointVersion}|{Id}|{flags}|{position:R}|{life:R}|{coins}|{water}|{medicine}|{ammo}|{charge:R}|{selected}|{Supply}|{prints}|{stats.xp}|{stats.vitality}|{stats.speed}|{stats.defense}");
            var extra=activeSegment?savedRun:run;
            if(!extra.Empty)body+="|"+extra.Pack();
            if(extra.kit.Code!=0)body+="|k:"+extra.kit.Code.ToString(CultureInfo.InvariantCulture);
            if(extra.doses>0)body+="|d:"+extra.doses.ToString(CultureInfo.InvariantCulture);
            int[] uses=activeSegment?savedUsage:weaponUsage;
            int route=activeSegment?savedSquareRoute:squareRoute;
            int pounces=activeSegment?savedPounces:PounceHistory;
            if(route!=0||pounces!=0||Array.Exists(uses,n=>n>0))
                body+="|m:"+route+","+string.Join(",",uses)+(pounces>0?","+pounces.ToString(CultureInfo.InvariantCulture):"");
            // Equipment can change without altering the checkpoint's inventory or coin balance.
            int activeCharms=run.charmActive&extra.charmOwned;
            if(extra.charmOwned!=0)body+="|a:"+PackCharms(extra.charmOwned,activeCharms);
            if(Pack.Reserve>=0)body+="|r:"+Pack.SavePair();
            return body + "|" + CheckpointChecksum(body).ToString("X8", CultureInfo.InvariantCulture);
        }

        // Restore into a fresh game. Validate the entire record before changing game state.
        internal bool RestoreCheckpoint(string payload)
        {
            if (string.IsNullOrEmpty(payload) || payload.Length > 352)
                return false;
            int end = payload.LastIndexOf('|');
            if (end < 0 || payload.Length - end != 9)
                return false;
            string body = payload.Substring(0, end);
            if (!uint.TryParse(payload.Substring(end + 1), NumberStyles.AllowHexSpecifier,
                CultureInfo.InvariantCulture, out uint checksum) || checksum != CheckpointChecksum(body))
                return false;

            string[] fields = body.Split('|');
            if(fields.Length<12)return false;
            string extra=null;
            bool newCurve=fields[0]==CheckpointVersion;
            int reserve=-1,partner=-1;
            if(newCurve&&fields[fields.Length-1].StartsWith("r:",StringComparison.Ordinal)){
                if(!PackGrid.ReadPair(fields[fields.Length-1].Substring(2),out reserve,out partner)||reserve<0)
                    return false;
                Array.Resize(ref fields,fields.Length-1);
            }
            int charms=0;
            if(newCurve&&fields[fields.Length-1].StartsWith("a:",StringComparison.Ordinal)){
                if(!TryCheckpointInt(fields[fields.Length-1].Substring(2),8388607,out charms)||!ValidCharms(charms))return false;
                Array.Resize(ref fields,fields.Length-1);
            }
            int[] uses=null;
            int route=0, pounces=0;
            if(newCurve&&fields[fields.Length-1].StartsWith("m:",StringComparison.Ordinal)){
                string[] memory=fields[fields.Length-1].Substring(2).Split(',');
                if(memory.Length!=8&&memory.Length!=9||!TryCheckpointInt(memory[0],3,out route))return false;
                if(memory.Length==9&&!TryCheckpointInt(memory[8],99,out pounces))return false;
                uses=new int[7];
                for(int i=0;i<uses.Length;i++)
                    if(!TryCheckpointInt(memory[i+1],int.MaxValue,out uses[i]))return false;
                Array.Resize(ref fields,fields.Length-1);
            }
            int doses=0;
            if(newCurve&&fields[fields.Length-1].StartsWith("d:",StringComparison.Ordinal)){
                if(!TryCheckpointInt(fields[fields.Length-1].Substring(2),99,out doses)||doses==0)return false;
                Array.Resize(ref fields,fields.Length-1);
            }
            KitState kit=default;
            if(newCurve&&fields[fields.Length-1].StartsWith("k:",StringComparison.Ordinal)){
                if(!TryCheckpointInt(fields[fields.Length-1].Substring(2),191,out int code)||
                    code==0||!KitState.TryDecode(code,out kit))return false;
                Array.Resize(ref fields,fields.Length-1);
            }
            bool extended=fields[0]=="6",hasOrders=extended||fields[0]=="5";
            if(fields.Length==18&&(newCurve||fields[0]=="4"||hasOrders)){
                extra=fields[17];Array.Resize(ref fields,17);
                if(newCurve){
                    int count=extra.Split(',').Length;
                    extended=count==17||count==18;hasOrders=extended||count==11;
                    if(count!=10&&!hasOrders)return false;
                }else{
                    if(extra.Split(',').Length==18)return false;
                    fields[0]="3";
                }
            }
            RunLog restored=default;
            bool legacy=fields.Length==12 && fields[0]=="1";
            int prints=0;
            bool second=fields.Length==13 && fields[0]=="2";
            Growth stats=default;
            if ((!legacy && !second && (fields[0]!=CheckpointVersion && fields[0]!="3" || !ReadGrowth(fields,!newCurve,out stats))) ||
                (extra!=null&&!RunLog.Read(extra,stats.Level,hasOrders,extended,out restored)) ||
                (!legacy && !TryCheckpointInt(fields[12],7,out prints)) ||
                !TryCheckpointInt(fields[2], legacy?7:15, out int flags) ||
                !TryCheckpointFloat(fields[3], 220, WagonExit, out float position) ||
                !TryCheckpointFloat(fields[4], 0,
                    fields[1]=="12.06"&&(flags&CheckpointRoad)!=0&&newCurve?DuelHealth:
                    stats.Health-((restored.cards&(1<<Cuts))!=0?10:0), out float life) || life <= 0 ||
                !TryCheckpointInt(fields[5], CoinLimit, out int coins) ||
                !TryCheckpointInt(fields[6], WaterLimit, out int water) ||
                !TryCheckpointInt(fields[7], MedkitLimit, out int medicine) ||
                !TryCheckpointInt(fields[8], 6, out int ammo) ||
                !TryCheckpointFloat(fields[9], 0, 1, out float charge))
                return false;

            string scene = fields[1], selected = fields[10], supply = fields[11];
            if(selected=="conductor"&&string.CompareOrdinal(scene,"09.05")<0)selected="maxim";
            bool road = (flags & CheckpointRoad) != 0;
            bool done = (flags & CheckpointDone) != 0;
            bool tea=(flags & CheckpointTea)!=0;
            bool foundSecret = (flags & CheckpointSecret) != 0;
            int chapter=ChapterOf(scene);
            if((scene==SliceFlow.Shawarma||scene==SliceFlow.ShawarmaMeal)&&(position==6860||position==9060))
                position=LastStart(scene);
            // Old saves store the exact boundary, never an arbitrary mid-level position.
            if(chapter>=6&&chapter<=8){
                int boundary=LineStart(scene);
                if((boundary==WagonExit&&(position==4650||position==10360||position==15660||position==Beta152WagonExit))||
                   (boundary==SquareBags&&(position==3550||position==7880))||
                   (boundary==SquareExit&&(position==5100||position==10080||position==11340||position==14440))||
                   (boundary==HollandExit&&(position==6890||position==9920||position==14020||position==Beta152HollandExit)))
                    position=boundary;
            }
            int previous = Previous264Boundary(scene);
            if (previous>0 && position==previous) position=chapter==5?RoofStart(scene):LastStart(scene);
            if (scene=="04.06" && position==11580)position=StationEnd;
            if (scene=="04.07" && position>=11580 && position<=12125)position+=StationEnd-11580;
            if (chapter == 10 && position == LegacyMurinoStart(scene)) position = LastStart(scene);
            if ((tea&&!foundSecret) || chapter<1||chapter>12||
                (chapter==5 && (position!=RoofStart(scene) || road && scene!="05.01" && scene!="05.02" && scene!="05.03" || done&&road)) ||
                (chapter>=6&&chapter<=8 && (position!=LineStart(scene)||road&&done)) ||
                (chapter>=9&&(position!=LastStart(scene)||road&&done||done!=(scene=="12.08"))) ||
                !ValidCheckpointPosition(scene, road, position) ||
                !ValidCheckpointSelection(scene, selected) ||
                (supply != "" && supply != "drink" && supply != "medkit" && supply != "ammo") ||
                (supply != "" && string.CompareOrdinal(scene, "03.06") < 0) ||
                (ammo > 0 && supply != "ammo") ||
                (foundSecret && string.CompareOrdinal(scene, "02.09") < 0) ||
                (scene == "03.12" && charge != 0) || (scene == "04.06" && charge != 1) ||
                !Flow.RestoreCheckpoint(scene, selected, foundSecret, done))
                return false;

            ResetStage();
            Pack.SetPair(reserve,partner);
            ImportWeaponUsage(uses);squareRoute=route;PounceHistory=pounces;
            TeaTaken=tea;
            run=restored;run.kit=kit;run.doses=doses;run.charmOwned=CharmOwned(charms);run.charmActive=CharmWorn(charms);growth=stats;
            Upgrades=prints;
            WorldX = position;
            Life = life;
            (Coins, drinks, medkits) = (coins, water, medicine);
            Ammo = ammo;
            Charge = charge;
            Supply = supply;

            if (road)
                StartRoad();
            else if (Arena){
                BeginBattle(false);
                // A restored fight keeps the health recorded at its checkpoint.
                Life=checkpointLife=life;
            }
            else if (scene == "01.11")
                Emit(400,905,true);
            else if(scene=="08.04"&&done){
                Flow.Next();WorldX=220;BoardLine();
            }
            else if(scene=="05.05"&&done){
                Flow.Next();WorldX=220;BoardLine();
            }
            else if (scene == "04.07"){
                Boss = 0;
                // The old I–IV demo ended here. Keep the same inventory and start on the roof.
                if(done){Flow.Next();WorldX=220;ResetArena();ResetRoof();}
            }

            // Scene setup may change the active loadout. Keep the saved reserve for later use.
            Pack.SetPair(reserve,partner);
            return true;
        }

        private static bool ValidCheckpointPosition(string scene, bool road, float position)
        {
            if (road)
            {
                // Match Destination without jumping to the candidate scene during validation.
                int destination = scene switch
                {
                    "01.05" => GalleryEnd, "01.06" => BoilerEnd, "01.08" => HallEnd,
                    "02.02" => Kettle, "02.03" => 9900, "02.08" => SquareRoadEnd,
                    "03.01" => 3200, "03.03" => 5800, "03.04" => 8250, "03.07" => 9900,
                    "03.12" => 12500, "03.13" => ExhibitionRoadEnd,
                    "04.01" => 3380, "04.02" => 7360, "04.03" => StationEnd,
                    "05.01"=>RoofSchool,"05.02"=>RoofPatrol,"05.03"=>RoofEnd,
                    _ => ChapterOf(scene)>=9?LastDestination(scene):LineDestination(scene)
                };
                return position < destination;
            }

            if(ChapterOf(scene)>=9)return position==LastStart(scene);
            if(ChapterOf(scene)>=6)return position==LineStart(scene);
            return scene switch
            {
                "02.02" or "02.03" or "03.12" => false,
                "04.06" => position == StationEnd,
                // The victory position is inside the arena, ahead of the entry point.
                "04.07" => position >= StationEnd && position <= StationEnd - 360 + 905,
                _ => position <= (scene[1] switch
                {
                    '1' => HallEnd, '2' => SquareRoadEnd, '3' => ExhibitionRoadEnd, _ => StationEnd
                })
            };
        }

        private static bool ValidCheckpointSelection(string scene, string selected)
        {
            // This is a learned skill. Reconstruct availability without adding an inventory slot.
            if(selected=="special")return string.CompareOrdinal(scene,"07.03")>=0;
            if(ChapterOf(scene)>=9)return selected=="maxim"||selected=="pistol"||selected=="obrez"||selected=="mosin"||selected=="gas"||selected=="conductor";
            if(scene[1]>='6'){
                if(scene[1]=='6'&&scene[4]>='6'||scene[1]=='7'&&scene[4]<'3')return selected=="";
                if(scene[1]=='7'&&scene[4]<'8')return selected=="special";
                return selected=="obrez"||selected=="pistol"||selected=="mosin"||selected=="maxim"||
                    selected=="conductor"&&scene[1]>='7'||selected=="gas"&&scene[1]=='8'&&scene[4]>='2';
            }
            if (string.CompareOrdinal(scene, "01.06") < 0)
                return selected == "";
            return selected == "obrez" ||
                (selected == "pistol" && string.CompareOrdinal(scene, "02.06") >= 0) ||
                (selected == "mosin" && string.CompareOrdinal(scene, "03.04") >= 0);
        }

        private static bool TryCheckpointInt(string text, int max, out int value) =>
            int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out value) && value <= max;

        private static bool TryCheckpointFloat(string text, float min, float max, out float value) =>
            float.TryParse(text, NumberStyles.AllowDecimalPoint | NumberStyles.AllowExponent,
                CultureInfo.InvariantCulture, out value) && value >= min && value <= max;

        private static uint CheckpointChecksum(string text)
        {
            // FNV-1a over the ASCII record, excluding the checksum itself.
            uint hash = 2166136261;
            foreach (char character in text)
                hash = unchecked((hash ^ character) * 16777619u);
            return hash;
        }
    }
}
