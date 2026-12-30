using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal enum StreetSpot { None, Prop, News, Person, Cache }
        internal enum StreetProp { Lamp, Crate, Bench, Poster }

        internal sealed class StreetBlock
        {
            internal readonly string Scene, Headline, Article, Person, CacheName;
            internal readonly string Call, Reply, Encore, Retort;
            internal readonly int NewsX, PropX, PersonX, CacheX;
            internal readonly StreetProp Prop;
            internal readonly bool Room;

            internal StreetBlock(string scene, int newsX, int propX, StreetProp prop, int personX, int cacheX,
                bool room, string cacheName, string headline, string article, string person,
                string call, string reply, string encore, string retort)
            {
                Scene = scene;
                NewsX = newsX;
                PropX = propX;
                Prop = prop;
                PersonX = personX;
                CacheX = cacheX;
                Room = room;
                CacheName = cacheName;
                Headline = headline;
                Article = article;
                Person = person;
                Call = call;
                Reply = reply;
                Encore = encore;
                Retort = retort;
            }

            internal int PropWidth => Prop == StreetProp.Lamp ? 44 : Prop == StreetProp.Crate ? 68 : 100;
            internal int PropHeight => Prop == StreetProp.Lamp ? 154 : Prop == StreetProp.Poster ? 124 : 64;
            internal int CachePrize => Room ? 4 : 3;
        }

        // One of each interaction per chapter keeps the four checkpoint masks authoritative.
        // Positions are world X coordinates on the named road, in chapter order.
        static readonly StreetBlock[] streetBlocks =
        {
            new StreetBlock("01.05", 425, 1515, StreetProp.Lamp, 1940, 2290, true, "КОМНАТА ПРОПУСКОВ",
                "Тишина перевыполнила план", "За шёпот полагается доплата. Выдаётся шёпотом.", "Вахтёр",
                "Мне пропуск нужен?", "Уже пропустил. Даже обидно.", "А на выходе?", "На выходе отдадите вход."),
            new StreetBlock("02.08", 10290, 11270, StreetProp.Crate, 12295, 13520, false, "КОРОБКА ПОД ПЛИТОЙ",
                "Голуби захватили площадь", "Городской совет предлагает временно переименовать её в Крошкину.", "Дворник",
                "Чисто у вас.", "Это я мусор по алфавиту разложил.", "А где буква «М»?", "Мусор на букву «М» засекречен."),
            new StreetBlock("03.01", 445, 950, StreetProp.Poster, 1985, 1265, true, "КОМНАТА ЗАПАСНЫХ СМЕТ",
                "Будущее сдано вчера", "Приёмку перенесли на завтра. Вчерашних посетителей просят подождать.", "Макетчик",
                "Это город будущего?", "Да. В масштабе расходов — один к одному.", "А где люди?", "Люди в смету не вошли."),
            new StreetBlock("04.01", 365, 1880, StreetProp.Bench, 604, 2305, true, "КОМНАТА ЗА БУФЕРОМ",
                "Поезд ушёл по расписанию", "Расписание, оставшееся на перроне, всё отрицает.", "Весовщик",
                "Сколько весит багаж?", "Смотря сколько в нём надежд.", "А мои надежды?", "Ваши идут ручной кладью."),
            new StreetBlock("05.01", 425, 1235, StreetProp.Crate, 1395, 1755, false, "ПАКЕТ ПОД ОБШИВКОЙ",
                "Ветер в вагон не пустили", "Без билета он поехал на крыше и теперь требует одеяло.", "Кровельщик",
                "Давно на крыше?", "С тех пор как купил верхнюю полку.", "И как полка?", "Вид хороший. Кипяток сдувает."),
            new StreetBlock("06.01", 445, 580, StreetProp.Lamp, 1385, 1730, true, "КУПЕ БЕЗ НОМЕРА",
                "Чай подорожал на стакан", "Подстаканник по-прежнему можно подержать бесплатно.", "Попутчица",
                "Вы выходите?", "Из себя регулярно. Из вагона пока рано.", "Где тут кипяток?", "Слышите свист? Это цены."),
            new StreetBlock("07.03", 395, 535, StreetProp.Poster, 1900, 2775, false, "КОНВЕРТ ПОД БИРКОЙ",
                "Багаж прибыл раньше хозяев", "Чемоданы уже сняли номер и хозяев не ждут.", "Носильщик",
                "Чемодан не видали?", "Видал. Он спросил то же самое про вас.", "Он хоть не тяжёлый?", "Характер тяжёлый. Ручка удобная."),
            new StreetBlock("08.01", 395, 530, StreetProp.Bench, 1135, 1570, true, "БУДКА ПОД АРКОЙ",
                "Туман занял очередь", "За ним уже трое. Кто первый, всё равно не видно.", "Привратник",
                "Далеко до арки?", "В тумане всё рядом. Даже вчера.", "А где начало очереди?", "Там, где перестали видеть конец."),
            new StreetBlock("09.01", 415, 790, StreetProp.Crate, 1720, 2280, false, "СВЁРТОК ПОД ТУМБОЙ",
                "Пельмени вышли из кастрюли", "Столовая просит не называть это побегом до обеда.", "Буфетчица",
                "Пельмени есть?", "Были. Сейчас смена у них.", "Чем их ловить?", "Сметаной. Только не смотрите в глаза."),
            new StreetBlock("10.01", 412, 955, StreetProp.Poster, 1130, 1950, true, "ПОДЪЕЗДНАЯ КЛАДОВАЯ",
                "Двор подмели до основания", "Шелуху перенесли на соседний двор для отчётности.", "Домоуправ",
                "Кто семечки лузгает?", "Раньше жильцы. Теперь в основном стены.", "Звонок работает?", "Да, но звонит соседям."),
            new StreetBlock("11.01", 435, 630, StreetProp.Bench, 1450, 2590, false, "СУМКА НА ОТКОСЕ",
                "Тачка прошла техосмотр", "Инспектор догнал её уже после выдачи справки.", "Смотритель пути",
                "Тормоза проверяли?", "Да. Не нашли. Поставили галочку.", "А звонок есть?", "Звонок есть. Догонит на спуске."),
            new StreetBlock("12.01", 430, 910, StreetProp.Lamp, 1120, 1530, true, "ОТСЕК МАРКШЕЙДЕРА",
                "Карьер признан углублением", "На торжественном открытии перерезали мерную верёвку.", "Замерщик",
                "Глубоко?", "Дна пока нет. В смете уже есть.", "А эхо что говорит?", "Просит говорить по одному.")
        };

        const float StreetReach = 100;
        internal const float StreetBreakDuration = .42f;
        const int StreetNewsBits = (1 << 12) - 1;
        StreetSpot streetPanel;
        float streetPreviousX, streetPreviousHeight, streetNoticeLeft;
        bool streetPreviousImpulse, streetAlternate, streetPrize;
        string streetNotice;

        internal bool StreetOpen => streetPanel != StreetSpot.None && OnRoad && !Lost && !Flow.Done;
        internal StreetSpot StreetPanel => streetPanel;
        internal bool StreetAlternate => streetAlternate;
        internal bool StreetPrize => streetPrize;
        internal float StreetBreakLeft { get; private set; }
        internal string StreetNotice => streetNoticeLeft > 0 ? streetNotice : null;
        internal StreetBlock StreetHere
        {
            get
            {
                int chapter = Chapter;
                if (!OnRoad || chapter < 1 || chapter > streetBlocks.Length)
                    return null;
                StreetBlock block = streetBlocks[chapter - 1];
                return Id == block.Scene ? block : null;
            }
        }

        int StreetBit => 1 << (Chapter - 1);
        internal bool StreetBroken => (BrokenMask & StreetBit) != 0;
        internal bool StreetRead => (NewsMask & StreetBit) != 0;
        internal bool StreetCached => (CacheMask & StreetBit) != 0;
        internal int StreetNewsCount
        {
            get
            {
                int count = 0;
                for (int bits = NewsMask & StreetNewsBits; bits != 0; bits &= bits - 1)
                    count++;
                return count;
            }
        }

        void ResetStreet()
        {
            streetPanel = StreetSpot.None;
            streetPreviousX = float.NaN;
            streetPreviousHeight = streetNoticeLeft = StreetBreakLeft = 0;
            streetPreviousImpulse = streetAlternate = streetPrize = false;
            streetNotice = null;
        }

        void StreetAnnounce(string notice)
        {
            streetNotice = notice;
            streetNoticeLeft = 2.2f;
        }

        void StreetTakeNews()
        {
            if (StreetRead)
                return;
            NewsMask |= StreetBit;StreetOrder();
            bool complete = (NewsMask & StreetNewsBits) == StreetNewsBits;
            if (complete)
                Reward(6);
            StreetAnnounce(complete ? "ПОДШИВКА 12/12   ·   +6 МОН." : $"ГАЗЕТА В ПОДШИВКЕ   ·   {StreetNewsCount}/12");
        }

        void StreetBreak()
        {
            if (StreetBroken)
                return;
            BrokenMask |= StreetBit;StreetOrder();
            StreetBreakLeft = StreetBreakDuration;
            ImpactPrint(StreetHere.PropX,Facing);
            Reward(1);
            if(Chapter!=4)StreetAnnounce("РАЗБИТО   ·   +1 МОН.");
        }

        internal StreetSpot StreetNearby(StreetBlock block)
        {
            StreetSpot nearest = StreetSpot.None;
            float distance = StreetReach;
            void Consider(StreetSpot spot, int world)
            {
                float gap = Math.Abs(world - WorldX);
                if (gap >= distance)
                    return;
                distance = gap;
                nearest = spot;
            }

            Consider(StreetSpot.News, block.NewsX);
            if (Height <= 100)
            {
                if (!StreetBroken)
                    Consider(StreetSpot.Prop, block.PropX);
                Consider(StreetSpot.Person, block.PersonX);
                if (!StreetCached || block.Room)
                    Consider(StreetSpot.Cache, block.CacheX);
            }
            return nearest;
        }

        bool StreetInput(string key)
        {
            if (StreetOpen)
            {
                if (key == "next" || key == "close")
                {
                    if (streetPanel == StreetSpot.Person)
                        streetAlternate = !streetAlternate;
                    streetPanel = StreetSpot.None;
                    return true;
                }
                return key == "secret" || key == "streetPanel";
            }

            if (key != "secret" && key != "fire")
                return false;
            StreetBlock block = StreetHere;
            if (block == null || PanelOpen || CellarOpen || Lost || Flow.Done)
                return false;
            if (key == "fire")
            {
                if (!StreetBroken && StreetFireHits(block))
                    StreetBreak();
                return false;
            }
            if (WhiteMarch)
                return false;

            StreetSpot spot = StreetNearby(block);
            streetPrize = false;
            switch (spot)
            {
                case StreetSpot.None:
                    return false;
                case StreetSpot.Prop:
                    StreetBreak();
                    return true;
                case StreetSpot.News:
                    StreetTakeNews();
                    break;
                case StreetSpot.Person:
                    if((TalkMask&StreetBit)==0)streetAlternate=((int)(Time*10)+Chapter)%2==0;
                    streetPrize = (TalkMask & StreetBit) == 0;
                    if (streetPrize)
                    {
                        TalkMask |= StreetBit;StreetOrder();
                        Reward(1);
                    }
                    break;
                case StreetSpot.Cache:
                    streetPrize = !StreetCached;
                    if (streetPrize)
                    {
                        CacheMask |= StreetBit;StreetOrder();
                        Reward(block.CachePrize);
                    }
                    break;
            }
            Tracking = false;
            streetPanel = spot;
            return true;
        }

        bool StreetFireHits(StreetBlock block)
        {
            if (dash > 0 || Mushroom || Flash || Switching || Sliding)
                return false;
            float offset = block.PropX - WorldX;
            if (Chapter == 11)
                return Ram <= 0 && Math.Abs(offset) <= 165 && Height <= 110;
            if (Flow.Selected.Length == 0)
                return false;

            float screenX = block.PropX - CameraX;
            int direction = aimed ? (aimX < X ? -1 : 1) : Facing;
            switch (Flow.Selected)
            {
                case "special":
                    return offset * direction >= -70 && offset * direction <= SpecialReach
                        && Height <= 150;
                case "conductor":
                    return offset * direction >= -65 && offset * direction <= 520 && Height <= 150;
                case "gas":
                    return Math.Abs(offset - 315 * direction) <= 506 && Height <= 150;
                default:
                    return Math.Abs(offset) <= 560 && Height <= 180
                        && InLine(screenX, block.PropWidth / 2f, 612 - block.PropHeight);
            }
        }

        static bool StreetCrosses(float from, float to, int world, float radius) =>
            Math.Min(from, to) <= world + radius && Math.Max(from, to) >= world - radius;

        void StreetTick(float dt)
        {
            StreetBlock block = StreetHere;
            if (block == null || StreetOpen || PanelOpen || CellarOpen || Lost || Flow.Done
                || !(dt > 0) || float.IsInfinity(dt))
                return;

            streetNoticeLeft = Math.Max(0, streetNoticeLeft - dt);
            StreetBreakLeft = Math.Max(0, StreetBreakLeft - dt);
            float previous = float.IsNaN(streetPreviousX) ? origin : streetPreviousX;
            bool impulse = dash > 0 || Sliding || Ram > 0 || Mushroom;
            if (!StreetBroken && (impulse || streetPreviousImpulse) && Math.Abs(WorldX - previous) > .01f
                && Math.Min(streetPreviousHeight, Height) <= block.PropHeight
                && StreetCrosses(previous, WorldX, block.PropX, block.PropWidth / 2f + 32))
                StreetBreak();
            if (!StreetRead && StreetCrosses(previous, WorldX, block.NewsX, 56))
                StreetTakeNews();
            streetPreviousX = WorldX;
            streetPreviousHeight = Height;
            streetPreviousImpulse = impulse;
        }
    }

    public sealed partial class SliceStage
    {
        const float StreetGround = 612;
        const string StreetWood = "624331", StreetMetal = "42615A", StreetPaper = "EAD5A8";

        void Street(SliceGame g)
        {
            var block = g.StreetHere;
            if (block == null)
                return;
            float camera = g.CameraX;
            float x = block.PropX - camera;
            if (StreetInView(x))
                StreetObject(g, block, x);
            x = block.NewsX - camera;
            if (StreetInView(x))
                StreetPress(x, g.StreetRead);
            x = block.PersonX - camera;
            if (StreetInView(x))
                StreetVendor(x, StreetGround, g.Chapter);
            x = block.CacheX - camera;
            if (StreetInView(x))
                StreetHidingPlace(x, g.StreetCached);
        }

        static bool StreetInView(float x) => x >= -64 && x <= 1344;

        void StreetObject(SliceGame g, SliceGame.StreetBlock block, float x)
        {
            float y = StreetGround;
            ContactShadow(x, block.PropWidth);
            if (g.StreetBroken)
            {
                Cutout(x - 30, y - 16, 60, 16, StreetWood, 0, 16, 18, 7, 41, 0, 60, 16);
                float travel = 1 - g.StreetBreakLeft / SliceGame.StreetBreakDuration;
                if (g.StreetBreakLeft > 0)
                    for (int i = 0; i < 6; i++)
                    {
                        float shardX = x + (i - 2.5f) * (12 + 17 * travel);
                        float shardY = y - 28 - (105 + 18 * (i % 3)) * travel * (1 - travel);
                        Cutout(shardX, shardY, 12, 9, i % 2 == 0 ? Gold : StreetWood, 0, 7, 5, 0, 12, 4, 8, 9);
                    }
                return;
            }

            switch (block.Prop)
            {
                case SliceGame.StreetProp.Lamp:
                    Box(x - 14, y - 8, 28, 8, Black);
                    Box(x - 5, y - 115, 10, 107, Black);
                    Box(x - 2, y - 115, 3, 104, StreetMetal);
                    Cutout(x - 22, y - 154, 44, 44, Black, 0, 10, 14, 0, 30, 0, 44, 10, 36, 44, 8, 44);
                    Cutout(x - 15, y - 140, 30, 23, Gold, 0, 0, 30, 0, 25, 23, 5, 23);
                    Box(x - 2, y - 139, 4, 21, StreetWood);
                    break;
                case SliceGame.StreetProp.Crate:
                    Box(x - 34, y - 63, 68, 63, Black);
                    Box(x - 30, y - 59, 60, 55, StreetWood);
                    Box(x - 29, y - 45, 58, 2, Black);
                    Box(x - 29, y - 24, 58, 2, Black);
                    Cutout(x - 29, y - 56, 58, 50, "BD8952", 0, 0, 12, 0, 58, 42, 58, 50, 48, 50, 0, 9);
                    Box(x + 6, y - 52, 18, 19, StreetPaper, "↑", 15, Black);
                    break;
                case SliceGame.StreetProp.Bench:
                    Box(x - 44, y - 55, 7, 55, Black);
                    Box(x + 37, y - 55, 7, 55, Black);
                    Box(x - 50, y - 63, 100, 25, Black);
                    Box(x - 47, y - 60, 94, 19, StreetMetal);
                    Box(x - 47, y - 52, 94, 2, Black);
                    Box(x - 50, y - 31, 100, 12, Black);
                    Box(x - 47, y - 30, 94, 6, "9A9D68");
                    break;
                case SliceGame.StreetProp.Poster:
                    Box(x - 43, y - 83, 8, 83, Black);
                    Box(x + 35, y - 83, 8, 83, Black);
                    Box(x - 50, y - 124, 100, 85, Black);
                    Box(x - 46, y - 120, 92, 77, StreetPaper);
                    Box(x - 46, y - 120, 92, 5, Red);
                    Box(x - 46, y - 113, 92, 24, null, "РЕМОНТ", 16, Red);
                    Box(x - 46, y - 90, 92, 20, null, "ВСЕГО", 15, Black);
                    Box(x - 31, y - 56, 62, 3, StreetWood);
                    break;
            }
        }

        void StreetPress(float x, bool read)
        {
            float y = StreetGround;
            ContactShadow(x, 58);
            Box(x - 26, y - 57, 52, 57, Black);
            Box(x - 22, y - 52, 44, 47, StreetMetal);
            Box(x - 32, y - 43, 64, 22, Black, "ПЕЧАТЬ", 12, StreetPaper);
            Cutout(x - 25, y - 77, 50, 27, read ? "C6AE80" : StreetPaper,
                0, 5, 39, 0, 50, 8, 50, 21, 5, 27);
            Box(x - 16, y - 70, 30, 4, Red);
            Box(x - 15, y - 62, 22, 2, StreetWood);
            if (!read)
                Box(x - 4, y - 94, 8, 8, Gold);
        }

        void StreetVendor(float x, float y, int chapter)
        {
            bool road = y == StreetGround;
            float size=road?(chapter==4?116:139):173;
            if(road){
                ContactShadow(x,64);
                Box(x-18,y-size-36,36,29,StreetMetal,"…",22,Gold);
            }else{
                Box(303,196,143,258,StreetWood);
                Box(306,199,137,252,StreetPaper);
                for(int j=0;j<20;j++)Box(309,206+12*j,131,1,"D2BA8A");
                x=375;
            }
            if(chapter==6||chapter==9)
                Art("inspector",x,y,size,flip:!road,width:2*size/3);
            else if(chapter==1)WatchmanPrint(x,y,size);
            else if(chapter==8||chapter==11)
                Art("officer",x,y,size,170,13,598,712,flip:!road);
            else if(chapter==10)
                Art("stationcast",x,y,size,74,0,493,626,flip:!road);
            else
                Art("stationcast",x,y,size,15,643,486,1250,flip:!road);
        }

        void StreetHidingPlace(float x, bool taken)
        {
            float y = StreetGround;
            ContactShadow(x, 92);

            if (taken)
            {
                Cutout(x - 43, y - 68, 83, 39, Black, 0, 0, 75, 8, 83, 39, 9, 31);
                Cutout(x - 39, y - 64, 74, 31, StreetMetal, 0, 0, 67, 7, 74, 31, 7, 24);
                Cutout(x - 36, y - 59, 64, 10, "91A280", 0, 0, 64, 7, 64, 10, 1, 2);
                Cutout(x - 33, y - 51, 53, 9, Black, 0, 0, 53, 6, 53, 9, 1, 2);
            }

            Cutout(x - 44, y - 44, 93, 44, Black, 0, 40, 5, 7, 19, 0, 93, 8, 89, 35, 81, 44);
            if (taken)
                Cutout(x - 34, y - 42, 78, 10, "AD8656", 0, 3, 7, 0, 78, 8, 74, 10);
            else
            {
                Cutout(x - 42, y - 50, 90, 25, Black, 0, 15, 12, 0, 90, 9, 82, 25);
                Cutout(x - 38, y - 46, 81, 16, StreetMetal, 0, 10, 9, 0, 81, 8, 76, 16);
                Cutout(x - 31, y - 44, 32, 8, "91A280", 0, 5, 5, 0, 32, 3, 30, 5);
                Cutout(x + 5, y - 49, 31, 18, Black, 0, 13, 6, 0, 31, 3, 25, 18);
                Cutout(x + 7, y - 47, 27, 14, StreetPaper, 0, 10, 5, 0, 27, 3, 22, 14);
                Cutout(x + 12, y - 46, 19, 7, StreetWood, 0, 0, 19, 2, 7, 7);
            }

            Cutout(x - 40, y - 31, 81, 27, "985D3C", 0, 23, 4, 0, 81, 7, 75, 27);
            Cutout(x + 39, y - 34, 8, 30, StreetWood, 4, 9, 8, 0, 5, 22, 0, 30);
            Cutout(x - 34, y - 26, 21, 5, "D39B60", 0, 0, 21, 1, 18, 4, 0, 5);
            Cutout(x - 36, y - 16, 23, 5, StreetWood, 0, 0, 23, 2, 18, 5, 0, 3);
            Cutout(x + 16, y - 20, 21, 5, "D39B60", 0, 0, 21, 1, 18, 5, 0, 3);
            Cutout(x + 14, y - 12, 20, 5, StreetWood, 0, 0, 20, 2, 17, 5, 0, 3);
            Cutout(x - 13, y - 27, 29, 21, StreetPaper, 0, 2, 27, 0, 29, 17, 25, 21, 2, 19);
            StreetCacheStar(x + 1, y - 17);
        }

        void StreetCacheStar(float x, float y)
        {
            Cutout(x - 4, y - 3, 8, 7, Red, 2, 0, 6, 0, 8, 4, 4, 7, 0, 4);
            Cutout(x - 2, y - 9, 4, 6, Red, 2, 0, 4, 6, 0, 6);
            Cutout(x + 2, y - 3, 7, 4, Red, 0, 0, 7, 0, 2, 4);
            Cutout(x, y + 1, 6, 7, Red, 4, 0, 6, 7, 0, 3);
            Cutout(x - 6, y + 1, 6, 7, Red, 2, 0, 6, 3, 0, 7);
            Cutout(x - 9, y - 3, 7, 4, Red, 0, 0, 7, 0, 5, 4);
        }

        float streetOverlayBottom;
        void StreetOverlay(SliceGame g)
        {
            var block = g.StreetHere;
            if (block == null || g.Lost || g.Flow.Done || (g.PanelOpen && !g.StreetOpen) || g.CellarOpen)
                return;
            if (g.StreetOpen)
            {
                StreetWindow(g, block);
                return;
            }

            var spot = g.AtHatch||g.AtPump||g.Flying ? SliceGame.StreetSpot.None : g.StreetNearby(block);
            string hint = spot switch
            {
                SliceGame.StreetSpot.Prop => "E   /   Разбить",
                SliceGame.StreetSpot.News => $"E   /   Читать газету   ·   {g.StreetNewsCount}/12",
                SliceGame.StreetSpot.Person => "E   /   Поговорить",
                SliceGame.StreetSpot.Cache => g.StreetCached ? "E  ·  Перечитать" : "E  ·  Читать",
                _ => null
            };
            int hintY=g.NoticeVisible?176:152;
            if (hint != null) streetOverlayBottom = hintY+38;
            if (spot == SliceGame.StreetSpot.Cache)
            {
                Box(552, hintY, 176, 34, Black);
                Box(554, hintY+2, 172, 30, StreetPaper, hint, 18, Black, "secret");
                Box(554, hintY+2, 4, 30, Red);
            }
            else if (hint != null)
            {
                Box(440, hintY, 400, 38, Black, hint, 20, Cream, "secret");
                Box(440, hintY, 4, 38, Gold);
            }
            if (g.StreetNotice != null && (g.Chapter!=4 || hint==null&&!g.RushActive))
            {
                int y = hint == null ? hintY : hintY+44;
                streetOverlayBottom = y + 34;
                Box(440, y, 400, 34, Black, g.StreetNotice, 18, Gold);
            }
        }

        void StreetWindow(SliceGame g, SliceGame.StreetBlock block)
        {
            Box(0, 0, 1280, 720, "211D19D9", key: "streetPanel");
            Box(274, 155, 732, 410, Gold);
            Box(280, 161, 720, 398, Black);
            switch (g.StreetPanel)
            {
                case SliceGame.StreetSpot.News:
                    Box(303, 184, 674, 288, StreetPaper);
                    Box(321, 196, 638, 40, null, $"ДОРОЖНЫЙ ЛИСТОК   № {g.Chapter:00}   /   {g.StreetNewsCount}/12", 23, Red);
                    Box(325, 240, 630, 3, Black);
                    Box(321, 254, 638, 68, null, block.Headline, 32, Black);
                    Box(321, 338, 638, 44, null, block.Article, 19, Black);
                    Box(325, 426, 630, 2, StreetWood);
                    Box(315, 431, 650, 32, null, "Полный выпуск о плесени ищите в журнале   /   M", 16, StreetWood);
                    break;
                case SliceGame.StreetSpot.Person:
                    StreetVendor(385, 423, g.Chapter);
                    Box(455, 215, 511, 34, StreetMetal, "Ленин", 18);
                    Box(455, 250, 511, 53, StreetPaper, g.StreetAlternate ? block.Encore : block.Call, 22, Black);
                    Box(455, 318, 511, 34, StreetMetal, block.Person, 18);
                    Box(455, 353, 511, 53, StreetPaper, g.StreetAlternate ? block.Retort : block.Reply, 22, Black);
                    if (g.StreetPrize)
                        Box(455, 424, 511, 30, null, "+1 МОН.", 18, Gold);
                    break;
                case SliceGame.StreetSpot.Cache:
                    Box(303, 179, 674, 46, StreetMetal, block.CacheName, 23, Cream);
                    if (block.Room)
                    {
                        Art(g.Chapter==6?"wagon":g.Chapter==1?"service":"cellar",640,429,193,width:644);
                        Box(318,236,644,193,"20140B51");
                        Box(345, 251, 590, 14, StreetWood);
                        Box(345, 362, 590, 12, StreetWood);
                        Box(353, 265, 8, 164, Black);
                        Box(918, 265, 8, 164, Black);
                        Art("props", 405, 361, 62, 695, 634, 1214, 1210);
                        Box(815, 326, 46, 35, StreetPaper);
                        Box(861, 317, 37, 44, StreetWood);
                    }
                    if(!block.Room)Art("freight",640,429,193,width:644);
                    Box(585,305,110,74,Black);
                    Box(592, 308, 96, 65, StreetWood);
                    Box(592, 329, 96, 5, Black);
                    Box(629, 325, 22, 17, Black);
                    if (g.StreetPrize)
                        SpoilsCoin(640, 288, 41);
                    Box(340, 434, 600, 36, null, g.StreetPrize ? $"+{block.CachePrize} МОН." : "УЖЕ ОБЫСКАНО", 21, Gold);
                    break;
            }
            Box(495, 492, 290, 49, Red, "Enter   /   На дорогу", 21, Cream, "next");
        }
    }
}
