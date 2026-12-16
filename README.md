# Коммунисты против… Плесени — Unity

## Продолжить дома · 16 декабря 2026

Ветка `master`. В ней 12 глав, 103 сюжетные сцены с развилкой сна, задания и режим «Реванш». [Управление и проверка игры](Games1/README.md).

1. Если репозиторий уже есть, проверьте `git status` в его корне. Сохраните местные изменения, затем в ветке `master` выполните `git pull --ff-only origin master`. Для новой копии выполните `git clone https://github.com/SergeyTyurikoff/CommunistsVsMold.git`.
2. В Unity Hub добавьте существующий проект из [вложенной папки CommunistsVsMold](CommunistsVsMold), где рядом лежат `Assets`, `Packages` и `ProjectSettings`. Редактор **6000.4.4f1**. Для первого импорта понадобятся доступ к пакетам и Git, поскольку Unity MCP подключён из GitHub.
3. Откройте **Tools → Игры1 → Открыть главы 01–12** и нажмите **Play**. В файле [Games1_01_02.unity](CommunistsVsMold/Assets/Games1/Games1_01_02.unity) запускается вся кампания. Для Windows выберите профиль **Games1 Windows x64**. В нём только сцена игры. Глобальный список с Sandbox менять не нужно. [Сборка и проверка Windows](Games1/README.md#windows-x64).
4. Актуальные исходники и ресурсы лежат в [Assets/Games1](CommunistsVsMold/Assets/Games1). Папка `Games1/Unity` относится к ранней передаче. Оригинал раскадровки остаётся в Яндексе, в проекте есть [данные игры](CommunistsVsMold/Assets/Games1/Resources/Games1Campaign.json). Прогресс и рекорды хранятся на устройстве. Подключение Codex к Unity MCP настраивается на каждом компьютере отдельно.

## Итерации 6–9

[Итоги проверки и управление](Games1/README.md#tempo). Для быстрого старта выберите в меню главу IV и двигайтесь вправо. Для проверки перехода от обучения к первой волне начните с главы II.


| № | Цель | Как проверяем |
|---|---|---|
| 6 | Отдельный профиль Windows и первая сборка на домашнем ПК | Из готового приложения открывается меню. После перезапуска работает «Продолжить». Проверяем клавиатуру, мышь, геймпад, звук и возврат из реванша. |
| 7 | Баланс глав и заданий | Проходим все 12 заданий в игре. Проверяем, где кончается лечение, где теряется цель и какие условия трудно понять. Сверяем темп пяти боёв на трёх сложностях. |
| 8 | Постановка ключевых сцен и графика | Дорабатываем Мавзолей, крышу поезда, выход Шаурмы и карьер. Проверяем паузы перед шутками, читаемость силуэтов и реплик. |
| 9 | Проверка перед внешней демонстрацией | Проверяем производительность, сохранения старых версий, права на материалы и требования площадки. [Запасной постер](Games1/Art/Cover-Fist-Alternate.png) хранится отдельно от игры. |

---

## Архив · первоначальный план переноса

Далее сохранены ранние заметки. Для работы с готовой игрой используйте инструкцию выше.

> ⚠️ **Путь только ASCII, без пробелов и спецсимволов.** Поэтому проект живёт здесь
> (`C:\prog\kommunisty-unity`), а НЕ внутри кириллической папки игры. Unity ломается
> на путях с кириллицей/«...»/пробелами (именно из-за этого первая попытка в
> `…Коммунисты против... Плесени - Unity` не достроилась).

HTML5-прототип (референс поведения и баланса) лежит отдельно:
`C:\prog\brainiac\99_Программы\Игры\Коммунисты против... Плесени\Коммунисты против... Плесени - Игра`.

---

## Что уже лежит здесь

```
Docs/
  PORT_SPEC.md        ← ГЛАВНЫЙ чертёж: механики, формулы, числа, порядок переноса
  balance.csv         ← числа баланса → ScriptableObject
  ASSETS_PROMPTS.md   ← список ассетов и промты
  REGEN_SPRITES.md    ← заметка по перегенерации спрайтов
_ImportArt/Sprites/   ← готовые PNG (characters/bosses/weapons/objects/projectiles)
.gitignore            ← Unity-стандарт
README.md             ← этот файл
```

После создания проекта перетащи спрайты из `_ImportArt/Sprites/` в `Assets/Art/Sprites/`.

---

## Как создать проект (актуальная версия Unity 6)

1. **Unity Hub → Installs** — убедись, что стоит **6000.4.4f1** (LTS) с модулем
   **Windows Build Support (IL2CPP)**. Если нет — Install Editor.
2. **Projects → New project** (синяя кнопка справа).
3. Шаблон слева — **2D** («2D (Built-In Render Pipeline)»; для 2D-света позже можно URP).
4. Справа:
   - **Project name:** `CommunistsVsMold`
   - **Location:** `C:\prog\kommunisty-unity`
   - Editor version: **6000.4.4f1**.
   - Unity создаст `C:\prog\kommunisty-unity\CommunistsVsMold\` — это и откроется.
5. **Create project**.

> Если Hub ругается, что папка занята — целевой подпапки `CommunistsVsMold` быть не
> должно; `Docs/_ImportArt/.gitignore` в корне не мешают (Unity делает свою подпапку).

### Импорт ассетов
- В окне **Project**: создать `Assets/Art/Sprites`, перетащить туда `_ImportArt/Sprites/*`.
- Выделить спрайты → **Inspector**: `Texture Type = Sprite (2D and UI)`,
  `Filter Mode = Point (no filter)`, `Compression = None` → **Apply**.
- Для чёткого пиксель-арта — пакет **2D Pixel Perfect** + **Pixel Perfect Camera**.

---

## Структура `Assets/` (рекомендуется)

```
Assets/
  Art/Sprites/{Characters,Bosses,Weapons,Objects,Projectiles}/
  Data/                ← ScriptableObjects: WeaponSO, EnemySO, AmmoSO, BiomeSO
  Prefabs/             ← Player, враги, пули, пикапы, портал, магазин
  Scenes/              ← Main (геймплей), Menu
  Scripts/{Core,Player,Enemies,Systems}/
```

Числа — из `Docs/balance.csv`; поведение/формулы и порядок работ — `Docs/PORT_SPEC.md` (§15).

---

## Git
```
git remote add origin <URL нового репозитория>
git push -u origin master
```
