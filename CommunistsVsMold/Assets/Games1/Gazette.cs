using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        const string JournalPaper = "F0DFB6", JournalPale = "F8EBCB", JournalRule = "927755";
        const string JournalInk = "35271E", JournalRed = "852F25", JournalGreen = "42553D";
        const string JournalMuted = "695641", JournalClosed = "DFCCA7";

        static readonly string[] JournalNumbers =
            { "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII" };

        enum JournalFigure
        {
            Officer, Infected, Courier, Spore, Brute, Guard, Engine, Ceiling, Inspector,
            Whitecoat, Dumpling, Lizard, King, Hood, Chief, Medusa, Echo
        }

        sealed class JournalFoe
        {
            internal readonly JournalFigure Figure;
            internal readonly string Name, Trait, Remark;

            internal JournalFoe(JournalFigure figure, string name, string trait, string remark)
            {
                Figure = figure;
                Name = name;
                Trait = trait;
                Remark = remark;
            }
        }

        sealed class JournalChapter
        {
            internal readonly string ShortName, Title, Place, Route, Scene, Headline, Lead, Note;
            internal readonly JournalFoe[] Foes;

            internal JournalChapter(string shortName, string title, string place, string route, string scene,
                string headline, string lead, string note, params JournalFoe[] foes)
            {
                ShortName = shortName;
                Title = title;
                Place = place;
                Route = route;
                Scene = scene;
                Headline = headline;
                Lead = lead;
                Note = note;
                Foes = foes;
            }
        }

        static readonly JournalFoe JournalInfected = new JournalFoe(JournalFigure.Infected, "Заражённый",
            "Идёт на сближение.\nОпасен в толпе.", "По одному просят кипятку.\nТолпой требуют самовар.");
        static readonly JournalFoe JournalCourier = new JournalFoe(JournalFigure.Courier, "Курьер",
            "Разбегается и прыгает\nс уступа на уступ.", "Письмо можно не ждать.\nОн сам вас догонит.");
        static readonly JournalFoe JournalSpitter = new JournalFoe(JournalFigure.Spore, "Плевун",
            "Целится перед плевком.\nРывок отбивает спору.", "Принимает возвраты\nлично.");
        static readonly JournalFoe JournalBrute = new JournalFoe(JournalFigure.Brute, "Громила",
            "Бьёт по земле. Волна\nдостаёт и в подкате.", "Так он просит пол тише.");
        static readonly JournalFoe JournalGuard = new JournalFoe(JournalFigure.Guard, "Плесневый караул",
            "Охраняет грузовые пути.\nОпасен вблизи.", "Пропуск требует у людей.\nУ спор не спрашивает.");
        static readonly JournalFoe JournalHood = new JournalFoe(JournalFigure.Hood, "Дворовый в капюшоне",
            "Держится поодаль\nи плюётся семечками.", "Шелуху считает\nличной подписью.");

        static readonly JournalChapter[] JournalChapters =
        {
            new JournalChapter("Мавзолей", "Мавзолей", "Москва · траурный зал",
                "Из траурного зала через галерею\nи котельную к выходу на площадь.", "hall",
                "Караул просит смену",
                "Ночью часовой услышал, как в котельной\nкто-то потребовал сменить караул.",
                "Смену прислали. К утру на обеих фуражках\nобнаружился одинаковый зелёный околыш.",
                new JournalFoe(JournalFigure.Officer, "Плесневый военный",
                    "Зовёт за собой. Под конец\nсам преграждает выход.", "Устав прочёл до раздела\n«Смена караула».")),
            new JournalChapter("Красная\nплощадь", "Красная площадь", "Москва · у газетного киоска",
                "От Кремлёвской стены через торговые\nряды к выставке проектов.", "gates",
                "Кипяток без сдачи",
                "У киоска очередь за кипятком. Один гражданин\nпростоял в ней трое суток и пустил ножку.",
                "Киоскёр просит приносить мелочь. Сдача\nв бумажных деньгах прорастает до обеда.",
                JournalInfected, JournalCourier, JournalSpitter, JournalBrute),
            new JournalChapter("Гриб будущего", "Гриб будущего", "Москва · выставка проектов",
                "Подземный переход выводит к стройке.\nЗа стройкой дорога на вокзал.", "future",
                "Макет вышел из сметы",
                "На выставке будущей Москвы макет подвала\nвырос на этаж за одну ночь.",
                "Автор проекта привёз линейку. К открытию\nвыставки пришлось везти лестницу.",
                new JournalFoe(JournalFigure.Brute,"Круговик","Бьёт по кругу. Перепрыгните\nрастущую полосу.","Привык работать\nв узком кругу."),
                new JournalFoe(JournalFigure.Brute,"Волновик","Волна стелется по земле.\nСледите за разметкой.","Волнуется за выполнение\nплана."), JournalSpitter, JournalCourier),
            new JournalChapter("Вокзал", "Московский вокзал", "Москва · товарный путь № 4",
                "Пассажирские рейсы отменены.\nИщите состав за цистернами.", "station",
                "Груз принят с корнями",
                "В ведомости на цистерны появилась графа\n«Самостоятельный рост груза».",
                "Начальник пути велел пломбировать, пока\nгруз ещё помещается в накладную.",
                JournalGuard, JournalCourier, new JournalFoe(JournalFigure.Brute,"Меточник","Запоминает место удара.\nУйдите с метки.","За точность отвечает\nстрого на бумаге."), JournalBrute),
            new JournalChapter("Крыша едет", "Крыша едет", "На ходу · крыша бронепоезда",
                "Путь идёт по крышам и сцепкам.\nЗа патрулём начинается броневагон.", "minitrain",
                "Крыша отходит по свистку",
                "На крыше состава нашли свежие шляпки.\nЖелезнодорожники приняли их за пассажиров.",
                "Одну шляпку сдуло вместе с кондуктором.\nБилет на неё всё равно пробили.",
                JournalCourier,
                new JournalFoe(JournalFigure.Engine, "Мини-поезд",
                    "Перегораживает крышу\nброневагона.", "Уменьшили состав.\nАппетит прежний."),
                new JournalFoe(JournalFigure.Guard, "Пулемётный расчёт",
                    "Даёт очереди вдоль крыши.\nМежду ними есть пауза.", "На крыше тише,\nесли лежать."),
                JournalGuard),
            new JournalChapter("Предъявите\nбилет", "Предъявите билет", "Бронепоезд · внутри состава",
                "Вагоны соединены узкими переходами.\nОсматривайте потолок над проходом.", "wagon",
                "Места над полкой",
                "Ревизор нашёл плесень на потолке вагона\nи выписал ей билет за верхнюю полку.",
                "Плесень спустилась предъявить билет.\nОстальные пассажиры предъявили двери.",
                new JournalFoe(JournalFigure.Ceiling, "Потолочный заражённый",
                    "Ползёт по потолку и падает\nперед подошедшим пассажиром.", "Занимает место над полкой.\nС полки сбрасывает вас."),
                new JournalFoe(JournalFigure.Infected, "Вагонный заражённый",
                    "Подходит по проходу.\nБьёт на близкой дистанции.", "В проходе уступает\nтолько двери.")),
            new JournalChapter("Достоинство", "Достоинство", "Петербург · площадь Восстания",
                "От площади к выдаче багажа.\nУ заслона держитесь за тележкой.", "vosstanie",
                "Камера хранения цветёт",
                "Чемодан без бирки распустился прямо\nу окна выдачи. Квитанцию он съел.",
                "Служащий поставил штамп на ближайший лист.\nК вечеру лист выпустил два новых.",
                new JournalFoe(JournalFigure.Infected, "Заражённые на площади",
                    "Сходятся с разных сторон.\nОпасны на короткой дистанции.", "Очередь к выдаче\nвыстроили вокруг вас."),
                new JournalFoe(JournalFigure.Inspector, "Инспектор у багажа",
                    "Гонит ветром от заслона.\nТележка укрывает от порыва.", "Ветер выдаёт без квитанции.")),
            new JournalChapter("Атака\nмертвецов", "Атака мертвецов", "Петербург · Новая Голландия",
                "За аркой стоят неподвижные ряды.\nОт строя дорога ведёт к воротам.", "holland",
                "Халаты встали на учёт",
                "В Новой Голландии переписчик внёс в табель\nнеподвижный строй в белых халатах.",
                "После тумана строй сдвинулся на квартал.\nПереписчик дописал «явка полная».",
                new JournalFoe(JournalFigure.Infected, "Заражённый у арки",
                    "Преграждает подход к арке.\nУдар отбрасывает его.", "Принимает любой сквозняк\nза приказ отступить."),
                new JournalFoe(JournalFigure.Whitecoat, "Белый ходок",
                    "Замирает в строю.\nОживает после облака газа.", "Явился на перекличку\nвместе с халатом.")),
            new JournalChapter("Русы и ящеры", "Русы, ящеры, пельмени", "Петербург · Дворцовая площадь",
                "Через площадь к Зимнему дворцу.\nВыход под аркой Главного штаба.", "north",
                "Пельмени идут на площадь",
                "Лавочник обнаружил, что в муке на прилавке\nостались следы маленьких ног.",
                "Вывеску «Горячие пельмени» сняли.\nНовая обещает «Пельмени в розыске».",
                new JournalFoe(JournalFigure.Dumpling, "Пельмень",
                    "Передвигается скачками.\nКрупные прыгают выше.", "Сам всплывает.\nДаже насухо."),
                new JournalFoe(JournalFigure.Lizard, "Ящер",
                    "Подходит медленно,\nзатем резко ускоряется.", "Подошву портит\nдаже без сапог."),
                new JournalFoe(JournalFigure.King, "Ящероголовый",
                    "Удар хвоста гонит волну.\nСверху летят пельмени.", "У него обед подают\nсразу на всю площадь."),
                JournalInfected),
            new JournalChapter("Прибавочная\nстоимость", "Прибавочная\nстоимость есть?", "Мурино · дворы и рудник",
                "Дворы ведут к руднику. Дальше\nпонадобится ключ от прохода.", "depths",
                "Приработок с шелухой",
                "Дворовый промысел объявил новый сбор.\nС каждого подъезда требуют по кульку семечек.",
                "Сборщики вернули жильцам шелуху\nи записали разницу в прибавочную стоимость.",
                JournalHood,
                new JournalFoe(JournalFigure.Chief, "Гопник",
                    "Выпускает крупную семечку,\nза ней летит целый веер.", "Ключ носит при себе.\nШелуха выдаёт должность.")),
            new JournalChapter("Светлое\nбудущее", "Вперёд,\nв светлое будущее!", "Дорога к карьеру",
                "На дороге камни и колесницы.\nРазгон пригодится перед сближением.", "depths",
                "Колесо вне тарифа",
                "Извозчик уверяет, что зелёный налёт\nна ободе снижает трение о дорогу.",
                "Упряжь проверили. В гору телега шла сама.\nВозница бежал следом и требовал доплату.",
                new JournalFoe(JournalFigure.Hood, "Засада на дороге",
                    "Капюшоны стоят на пути.\nПри сближении помогают таран и прыжок.", "Ждут плату за проезд\nпрямо под колесом."),
                new JournalFoe(JournalFigure.Medusa, "Медуза-Горгона",
                    "Держится впереди колесницы\nи бросает снаряды по дуге.", "Встречный разъезд\nсчитает оскорблением.")),
            new JournalChapter("Окно Овертона", "Окно Овертона", "Карьер · нижний уступ",
                "Спуск вдоль выработки.\nИз глубины доносится гул.", "depths",
                "Эхо требует табель",
                "С нижнего уступа сообщили о посторонних\nшагах. Слышны только после своих.",
                "Наряд на вторую смену оставили у входа.\nУтром на листе проступил зелёный отпечаток.",
                new JournalFoe(JournalFigure.Echo, "Карьерное эхо",
                    "Движение повторяется\nс небольшой задержкой.", "В табеле пока числится\nодна пара сапог."))
        };

        internal void Journal(SliceGame g, int tab, int page, int reached, int news, GameSession session=null)
        {
            page = Math.Max(1, Math.Min(JournalChapters.Length, page));
            reached = Math.Max(1, Math.Min(JournalChapters.Length, reached));
            var chapter = JournalChapters[page - 1];

            Box(0, 0, 1280, 720, JournalInk);
            Box(14, 14, 1252, 692, JournalRule);
            Box(19, 19, 1242, 682, JournalPaper);
            Box(29, 29, 1222, 662, JournalPale);
            Box(36, 36, 1208, 648, JournalPaper);
            Box(52, 39, 1176, 48, JournalInk, "ПУТЕВОЙ ЖУРНАЛ", 34, JournalPale);

            JournalButton(52, 98, 229, 44, "Карта путешествия", "journalMap", tab == 0);
            JournalButton(294, 98, 229, 44, "Бестиарий", "journalFoes", tab == 1);
            JournalButton(536, 98, 229, 44, "Подшивка газет", "journalNews", tab == 2);
            JournalButton(778, 98, 220, 44, "Задания", "journalOrders", false);
            Box(1011, 98, 217, 44, JournalInk, "Вернуться в игру", 19, JournalPale, "closeJournal");
            Box(52, 154, 1176, 2, JournalRule);
            Box(52, 617, 1176, 2, JournalRule);

            JournalButton(1000,41,220,44,"Оружие и приёмы","journalGuide",tab==4);
            switch (tab)
            {
                case 4:
                    GuidePage(session);
                    JournalFolios(page,reached,news,false);
                    break;
                case 1:
                    JournalBestiary(chapter, page, reached);
                    JournalFolios(page, reached, news, false);
                    break;
                case 2:
                    JournalNewspaper(chapter, page, news, g);
                    JournalFolios(page, reached, news, true);
                    break;
                default:
                    JournalMap(chapter, page, reached, g.Chapter);
                    break;
            }
        }

        void JournalButton(int x, int y, int w, int h, string label, string key, bool selected, bool available = true)
        {
            Box(x, y, w, h, selected ? JournalRed : available ? JournalGreen : JournalClosed,
                label, 19, selected || available ? JournalPale : JournalMuted, key);
        }

        static bool JournalHasIssue(int news, int chapter) => (news & (1 << (chapter - 1))) != 0;

        void JournalFolios(int page, int reached, int news, bool archive)
        {
            for (int chapter = 1; chapter <= JournalChapters.Length; chapter++)
            {
                bool available = archive ? JournalHasIssue(news, chapter) : chapter <= reached;
                JournalButton(52 + (chapter - 1) * 99, 635, 87, 43, JournalNumbers[chapter - 1],
                    "folio" + chapter, chapter == page, available);
            }
        }

        static int JournalMapX(int index)
        {
            int column = index % 3;
            return 52 + (index / 3 % 2 == 0 ? column : 2 - column) * 244;
        }

        void JournalMap(JournalChapter chapter, int page, int reached, int current)
        {
            const int nodeWidth = 218, nodeHeight = 76;
            for (int i = 0; i < JournalChapters.Length - 1; i++)
            {
                int x = JournalMapX(i), nextX = JournalMapX(i + 1);
                int y = 191 + i / 3 * 98;
                string color = i + 2 <= reached ? JournalRed : JournalRule;
                if (x == nextX)
                    Box(x + 106, y + nodeHeight, 6, 98 - nodeHeight, color);
                else
                    Box(Math.Min(x, nextX) + nodeWidth, y + 35, 244 - nodeWidth, 6, color);
            }

            for (int i = 0; i < JournalChapters.Length; i++)
            {
                int number = i + 1, x = JournalMapX(i), y = 191 + i / 3 * 98;
                bool open = number <= reached, here = number == current, selected = number == page;
                string edge = selected ? JournalRed : here ? JournalGreen : JournalRule;
                Box(x, y, nodeWidth, nodeHeight, edge, key: "folio" + number);
                Box(x + 3, y + 3, nodeWidth - 6, nodeHeight - 6, open ? JournalPale : JournalClosed);
                Box(x + 10, y + 12, 47, 52, selected ? JournalRed : open || here ? JournalGreen : JournalClosed,
                    JournalNumbers[i], 20, selected || open || here ? JournalPale : JournalMuted);
                string label = open ? JournalChapters[i].ShortName : "Закрыта";
                Box(x + 62, y + (here ? 7 : 12), 149, here ? 36 : 52, null, label, 16, JournalInk);
                if (here)
                    Box(x + 62, y + 45, 149, 23, JournalGreen, "ВЫ ЗДЕСЬ", 14, JournalPale);
            }

            Box(777, 180, 2, 395, JournalRule);
            Box(799, 181, 429, 397, JournalRule);
            Box(802, 184, 423, 391, JournalPale);
            if (page <= reached)
            {
                Box(813, 190, 401, 59, null, chapter.Title, 27, JournalInk);
                JournalLandscape(chapter, page, 818, 254, 391, 208);
                Box(813, 468, 401, 34, null, chapter.Place, 19, JournalRed);
                Box(819, 511, 389, 54, null, chapter.Route, 18, JournalInk);
            }
            else
            {
                Box(813, 270, 401, 86, null, JournalNumbers[page - 1], 60, JournalRule);
                Box(813, 363, 401, 41, null, "Глава ещё закрыта", 27, JournalInk);
                Box(819, 413, 389, 56, null, "Путевая запись появится,\nкогда вы доберётесь сюда.", 20, JournalMuted);
            }

            Box(52, 635, 205, 43, JournalGreen, "Открыто " + reached + " из 12", 19, JournalPale);
            Box(274, 635, 160, 43, JournalRed, "Выбранная глава", 18, JournalPale);
            Box(451, 635, 160, 43, JournalClosed, "Закрытая глава", 18, JournalInk);
        }

        void JournalLandscape(JournalChapter chapter, int page, int x, int y, int w, int h)
        {
            Box(x, y, w, h, JournalInk);
            float cx = x + w / 2f, foot = y + h - 4;
            if (page == 5)
            {
                Box(x + 4, y + 4, w - 8, h - 8, "D7CCAA");
                Art(chapter.Scene, cx, foot - 8, h - 24, width: (h - 24) * 1.6125f);
            }
            else if (page >= 9)
            {
                int top = page == 9 ? 1 : page == 10 ? 1 : page == 11 ? 514 : 1017;
                int bottom = page == 9 ? 511 : page == 10 ? 507 : page == 11 ? 1009 : 1534;
                Art(chapter.Scene, cx, foot, h - 8, 1, top, 1023, bottom, width: w - 8);
            }
            else
                Art(chapter.Scene, cx, foot, h - 8, width: w - 8);
        }

        void JournalBestiary(JournalChapter chapter, int page, int reached)
        {
            string title = page <= reached ? chapter.Place : "Глава ещё закрыта";
            Box(52, 165, 1176, 37, JournalGreen, JournalNumbers[page - 1] + "   /   " + title, 23, JournalPale);
            if (page > reached)
            {
                Box(271, 309, 738, 95, JournalPale, "Полевые записи появятся\nпосле открытия главы.", 27, JournalMuted);
                return;
            }

            const int gap = 16;
            int count = chapter.Foes.Length;
            int width = Math.Min(520, (1176 - (count - 1) * gap) / count);
            int first = (1280 - count * width - (count - 1) * gap) / 2;
            for (int i = 0; i < count; i++)
            {
                var foe = chapter.Foes[i];
                int x = first + i * (width + gap);
                float center = x + width / 2f;
                Box(x, 213, width, 389, JournalRule);
                Box(x + 3, 216, width - 6, 383, JournalPale);
                Box(x + 14, 227, width - 28, 207, "D7CCAA");
                for (int line = 0; line < 11; line++)
                    Box(x + 21, 233 + line * 18, width - 42, 1, "C4B488");
                Box(x + 14, 432, width - 28, 2, JournalRule);
                JournalPortrait(foe.Figure, center, 426);
                int insignia=foe.Name switch{"Круговик"=>1,"Волновик"=>2,"Меточник"=>3,_=>0};
                if(insignia>0)PortraitSeal(insignia,x+45,259);
                Box(x + 14, 441, width - 28, 39, null, foe.Name, count == 4 ? 21 : 23, JournalInk);
                Box(x + 24, 484, width - 48, 2, JournalRule);
                Box(x + 14, 493, width - 28, 48, null, foe.Trait, count == 4 ? 17 : 19, JournalInk);
                Box(x + 14, 548, width - 28, 43, null, foe.Remark, 17, JournalRed);
            }
        }

        void JournalPortrait(JournalFigure figure, float x, float foot)
        {
            const float height = 184;
            switch (figure)
            {
                case JournalFigure.Officer: Art("officer", x, foot, height, 1518, 83, 2081, 708); break;
                case JournalFigure.Infected: Cell(0, 0, x, foot, height, false); break;
                case JournalFigure.Courier: Art("courier", x, foot, height, 0, 512, 512, 1024); break;
                case JournalFigure.Spore: Art("foes", x, foot - 14, 146, 700, 124, 837, 259); break;
                case JournalFigure.Brute:
                    EnemyFrame(new SliceGame.Foe(0, SliceGame.Foe.Brute) { Rise = 612 - foot }, x, false, height);
                    break;
                case JournalFigure.Guard: Cell(5, 0, x, foot, height, false); break;
                case JournalFigure.Engine: Art("minitrain", x, foot - 13, 144, width: 232); break;
                case JournalFigure.Ceiling:
                    Cell(0, 0, x, foot, height, false);
                    var mark = marks[marks.Count - 1];
                    mark.x += mark.w;
                    mark.y += mark.h;
                    mark.angle = 180;
                    break;
                case JournalFigure.Inspector: Art("inspector", x, foot, height, width: height * 2 / 3); break;
                case JournalFigure.Whitecoat: Art("whitecoat", x, foot, height, width: height * 2 / 3); break;
                case JournalFigure.Dumpling: NorthActor(0, x, foot - 14, 150); break;
                case JournalFigure.Lizard: NorthActor(1, x, foot, height); break;
                case JournalFigure.King: NorthActor(2, x, foot, height); break;
                case JournalFigure.Hood: NorthActor(3, x, foot, height); break;
                case JournalFigure.Chief: NorthActor(4, x, foot, height); break;
                case JournalFigure.Medusa: NorthActor(5, x, foot, height); break;
                case JournalFigure.Echo: Art("depths", x, foot - 16, 150, 1, 1017, 1023, 1534, width: 296); break;
            }
        }

        void JournalNewspaper(JournalChapter chapter, int page, int news, SliceGame g)
        {
            int route=g.SquareRoute;
            bool collected = JournalHasIssue(news, page);
            Box(52, 169, 1176, 433, JournalRule);
            Box(56, 173, 1168, 425, JournalPale);
            Box(72, 179, 1136, 57, null, "ВЧЕРАШНЯЯ ГАЗЕТА", 39, JournalInk);
            Box(72, 239, 1136, 3, JournalInk);
            Box(72, 246, 1136, 1, JournalRule);
            if(collected&&g.GreenDoses>0)
                Box(92,548,1096,42,null,$"САНБЮЛЛЕТЕНЬ     Зелёный самогон     Доз выпито — {g.GreenDoses}     Плесень — {(int)(100*g.Infection)} %",20,JournalRed);

            if (!collected)
            {
                Box(453, 278, 374, 35, JournalClosed, "Выпуск " + JournalNumbers[page - 1], 21, JournalInk);
                Box(263, 350, 754, 60, null, "Выпуск ещё не найден", 34, JournalRed);
                Box(263, 422, 754, 46, null, "Найдите газету на улице, чтобы добавить её в подшивку.", 22, JournalMuted);
                return;
            }

            JournalLandscape(chapter, page, 76, 295, 350, 188);
            Box(76, 491, 350, 50, null, chapter.Place, 18, JournalMuted);
            Box(450, 271, 2, 289, JournalRule);
            Box(476, 266, 712, 35, JournalClosed, "Выпуск " + JournalNumbers[page - 1] + "   /   1928", 19, JournalInk);
            if(page==2&&route>0){
                bool metro=route>=2;
                Box(476, 308, 712, 70, null, metro?"На площади открыта вторая линия метро":"Под землёй происшествий не было",29,JournalRed);
                Box(492, 382, 680, 2, JournalRule);
                Box(476, 396, 712, 65, null,route==3?"Ленточку перерезать не успели.\nПервый пассажир провалился с настилом.":
                    metro?"Первый поезд пока не назначен.\nПассажиры добираются двойным прыжком.":"Начальник коллектора доложил, что по его\nданным герой всё ещё идёт по площади.",23,JournalInk);
                Box(476, 476, 712, 65, null,metro?"На насосной можно перейти в водосброс.\nЗа паром на верхнем ярусе — запас здоровья.":"У киоска есть люк. Из обеих шахт\nможно выбраться двойным прыжком.",21,JournalMuted);
                return;
            }
            Box(476, 312, 712, 62, null, chapter.Headline, 36, JournalRed);
            Box(492, 382, 680, 2, JournalRule);
            Box(476, 396, 712, 65, null, chapter.Lead, 23, JournalInk);
            Box(476, 476, 712, 65, null, page==3&&g!=null&&g.GreenDoses>0?
                "Поправка редакции. Принято доз — "+g.GreenDoses+".\n"+(g.GreenDoses>=3?
                "Корреспондент тоже позеленел. Печатать разрешили.":"Зелёный цвет признан признаком здоровья."):chapter.Note, 23, JournalInk);
        }
    }
}
