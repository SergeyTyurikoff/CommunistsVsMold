using System;
using System.Collections.Generic;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const string Leaf="526A2A", Lime="BDD66D";
        // Slower panorama behind world-space landmarks.
        static readonly string[][] scenery = {
            new[]{"hall","gallery","service","service","colonnade"},
            new[]{"square","gates","square","gates","gates","square","gates","square"},
            new[]{"future","tunnel","tunnel","future","future","tunnel","future","future"},
            new[]{"station","station","freight","freight","station","freight","freight"}
        };
        static readonly string[][] places = {
            new[]{"Траурный зал","Караульная галерея","Котельная","Машинный зал","Колоннада"},
            new[]{"Красная площадь","Воскресенские ворота","Кремлёвская стена","Торговые ряды","Газетный киоск","Вдоль стены","Переход","Выставка"},
            new[]{"Выставка проектов","Строительный тоннель","Подземный склад","Павильон","Дворец Советов","Подземный переход","Стройка","К вокзалу"},
            new[]{"Московский вокзал","Перрон № 1","Товарный путь","Цистерны","Грузовая станция","Состав","Последний вагон"},
            new[]{"Крыша бронепоезда","По крышам","Сцепка","Броневагон","Броневагон"}
        };
        const float Scroll=.675f;
        const int Tile=1280;

        void Route(SliceGame g)
        {
            float left=g.Goal-g.WorldX;
            float target=g.X+left;
            int area=g.Chapter>=6?0:Math.Min(places[g.Chapter-1].Length-1,(int)((g.CameraX*Scroll+640)/Tile));
            string hint="";
            string objective=g.Chapter>=9?g.LastObjective:g.Chapter>=6?g.LineObjective:g.Id switch{
                "01.05"=>"Следуйте за военным","01.06"=>"Догоните военного","01.08"=>"Пройдите к выходу",
                "02.02"=>"Дойдите до чайника","02.03" when g.MustClear=>"Заражённые    "+g.Defeated+" / "+g.ClearGoal,
                "02.03"=>"Найдите киоск","02.08"=>"К выставке проектов",
                "03.01"=>"В подземный переход","03.03"=>"Выйдите из тоннеля","03.04"=>"К лавке",
                "03.07"=>"Пройдите стройку","03.12"=>"Снесите толпу справа   "+g.Scattered+" / "+SliceGame.RushPoints.Length,"03.13"=>"К вокзалу",
                "04.01"=>"К товарному поезду","04.02"=>"Вдоль цистерн","04.03"=>"Догоните состав",
                "05.01"=>"Доберитесь до второго вагона",
                "05.02"=>!g.Bounced?"T    /    Плесневый подскок":g.Echo>0?"W    /    Перепрыгните волну":"Бегите к броневагону",
                "05.03"=>g.EngineAlive?"Остановите мини-поезд":g.EngineHP==0?"Перешагните через поезд":"Пройдите расчёт",_=>"Вперёд"
            };
            objective=g.StretchObjective??objective;
            if(g.Chapter==1&&g.WorldX<g.Goal){
                // The guide sprints out of view, then reappears beyond each checkpoint.
                float start=g.Id=="01.05"?220:g.Id=="01.06"?SliceGame.GalleryEnd:SliceGame.BoilerEnd;
                float run=Math.Max(0,g.WorldX-start);
                float guideX=start+355+run*1.48f;
                float foot=603-10*Math.Abs((float)Math.Sin(run*.025f));
                if(guideX-g.CameraX<1400)
                    Art("officer",guideX-g.CameraX,foot,230*g.FigureScale,170,13,598,712,true);
                else if(left<620&&g.Id!="01.05")
                    Art("officer",target+451,607,230*g.FigureScale,767,10,1295,714);
            }

            if(g.Training&&target<1400)Art("props",target,612,80,695,634,1214,1210);
            if(g.Id=="02.03"&&target<1140)Art("squarecast",target+680,612,411,68,642,532,1230);
            Street(g);
            DrawFixtures(g);
            DrawBreakables(g);
            if(!holding)GroundBlood(g);
            HatchView(g);
            if(g.Id=="02.08"&&g.HasStationPit){
                float center=(g.PitLeft+g.PitRight)*.5f-g.CameraX;
                if(center>0&&center<1280){
                    Box(center-136,294,272,36,Black,g.StationPitOpen?"↓   В ВОДОСБРОС":"СТРЕЛЯЙТЕ В РЕШЁТКУ",17,Gold);
                    if(!g.StationPitOpen)Box(center-136,330,272*g.EarlyPitDamage/SliceGame.EarlyPitLimit,5,Red);
                    for(int i=-1;i<=1;i++)Cutout(center-11+48*i,342,22,14,Gold,0,0,22,0,11,14);
                }
            }
            if(g.HallChoice&&!holding){
                float sx=g.HallSealX-g.CameraX,sy=420+4*(float)Math.Sin(g.Time*4);
                Blot(sx,sy,26,Black);Blot(sx,sy,23,Gold);Blot(sx,sy,19,Red);
                Box(sx-20,sy-19,40,38,null,"★",25,Cream);
            }
            DrawTitan(g);
            if(g.Training&&g.WorldX<SliceGame.LessonTargetX+290){
                float x=SliceGame.LessonTargetX-g.CameraX;
                Box(x-6,541,12,71,"553325");
                Blot(x,516,42,Black);Blot(x,516,38,Cream);
                Blot(x,516,28,Red);Blot(x,516,17,Cream);Blot(x,516,9,Red);
                if(g.LessonHit){Blot(x,516,12,Black);Burst(x,516,22);}
#if UNITY_ANDROID && !UNITY_EDITOR
                const string targetHint="НАЖМИ «ОГОНЬ»";
#else
                const string targetHint="ЛКМ / F   ·   ВЫСТРЕЛ";
#endif
                Box(x-131,421,262,36,Black,g.LessonHit?"В ЯБЛОЧКО!":targetHint,18,Gold);
            }
            Crates(g);
            if(g.StorePresent){
                float shopX=g.StoreWorld-g.CameraX;
                if(shopX> -170&&shopX<1450){
                    Art("fungus",shopX,612,180,640,638,1244,1238);
                    if(g.StoreAvailable&&!g.PanelOpen&&!holding&&!g.CombatTelegraph)
                        Box(shopX-64,402,128,27,Black,"E  /  ЛАВКА",15,Gold,"store");
                }
            }
            if(!holding&&g.Chapter==4&&g.Id=="04.03"&&target<840)Carriage(target+620);
            Encounters(g,ref hint);
            if(holding){worldEnd=marks.Count;return;}
            Spoils(g);
            if(g.Id=="03.04"&&target<1160)Shop(target+535);
            if(g.Id=="03.12")DrawRush(g);
            if(g.Chapter>=9)LastEffects(g);
            if(g.Chapter>=6)LineFight(g);
            if(g.Chapter==5)RoofFight(g);
            if(g.Baggage&&g.Cover)LuggageCart(SliceGame.Luggage-g.CameraX,0);
            if(g.Mushroom)Fungus(g);else Player(g);
            if(!g.Mushroom&&g.Chapter!=7)SporeTrace(g);

            IncomingSpores(g);
            PounceMarks(g);
            Alerts(g);
            ribbonPlace=g.Chapter>=9?LastPlace(g):g.Chapter>=6?LinePlace(g):places[g.Chapter-1][area].ToUpperInvariant();
            ribbonObjective=objective;
            ribbonHint=g.Training||g.Nearest!=null&&g.Nearest.World<g.WorldX?hint:
                g.DoubleEnabled?(g.RushResult>0?"":g.Id=="02.03"?"W × 2   Двойной прыжок     S   Спуститься":""):null;
            if(g.Id=="02.03"&&g.MustClear&&g.RushResult==0&&g.WorldX<g.Goal-240)
                ribbonHint="Выстойте в раше и откройте проход";
            if(g.Id=="08.01"&&!g.UsedGust)
                ribbonHint=g.Flow.Selected=="maxim"?"Зажмите огонь и расчистите арку":
                    "Возьмите «Максим» из панели оружия";
            if(g.Id=="10.02"&&Array.Exists(g.Enemies,e=>e.ParasiteHatchAt>g.Time&&Math.Abs(e.World-g.WorldX)<320f))
                ribbonHint="Из носителя выйдет паразит. Отойдите";
            if(g.HallChoice)ribbonHint="Прыгните за печатью или пройдите внизу";
            if(g.Baggage&&!g.Stamp&&!g.Cover&&g.WorldX<SliceGame.Luggage)
                ribbonHint="При проверке спрячьтесь за тележкой   ·   "+(int)Math.Ceiling((SliceGame.Luggage-g.WorldX)/100f)+" м";
            if(g.Id=="03.13"&&!g.RoadRam&&g.WorldX<13540)
                ribbonHint=g.Charge>=1?"T   Пробить строй или сберечь Гриб для засады":"F   Стреляйте, пока Гриб заряжается";
            if(g.AtHatch)ribbonHint="E   Спуститься в коллектор";
            else if(g.Id=="02.08"&&g.StationPitOpen&&g.WorldX<g.PitLeft&&g.WorldX>g.PitLeft-550)
                ribbonHint="W   Перепрыгнуть пролом или спуститься вниз";
            else if(g.Height<0&&g.StationPitOpen)ribbonHint="W   /   Выберитесь из пролома";
            else if(g.Id=="02.03"&&g.MustClear&&g.WorldX>=g.Goal-240)
                ribbonHint="Зачистите оставшихся заражённых";
            if(g.Lost){
                string reason=g.TimedOut?"ВРЕМЯ ВЫШЛО":g.ContactLoss?"ПОРАЖЕНИЕ":
                    g.Id=="03.12"?"СИЛЫ НА ИСХОДЕ":"ОБЕЗВОЖИВАНИЕ";
                Talk(reason,"Повторите с начала участка.");
            }
        }

        void DrawRush(SliceGame g){
            for(int i=0;i<g.RushFighters.Length;i++){
                var fighter=g.RushFighters[i];
                float x=fighter.World-g.CameraX;
                if(x< -130||x>1370)continue;
                float hit=g.RushHits[i];
                float age=Math.Max(0,g.Time-hit);
                if(hit>0&&age>=.82f)continue;
                if(hit>0&&i%3!=0){
                    if(age<.26f)ShowFragments(x,(fighter.Top+fighter.Foot)*.5f,age/.26f,Red,4);
                    continue;
                }
                int frame=fighter.Phase switch{
                    SliceGame.RushPhase.Approach=>(int)(fighter.Travel/20)%4,
                    SliceGame.RushPhase.Windup=>3,
                    SliceGame.RushPhase.Lunge=>0,
                    _=>1
                };
                int row=fighter.Row, top=row%2==0?0:441;
                Art(sheets[row/2],x,fighter.Foot,fighter.Size,edges[row][frame],top,
                    edges[row][frame+1],top+boots[row,frame],fighter.Direction>0,fighter.HalfWidth*2);
                if(hit>0){
                    PrintBurst(age,fighter.HitDirection,fighter.Foot,SliceGame.RushPoints[i]);
                }else if(fighter.Phase==SliceGame.RushPhase.Windup){
                    float y=fighter.Top-13, tip=x+fighter.Direction*18;
                    Stroke(x,y-7,tip,y,3,Gold);
                    Stroke(x,y+7,tip,y,3,Gold);
                }else if(fighter.Phase==SliceGame.RushPhase.Lunge){
                    float y=fighter.Foot-fighter.Size*.45f;
                    Stroke(x-fighter.Direction*54,y+9,x+fighter.Direction*30,y,4,Red);
                }
            }
        }

        static bool Crowded(SliceGame g,SliceGame.Foe e){
            foreach(var other in g.Enemies)
                if(other!=e&&other.Health>0&&!other.Dormant&&!g.Hidden(other)&&
                    Math.Abs(other.World-e.World)<142&&Math.Abs(other.Top-e.Top)<66)return true;
            return false;
        }
        // Keep the closest callout on the silhouette. Lift simultaneous attacks in the same lane.
        static float WarningBar(SliceGame g,SliceGame.Foe e){
            int above=0;
            foreach(var other in g.Enemies){
                if(other==e||other.Health<=0||g.Hidden(other)||Math.Abs(other.World-e.World)>142||
                    Math.Abs(other.Top-e.Top)>62||other.Windup<=0&&other.Tactic!=SliceGame.TacticPhase.Windup)continue;
                float delta=Math.Abs(other.World-g.WorldX)-Math.Abs(e.World-g.WorldX);
                if(delta<0||delta==0&&other.World<e.World)above++;
            }
            return Math.Max(105-g.CameraLift,e.Top-30-46*Math.Min(above,3));
        }
        void Encounters(SliceGame g,ref string hint)
        {
            foreach(int point in g.Water){
                float x=point-g.CameraX;
                if(point==0||x< -65||x>1340)continue;
                ContactShadow(x,52);
                Art("props",x,612,80,695,634,1214,1210);
                if(!holding&&g.Height>=-27&&Math.Abs(x-g.X)<195){
                    string pickup=g.CanAddWater?"+1 в рюкзак":g.Flow.Campaign.ItemsConfiscated?"Рюкзак изъят":"Рюкзак полон";
                    Box(x-76,505,152,22,Black,pickup,16,Lime);
                }
            }
            if(!holding&&!g.NoticeVisible&&g.Life>=g.MaxLife*.4f&&g.FieldLesson is string lesson)Box(326,80,600,24,Black,lesson,18,Gold);
            else if(!g.NoticeVisible&&!g.FieldAction&&g.WaterFlash>0)Box(933,84,334,36,Leaf,$"КИПЯТОК В РЮКЗАКЕ   /   {g.Drinks} из {SliceGame.WaterLimit}",17);
            int scatteredBodies=0;
            List<(float x,float bar,bool lob)> sporeWarnings=null;
            foreach(var e in g.Enemies){
                if(holding&&(e.Health<=0||g.ArrivalWarning(e)))continue;
                if(!holding&&e.ReturnFlash>0)Box(g.X-78,Math.Max(110,324-g.Height),156,33,Black,"ОТБИТО!",19,Sun);
                if(g.Hidden(e)||!g.Visible(e)||(e.Health==0&&e.Fall<=0))continue;
                float x=e.World-g.CameraX;
                bool left=e.Health==0?e.Knock<0:e.Windup>0||e.PounceWindup||e.PounceFlight||e.Sprint>0||e.Hop>0||e.Braced?e.Direction>0:x<g.X;
                float sign=left?-1:1;
                float fall=.82f-e.Fall;
                if(e.Health>0&&e.Hop<=0)x+=sign*e.Stagger*83;
                bool fallingIn=g.ArrivalWarning(e);
                float floor=g.RoadSupport(e.World);
                if(e.Rise==floor&&e.Health>0&&!fallingIn)ContactShadow(x,84*e.Scale,612-floor);
                int start=marks.Count;
                if(e.Winged&&e.Health>0)WingInk(g,e,x);
                if(e.Kind!=LastKind.Plain){LastActor(g,e,x,left);}
                else if(e.Ceiling){
                    Cell(0,(int)(e.Travel/34)%4,x,e.Foot,197,!left);
                    var m=marks[marks.Count-1];m.x+=m.w;m.y+=m.h;m.angle=180;
                }else if(e.Walker){
                    if(e.Rising<0)Cell(5,0,x,e.Foot,203,left);
                    else if(e.Rising>0)Art("whitecoat",x,e.Foot+2,222-Unit(e.Rising)*135,flip:left,width:148);
                    else{
                        int stride=(int)(e.Travel/28)%4;
                        int frame=e.Stagger>0||e.Health<=0?3:stride==1||stride==3?2:stride==2?1:0;
                        var (l,t,r,b)=frame switch{
                            1=>(972,9,1301,499),2=>(277,521,558,1009),
                            3=>(951,517,1296,1008),_=>(209,8,562,495)
                        };
                        Art("whitewalk",x,e.Foot+2,222,l,t,r,b,left);
                    }
                }else if(e.Crew){
                    if(e.Health>0){
                        Cell(5,2,x-e.Direction*89,e.Foot,169,left);
                        if(e.Active){
                            bool burst=e.Cooldown>=.95f&&e.Cooldown<1.54f;
                            if(e.Windup>0)Box(x+(e.Direction<0?-835:0),526,835,3,"C42A21B8");
                            if(burst){
                                for(int i=0;i<6;i++){
                                    float sx=x+e.Direction*(79+((e.Cooldown*1170+i*131)%780));
                                    Stroke(sx,522,sx+36*e.Direction,522,5,Gold);
                                }
                                Burst(x+e.Direction*85,522,34);
                            }
                        }
                    }
                    Cell(5,0,x,e.Foot,181,left);
                }else if(!StrainActor(e,x,left)){
                    if(e.Style>=SliceGame.Foe.Courier)SpecialFoe(e,x,left);
                    else{
                        bool squat=g.Id=="05.02"&&e==g.Enemies[0]&&g.Echo>.88f&&g.Echo<1.3f;
                        EnemyFrame(e,x,left,squat?154:e.Style==2?231:e.Style==1?204:217);
                    }
                }
                ScaleArt(start,x,e.Foot,e.Scale);
                if(holding)continue;
                EnemyActing(g,e,start,x,left);
                if(e.Health>0)HitInk(e,x);
                if(fallingIn){
                    for(int i=start;i<marks.Count;i++)marks[i].y-=g.ArrivalOffset(e);
                    continue;
                }
                if(e.Health==0){
                    DrawParasiteHostWarning(g,e,x,e.Foot);
                    // In a dense wave keep the closest detail on heavy hits, simplify distant falls.
                    bool distant=scatteredBodies>=4&&Math.Abs(x-g.X)>265&&!e.DetachedArm;
                    PrintBurst(fall,e.Knock,e.Foot,(int)e.World,g.EarlyControls?Math.Max(1f,e.DeathForce):e.DeathForce,e.DetachedArm,distant);
                    scatteredBodies++;
                    HitInk(e,x);
                    MoldFlecks(g,e,x);
                    if(!g.RoadRam&&g.Chain<2&&e.Paid>0&&(g.SprayLeft<=0||g.SprayLeft<SliceGame.SprayDuration-.24f))
                        Box(x-36,Math.Max(108,e.Top-39-56*fall),72,30,Black,"+"+e.Paid,18,Gold);
                    continue;
                }

                if(e.Stagger>0){
                    MoldFlecks(g,e,x);
                    if(!g.LightEffects&&e.Stagger>.09f){
                        float y=e.Top+(e.Foot-e.Top)*.41f;
                        for(int j=-1;j<=1;j++)
                            Stroke(x-13*e.Direction,y-6*j,x-33*e.Direction,y-17*j,3,"FAD580D4");
                    }
                }
                if(e.Dormant)continue;
                if(e.Kind==LastKind.Shawarma)continue; // Dedicated phase meter.
                if(e.Kind==LastKind.King||e.Kind==LastKind.Chief){if(g.FieldAction)pinnedBoss=e;else LastBar(e);continue;}
                bool warning=e.PounceWindup||e.Windup>0||e.Tactic==SliceGame.TacticPhase.Windup;
                if(!warning&&g.DepthIndex>=2&&e.Rise>=0&&!e.PackLeader)continue;
                float bar=warning?WarningBar(g,e):Math.Max(81-g.CameraLift,e.Top-30);
                bool showBar=e.Level>0||!g.FieldAction||e.PounceWindup||e.Health<e.MaxHealth||e.Windup>0||e.PackLeader||e.MaxHealth>=5;
                if(warning&&e.Kind==LastKind.Plain&&!g.LightEffects){
                    float tip=x+e.Direction*26;
                    float h=e.Top+(e.Foot-e.Top)*.44f;
                    for(int j=-1;j<=1;j+=2)
                        Stroke(tip,h,tip-e.Direction*10,h+j*9,3,e.PounceWindup?Gold:"FF7749");
                }
                if(g.Chapter==10&&!warning&&e.Health==e.MaxHealth&&!e.PackLeader&&Math.Abs(e.World-g.WorldX)>375)showBar=false;
                if(showBar&&e.MaxHealth>0){
                    Box(x-52,bar,104,14,Black);
                    float pipWidth=e.Level>0?56f/e.MaxHealth:96/e.MaxHealth;
                    float pipGap=e.Level>0?1:2;
                    if(g.LightEffects||g.Chapter==10||e.MaxHealth>16){
                        float w=e.Level>0?56:96;
                        Box(x-48,bar+3,w,8,"534237");
                        Box(x-48,bar+3,w*e.Health/e.MaxHealth,8,e.Stagger>0?Cream:Red);
                    }else for(int j=0;j<e.MaxHealth;j++)
                        Box(x-48+(e.Level>0?j*pipWidth:j*96/e.MaxHealth),bar+3,pipWidth-pipGap,8,
                            j<e.Health?(e.Stagger>0?Cream:Red):"534237");
                    if(e.Level>0)Box(x+11,bar,41,14,null,"УР. "+e.Level,11,Gold);
                }
                StrainMarks(g,e,x,bar);TacticMarks(g,e,x,bar);RankSeal(e,x,bar);
                if(e.Walker&&e.Windup>0)
                    Box(Math.Max(6,Math.Min(1114,x-80)),bar-26,160,26,Red,"ХВАТКА!  /  S",15,Cream);
                bool lessonHop=g.Training&&e.Style==SliceGame.Foe.Courier&&e.Hop>0&&!e.PounceWindup;
                if(lessonHop){
                    // The landing marker comes from Alerts. The short trail belongs to the foe.
                    float side=Math.Sign(e.HopToX-e.HopFromX);
                    for(int i=1;i<=3;i++){
                        float px=x-side*(35+i*13), py=e.Foot-75+i*8;
                        Stroke(px-side*11,py+5,px,py,2,"FFE3AECA");
                    }
                }
                if(e.Style>=SliceGame.Foe.Courier&&!lessonHop&&!e.Cloudpants){
                    string name=e.PackLeader?(e.Windup>0?"ПРЫГАЙ!":"ВОЖАК"):e.Crew?(e.Windup>0?"S    ПОДКАТ":"РАСЧЁТ"):e.Style switch{
                        SliceGame.Foe.Spitter=>e.Windup>0?(e.Lob?"НАВЕС!":"СПОРА!"):"СПОРОВИК",
                        SliceGame.Foe.Courier=>e.PounceWindup?"НАСКОК!":e.Hop>0?"ПРЫЖОК!":e.Windup>0?"РЫВОК!":"КУРЬЕР",
                        _=>e.Windup>0?(e.WindingWave?"ВОЛНА!":"ПРЫГАЙ!"):"ТРУТОВИК"
                    };
                    bool showName=!e.PounceFlight&&(e.PounceWindup||e.Windup>0||
                        !warning&&!Crowded(g,e)&&(e.PackLeader||!g.RushActive&&!e.Reinforcement)&&bar+g.CameraLift>=102);
                    if(showName&&g.Id=="04.01"&&e.Style==SliceGame.Foe.Spitter&&e.Kind==LastKind.Plain&&e.Windup>0){
                        sporeWarnings ??= new List<(float x,float bar,bool lob)>();
                        sporeWarnings.Add((x,bar,e.Lob));
                    }else if(showName)
                        Box(Math.Max(0,Math.Min(1160,x-60)),bar-26,120,26,warning?Red:Black,name,15,warning?Cream:Gold);
                }
            }
            if(sporeWarnings!=null)StationSporeWarnings(sporeWarnings);
            if(g.Nearest!=null||g.MustClear){
                if(g.Nearest!=null&&g.Nearest.World<g.WorldX)hint=g.Flow.Selected switch{
                    "special"=>"Враг позади    /    ЛКМ   Удар",
                    "gas"=>"Враг позади    /    ЛКМ   Облако",
                    _=>"Враг позади    /    ЛКМ   Стрелять"
                };
                if(g.Id=="02.03"&&g.Nearest!=null&&g.Defeated<3&&!g.RushActive&&g.Time<2&&!g.Lost)
                    Talk("ЗАРАЖЁННЫЙ",g.Defeated==0?"Владимир Ильич, кипяточку не дадите?":g.Defeated==1?"Лысая башка, дай пирожка!":"Поворачивайся задом.");
            }
        }

        void StationSporeWarnings(List<(float x,float bar,bool lob)> warnings){
            warnings.Sort((a,b)=>a.x.CompareTo(b.x));
            while(warnings.Count>0){
                var first=warnings[0];
                warnings.RemoveAt(0);
                float lastX=first.x, top=first.bar;
                int count=1;
                for(int i=0;i<warnings.Count;){
                    var next=warnings[i];
                    if(next.x-first.x>152)break;
                    if(next.lob!=first.lob||Math.Abs(next.bar-first.bar)>133){i++;continue;}
                    top=Math.Min(top,next.bar);
                    lastX=next.x;
                    count++;
                    warnings.RemoveAt(i);
                }
                string text=first.lob?"НАВЕС":"СПОРА";
                if(count>1)text+="  ×"+count;
                Box(Math.Max(0,Math.Min(1168,(first.x+lastX)/2-56)),top-25,112,23,Red,text,15,Cream);
            }
        }
        void ShockPrint(float x,float y,float t,float radius,string color){
            float spread=1-(1-t)*(1-t);
            for(int side=-1;side<=1;side+=2){
                float front=x+side*(20+(radius-20)*spread);
                float tail=front-side*(1-t)*80;
                Stroke(tail,y-3,front,y-3,7*(1-t)+1,Black);
                Stroke(tail,y,front,y,4*(1-t)+1,color);
                for(int i=0;i<3;i++){
                    float a=front-side*(13+17*i),b=y-8-(8+i*12)*4*t*(1-t);
                    Stroke(a,b,a+side*22*(1-t),b-7,4*(1-t)+1,i==1?Cream:color);
                }
            }
        }

        void PounceMarks(SliceGame g){
            if(g.StrikeWave>0)
                ShockPrint(g.PounceHitX-g.CameraX,601-g.PounceHitY,Unit(1-g.StrikeWave/.28f),SliceGame.StrikeRadius,Gold);
            foreach(var e in g.Enemies){
                if(e.Health<=0||g.Hidden(e))continue;
                if(!e.PounceWindup&&!e.PounceFlight&&e.PounceImpact<=0)continue;
                float x=e.PounceX-g.CameraX;
                if(x< -100||x>1380)continue;
                if(e.PounceImpact>0){
                    ShockPrint(x,601,Unit(1-e.PounceImpact/.25f),87,"FF7441");
                    continue;
                }
                // Lock to the landing point, including while the camera rises with a jump.
                float y=599-g.CameraLift;
                float t=Unit(e.PounceProgress);
                string hot=e.PounceFlight?"FF3A22":"FFAB3B";
                Box(x-79,y-4,158,10,Black);
                Box(x-76,y-1,152,4,hot);
                for(int sign=-1;sign<=1;sign+=2){
                    float tip=x+sign*(e.PounceFlight?10+27*(1-t):36+26*(1-t));
                    Stroke(tip+sign*13,y-25,tip,y-9,9,Black);
                    Stroke(tip+sign*13,y-24,tip,y-8,5,hot);
                }
                if(e.PounceWindup){
                    float start=e.World-g.CameraX;
                    for(int i=1;i<6;i++){
                        float f=i/6f;
                        float xx=start+(x-start)*f,yy=550-(e.PounceFromY+440*f)*(1-f);
                        Cutout(xx-6,yy-6,12,12,Black,0,0,12,0,6,12);
                        Cutout(xx-4,yy-4,8,8,hot,0,0,8,0,4,8);
                    }
                }
            }
        }

        void Spore(float x,float y,float size)
        {
            Box(x-size*.31f,y-size*.31f,size*.62f,size*.62f,"C5ED3F");
            Art("foes",x,y+size*.5f,size,700,124,837,259);
            Box(x-4,y-4,8,8,"FFFAC6");
        }

        // Keep threats in front of both the scenery and the hero.
        void IncomingSpores(SliceGame game)
        {
            foreach(var e in game.Enemies){
                if(e.Health<=0||e.Windup<=0||e.Kind!=LastKind.Plain||e.Dormant||
                    game.Hidden(e)||!game.Visible(e)||game.ArrivalWarning(e))continue;
                float charge=e.ChargeUp;
                if(e.Style==SliceGame.Foe.Spitter&&e.Lob){
                    // Use the launch mouth and the stored aim point, including its platform height.
                    float mouth=e.MouthX-game.CameraX, mouthY=e.MouthY;
                    float x=e.MarkX-game.CameraX, y=e.MarkY;
                    float arc=Math.Abs(e.MarkX-e.MouthX)>95?e.ArcHeight:0;
                    for(int i=1;i<=5;i++){
                        float f=i/6f;
                        float px=mouth+(x-mouth)*f, py=mouthY+(y-mouthY)*f-4*arc*f*(1-f);
                        Box(px-5,py-5,10,10,Black);
                        Box(px-3,py-3,6,6,Lime);
                    }
                    if(x>=-15&&x<=1295){
                        // A fixed aim point stays on the marked tier when the hero descends.
                        if(y+game.CameraLift>555){
                            y=551-game.CameraLift;
                            Cutout(x-7,y+14,14,9,Black,0,0,14,0,7,9);
                            Cutout(x-4,y+14,8,6,Lime,0,0,8,0,4,6);
                        }
                        Cutout(x-15,y-15,30,30,Black,15,0,30,15,15,30,0,15);
                        Cutout(x-12,y-12,24,24,Cream,12,0,24,12,12,24,0,12);
                        Cutout(x-10,y-10,20,20,Black,10,0,20,10,10,20,0,10);
                        float fill=4+6*charge;
                        Cutout(x-fill,y-fill,2*fill,2*fill,Lime,fill,0,2*fill,fill,fill,2*fill,0,fill);
                    }
                }else if(e.Style==SliceGame.Foe.Brute&&e.WindingWave){
                    // The crest starts at the foe's world position and travels along the ground.
                    float x=e.World-game.CameraX;
                    int dir=e.Direction;
                    // When the camera follows a jump, keep the direction above the inventory.
                    float floor=game.RoadSupport(e.World);
                    float lane=590-game.CameraLift-floor;
                    for(int i=1;i<=4;i++){
                        float tip=x+dir*SliceGame.Foe.WaveReach*i/5;
                        float tipFloor=game.RoadSupport(tip+game.CameraX);
                        if(tipFloor>floor)break;
                        floor=tipFloor;
                        float tipY=590-game.CameraLift-tipFloor;
                        float back=tip-14*dir;
                        Stroke(back,tipY-10,tip,tipY,9,Black);
                        Stroke(back,tipY+10,tip,tipY,9,Black);
                        string cue=charge*5>=i?Sun:Red;
                        Stroke(back,tipY-10,tip,tipY,5,cue);
                        Stroke(back,tipY+10,tip,tipY,5,cue);
                    }
                    Box(x-20,lane-6,40,12,Black);
                    float fill=6+28*charge;
                    Box(x-fill/2,lane-3,fill,6,Sun);
                }
            }
            foreach(var e in game.Enemies){
                if(e.WaveLeft>0){
                    float crest=e.Crest-game.CameraX;
                    int dir=Math.Sign(e.WaveSpeed);
                    // The marker follows the actual crest, including after the attacker's death.
                    if(game.CameraLift>20&&crest>=0&&crest<1280){
                        float top=571-game.CameraLift-game.RoadSupport(e.Crest);
                        float nose=dir>0?40:0;
                        Cutout(crest-20,top,40,30,Black,40-nose,0,nose,15,40-nose,30);
                        Cutout(crest-14,top+6,28,18,Sun,28-.7f*nose,0,.7f*nose,9,28-.7f*nose,18);
                        Box(crest-3,top+29,6,6,Black);
                    }
                    float trail=Math.Min(1,(SliceGame.Foe.WaveReach-e.WaveLeft*SliceGame.Foe.WaveRate)/105);
                    for(int i=4;i>=0;i--){
                        float tip=crest-dir*i*24*trail;
                        float h=(54-9*i)*Math.Min(1,e.WaveLeft*9);
                        if(tip< -50||tip>1330||h<7)continue;
                        // Torn triangular plates lift from the road behind the leading edge.
                        float tx=dir>0?32:2;
                        float floor=game.RoadSupport(tip+game.CameraX);
                        Cutout(tip-17,612-floor-h,34,h,Black,0,h,tx,0,34,h);
                        Cutout(tip-14,618-floor-h,28,h-6,i==0?Sun:Red,0,h-6,tx*.82f,0,28,h-6);
                    }
                }
                if(e.OrbTime<=0)continue;
                float x=e.OrbX-game.CameraX, y=e.OrbY;
                if(x< -40||x>1320||y<79||y>600-game.RoadSupport(e.OrbX))continue;
                float speed=Math.Max(1,(float)Math.Sqrt(e.OrbSpeed*e.OrbSpeed+e.OrbVertical*e.OrbVertical));
                for(int i=1;i<=5;i++)
                    Box(x-e.OrbSpeed/speed*i*13-5,y-e.OrbVertical/speed*i*13-5,12-i,12-i,e.Returning?Sun:Lime);
                Spore(x,y,39);
                if(e.Returning)Burst(x,y,15);
            }
        }

        // Draw the body last so that PrintBurst can split the actual sprite.

        void SpecialFoe(SliceGame.Foe e,float x,bool flip)
        {
            float dir=flip?1:-1;
            if(e.Style==SliceGame.Foe.Courier){
                int frame=e.PounceFlight||e.Hop>0?3:(int)(e.Travel/46)%6;
                int u=frame%3*512,v=frame/3*512;
                float lift=frame%3==0?13:0;
                if(e.Sprint>0||e.PounceFlight)for(int j=0;j<3;j++)
                    Stroke(x-36*dir,e.Foot-(134-17*j)*e.Scale,x-(95-j*18)*dir,e.Foot-(134-17*j)*e.Scale,4,Red);
                Art("courier",x,e.Foot-lift,198,u,v,u+512,v+512,flip);
            }else if(e.Style==SliceGame.Foe.Spitter){
                if(e.Windup>0&&!e.Lob){
                    float t=e.ChargeUp;
                    float tx=e.MarkX-e.World+x, ty=e.MarkY;
                    float from=x+e.MouthX-e.World;
                    float sy=e.MouthY;
                    for(int i=1;i<13;i++){
                        float f=i/13f;
                        float xx=from+(tx-from)*f,yy=sy+(ty-sy)*f;
                        Box(xx-4,yy-4,8,8,Black);
                        Box(xx-2,yy-2,4,4,i<=t*13?Sun:Lime);
                    }
                    Spore(from,sy,23+31*t);
                }
                EnemyFrame(e,x,flip,226);
            }else{
                float radius=SliceGame.Foe.Radius;
                if(e.Health>0&&(e.Windup>0?!e.WindingWave:e.Slam>0)){
                    Box(x-radius,e.Foot-11,2*radius,11,"AE3319D8");
                    for(int i=-6;i<=6;i++){
                        float px=x+i*31;
                        float rise=e.Slam>0?e.Slam*(119+i%3*22):0;
                        Stroke(px-7,e.Foot-1,px+4,e.Foot-12-rise,4,Sun);
                    }
                }
                float crouch=e.Windup>0?23*e.ChargeUp:0;
                EnemyFrame(e,x,flip,264-crouch);
            }
        }

        void BloodEdges(SliceGame g)
        {
            float strength=Unit(g.Splatter/.44f);
            int alpha=(int)(164f*strength*strength);
            if(alpha==0)return;

            string trail="871A19"+((int)(alpha*.78f)).ToString("X2");
            string drop="A02720"+alpha.ToString("X2");
            for(int i=0;i<18;i++){
                float sign=i%2==0?1:-1;
                float inset=(12+(i*47)%74)*(.48f+.52f*strength);
                float x=(sign>0?0:1280)+sign*inset;
                float y=138+(i*79)%386;
                float r=(5+i%6)*strength;
                Stroke(x,y,x-sign*r*3,y+r*(1+i%3),r,trail);
                Blot(x,y,r*.72f,drop);
            }
        }

        void Health(SliceGame g)
        {
            Box(920,20,360,44,Black,"ЖИЗНЬ     "+(int)Math.Ceiling(g.Life)+" / "+g.MaxLife,18);
            Box(920,64,360f*g.Life/g.MaxLife,8,g.Flow.Campaign.ThirstActive?Red:Lime);
        }
        void MoonTable(){
            // The trading post and the player's belt display the very same bottle.
            int first=marks.Count;
            ContactShadow(914,168);
            Art("landmarks",914,612,164,590,147,945,477);
            SupplyStamp(7,914,389,164,150);
            Box(692,229,444,53,"241A11","самогонка, но это не точно",24,"DFFF94");
            for(int i=first;i<marks.Count;i++)marks[i].fixedSize=true;
        }
        void MushroomButton(SliceGame g,bool ready){
            int first=marks.Count;
            float x=CastX(LockedX(g.X))+5,y=CastY(474);
            float r=ready?22+2*(float)Math.Sin(g.Time*6):22*Unit(g.Time*1.6f);
            if(r<1)return;
            Blot(x,y+3,r+5,Black);Blot(x,y,r+3,Gold);Blot(x,y,r,"224827");
            Blot(x,y-2,r*.84f,"89CC43");
            Cutout(x-r*.67f,y-r*.56f,r*1.34f,r*.66f,"183520",0,r*.66f,r*.12f,r*.27f,r*.44f,0,r*.9f,0,r*1.22f,r*.27f,r*1.34f,r*.66f);
            Box(x-r*.13f,y,r*.26f,r*.43f,"183520");
            if(ready){
                Box(x-38,y-38,76,76,null,key:"turbo");
                Box(x+40,y-19,148,38,Black,"←   Нажать",19,Lime,"turbo");
            }
            for(int i=first;i<marks.Count;i++)marks[i].fixedSize=true;
        }

        void Shop(float x)=>Art("fungus",x,608,389,640,638,1244,1238);
        // Each pose has a different trimmed footprint. Offsets follow the hips, not the coat tails.
        // Contact, compression, push-off and flight repeat on the opposite leg.
        static readonly (string sheet,int l,int t,int r,int b,int height,int dx,int lift)[] gait={
            ("moldrun",   10,10,437,414,223,-4,0),
            ("moldrest", 152,76,775,865,216,-17,0),
            ("moldswing",915, 9,1278,414,225,-4,0),
            ("moldswing",1341,8,1773,376,204,-2,25),
            ("moldswing", 12,452,431,866,223, 0,0),
            ("moldswing",480,452,825,866,216,-5,0),
            ("moldrun",  916,455,1266,866,225,-15,0),
            ("moldrun", 1342,455,1773,839,211,-6,19)
        };

        // Forward fists in atlas pixels, indexed by the same cuts as the run cycle.
        static readonly (int x,int y)[] MoldHands={
            (383,150),(725,426),(1244,97),(1688,97),
            (356,551),(796,544),(1235,587),(1720,554)
        };

        void MoldStride(float x,float foot,bool left,int frame)
        {
            var p=gait[frame];
            Art(p.sheet,x+(left?-p.dx:p.dx),foot-p.lift,p.height,p.l,p.t,p.r,p.b,left);
        }

        void Fungus(SliceGame g)
        {
            float bottom=612-g.Height;
            int start=marks.Count;
            if((g.RoadRam||g.Id=="03.12")&&g.Running){
                for(int i=0;i<4;i++){
                    float y=bottom-32-i*22;
                    Stroke(g.X-g.Facing*55,y,g.X-g.Facing*(130+(i%3)*21),y+2,4-i*.6f,i%2==0?Lime:Cream);
                }
                start=marks.Count;
            }
            Head(g.X+g.Facing*22*g.FigureScale,bottom-236*g.FigureScale);
            bool left=g.Facing<0;
            int frame=(int)(g.Stride/60)%gait.Length;
            if(g.MovingBackwards)frame=gait.Length-1-frame;
            if(!g.Grounded)Art("moldlenin",g.X,bottom,228,1232,12,2069,682,left);
            else{
                if(g.Height==g.RoadSupport(g.WorldX))ContactShadow(g.X,105,bottom);
                if(!g.Running)Art("moldrest",g.X+(left?12:-12),bottom,236,1050,5,1550,865,left);
                else MoldStride(g.X,bottom,left,frame);
            }
            if(g.ArmedMold&&(!g.Duel||g.Enemies[0].Health>0)){
                var body=marks[marks.Count-1];
                // Use the measured front fist in every infected form, including before the quarry.
                var hitGrip=!g.Grounded?(2028f,122f):!g.Running?(1477f,472f):MoldHands[frame];
                var hand=Socket(body,(hitGrip.Item1-body.l)/(body.r-body.l),(hitGrip.Item2-body.t)/(body.b-body.t));
                int direction=g.Facing;
                switch(g.Flow.Selected){
                    case "maxim":
                        var (x,y)=hand;
                        var shot=g.ShotLeft>0&&g.ShotDir==direction&&g.ShotItem=="maxim";
                        float tx=shot?g.ImpactX:g.CursorX,ty=shot?g.ImpactY:g.CursorY;
                        float sx=g.X+(x-g.X)*g.FigureScale,sy=bottom+(y-bottom)*g.FigureScale;
                        float tilt=g.Reloading?(float)ReloadTilt(g):shot||g.Tracking?(float)Math.Atan2(ty-sy,Math.Max(1,(tx-sx)*direction)):0;
                        Art("maxim",0,0,111,450,162,1530,708,left,220);
                        // The heavy receiver rotates around the knuckles instead of the muzzle.
                        tilt=Math.Max(-1.16f,Math.Min(1.02f,tilt));
                        Anchor(.11f,.30f,x,y,direction*(tilt-(shot?(float)FirearmKick("maxim",Unit(g.ShotLeft/SliceGame.ShotDuration)):0))*57.29578f);
                        Tip(.966f,.24f);
                        break;
                    case "conductor":LauncherPrint(g,hand.x,hand.y);break;
                    case "gas":
                        Art("bellows",0,0,110,flip:left,width:118);
                        Anchor(.29f,.08f,hand.x,hand.y,0);
                        Tip(.98f,.54f);
                        break;
                    case "mosin":case "obrez":case "pistol":
                        HeldPrint(g,left,bottom,hand);break;
                }
            }
            ScaleArt(start,g.X,bottom,g.FigureScale);
            if(g.Flow.Selected=="gas"&&muzzle?.art=="bellows"&&g.Mist>SliceGame.MistDuration-.16f&&
                g.FogDirection==g.Facing&&Math.Abs(g.FogX-315*g.Facing-g.WorldX)<85){
                var (x,y)=Socket(muzzle,tipU,tipV);
                float pressure=Unit((g.Mist-SliceGame.MistDuration+.16f)/.16f);
                Stroke(x,y,x+g.Facing*(14+32*pressure)*g.FigureScale,y-3,3+3*pressure,MistEdge[3]);
            }
            // Chapter VII's human mosaic is bypassed in the armed form.
            if(g.ArmedMold&&g.Chapter==7&&g.Flow.Selected=="special")
                SpecialPrint(g,g.X,bottom+87*(1-g.FigureScale),g.AutoMold?GreenPrint:WarmPrint,false);
            if(stopX.HasValue){
                float shift=LockedX(g.X)-g.X;
                headX+=shift;
                for(int i=start;i<marks.Count;i++)marks[i].x+=shift;
            }
            for(int i=0;i<10;i++){
                float phase=(g.Time*.85f+i*.17f)%1;
                float x=g.X+155*g.FigureScale*(float)Math.Cos(i*4.25f+phase);
                Box(x,bottom-10-235*phase*g.FigureScale,4+i%4,5+i%3,Lime);
            }
        }
        void Exhibition(SliceGame g)
        {
            string id=g.Id;
            Box(105,20,317,44,Black,"III   /   ГРИБ БУДУЩЕГО",18);
            if(!g.TurboCue)Health(g);
            string footer="ВЫСТАВКА ПРОЕКТОВ    /    МОСКВА";
            if(g.Chapter>=9)LastEffects(g);
            if(g.Chapter>=6)LineFight(g);
            if(g.Chapter==5)RoofFight(g);
            if(g.Baggage&&g.Cover)LuggageCart(SliceGame.Luggage-g.CameraX,0);
            if(g.Mushroom)Fungus(g);else Player(g);
            switch(id){
                case "03.01":
                    Box(778,421,213,50,Cream,"М А К Е Т",22,Black);
                    Talk("МОСКВА   /   ВЫСТАВКА","Проекты будущей Москвы");break;
                case "03.02":
                    Box(330,102,620,85,Red,"ДЫШИТЕ БУДУЩИМ",35);break;
                case "03.03":StoryLine("03.03",0);break;
                case "03.04":
                    if(!g.Flash||g.ShotLeft>0)
                        Cell(0,(int)(g.Time*5)%4,927+(g.Flash?24*(1-g.ShotLeft/SliceGame.ShotDuration):0),610,214,false);
                    Talk("НАХОДКА","Винтовка Мосина и последние капли кипятка.");
                    if(g.Flow.Selected=="mosin")Button(372,360,"ЛКМ   /   Проверить","fire");
                    else Box(222,646,516,52,null,"Выберите находку клавишей Q",19,Gold);
                    Button(758,212,"Q   /   Смена","switch","584131");return;
                case "03.05":
                    Shop(896);
                    Talk("СО СВОЕЙ КРУЖКОЙ",g.CanAddWater?"Кипяток и патроны за счёт заведения.":"Рюкзак полон. Патроны поместятся.");
                    Button(425,430,g.CanAddWater?"Забрать всё   ·   кипяток и 6 патронов":"Взять 6 патронов","two","325D6D");return;
                case "03.06":case "03.07":
                    MoonTable();
                    if(id=="03.07")StoryLine("03.07",0);
                    else Talk("ОБМЕННЫЙ ПУНКТ","РОТшильду — нефть. Народу — зелёный самогон.");
                    footer="ВЧЕРА — ОПАСНО.   СЕГОДНЯ — МОЖНО.   ЗАВТРА — НОРМА.";
                    break;
                case "03.08":
                    Talk("СНОВА ЖИВ!","Лечит, но превращает людей в плесень. В газете пишут, что так и надо.");
                    footer="САМОГОНКА    /    ВТОРОЙ ВИД ЛЕЧЕНИЯ";break;
                case "03.09":
                    Talk("ЛЕНИН","А что это за кнопка выросла?");
                    MushroomButton(g,false);return;
                case "03.10":
                    Talk("ЛЕНИН","А ну-ка, нажмём…");
                    MushroomButton(g,true);return;
                case "03.11":
                    if(g.Time>.38f)Talk("ЛЕНИН","Ох, сейчас бы поугнетать!");
                    return;
                case "03.13":Talk("ГРИБ","Вот это вштырило! Жми T и беги сквозь врагов. Дождись полной зарядки.");return;
                case "03.14":
                    Box(705,228,425,76,"244D46","МОСКОВСКИЙ ВОКЗАЛ    →",24);

                    footer="2   /   ЗЕЛЁНАЯ САМОГОНКА В РЮКЗАКЕ";break;
            }
            if(id=="03.14"){
                Box(920,84,255,48,Leaf,"ГРИБ",18);
                Art("moldlenin",956,124,36,594,38,874,306);
                Box(920,132,255*(id=="03.14"?g.Charge:1),5,Lime);
            }
            Box(12,640,650,64,null,footer,18,Gold);
        }
    }
}
