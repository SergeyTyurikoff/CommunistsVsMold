# Игры1 в браузере · главы I–IV

Для продолжения на Windows нужны Unity 6000.4.4f1 с WebGL Build Support и Python 3. Из корня репозитория в PowerShell выполните команды ниже. Сценарий создаст отдельный проект по новому пути и соберёт только сцену Games1. При другом пути к Unity.exe добавьте параметр `-Unity`.

```powershell
git pull --ff-only
$work = "C:/prog/games1-web-" + (Get-Date -Format yyyyMMdd-HHmmss)
& ./Games1/Web/Build.ps1 -Work $work
python -m http.server 8080 --bind 127.0.0.1 --directory "$work/site"
```

Откройте [локальную игру](http://127.0.0.1:8080/) в современном настольном браузере с WebGL 2. Для публикации на статическом хостинге нужен только каталог `site` целиком, включая `.nojekyll`. В нём нет исходников Unity. Сценарий ничего не публикует.

В первой сборке встроенный шрифт Unity пропускал кириллицу. Повторную сборку с PT Sans остановили до проверки. Проверьте заголовок Мавзолея, выбор мышью, переход клавишей 4 на вокзал, управление и полноэкранный режим. При ручной сборке без Build.ps1 скопируйте PT_Sans-Web-Bold.ttf в Assets/Games1/Resources сборочной копии.

Оригинал [PT Sans Bold от ParaType](https://github.com/google/fonts/tree/97b86ff6f36da243cc5de16185f9e82eebec2970/ofl/ptsans) распространяется по [SIL Open Font License 1.1](OFL.txt). Лицензия копируется в каталог сайта.
