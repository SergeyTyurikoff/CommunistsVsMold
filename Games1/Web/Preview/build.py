"""Build the quick local browser preview with the Unity gameplay sources."""
from pathlib import Path
import json
import shutil
import subprocess
import sys

here = Path(__file__).resolve().parent
web = here.parent
resources = web.parents[1] / "CommunistsVsMold/Assets/Games1/Resources"
out = Path(sys.argv[1]).resolve()
out.mkdir(parents=True, exist_ok=True)
subprocess.run(["dotnet", "publish", str(here / "Games1Browser.csproj"),
                "-c", "Release", "-o", str(out)], check=True)
site = out / "wwwroot"
shutil.copyfile(web.parent / "Docs/Audio-64.md", site / "shots.txt")
art = site / "art"
art.mkdir(exist_ok=True)
for cue in (file.name for mask in ("*.wav","g1_metal_*.ogg","g1_rock.mp3") for file in resources.glob(mask)):
    shutil.copyfile(resources / cue,art / cue)
names = ["iskria"]
shutil.copyfile(resources / "Games1Art" / "iskria.jpg", art / "iskria.jpg")
for image in sorted((resources / "Games1Art").glob("*.png")):
    shutil.copyfile(image, art / image.name)
    names.append(image.stem)
shutil.copyfile(resources / "Games1Campaign.json", site / "campaign.json")
for file in ["OFL.txt", "PT_Sans-Web-Bold.ttf"]:
    shutil.copyfile(web / file, site / file)
shutil.copyfile(here / "game.js", site / "game.js")
page = (web / "player.html").read_text("utf-8-sig").split("<script src=")[0]
page = page.replace("<head>", '<head><base href="/">').replace("</style>", """
@font-face{font-family:PT;src:url(PT_Sans-Web-Bold.ttf) format("truetype");font-weight:700}
body,h1,button{font-family:PT,sans-serif}
body{font-weight:700}
#game{touch-action:none}
</style>""")
page=page.replace('<span><b>Esc</b> Пауза</span>','<span><b>X</b> Наскок</span><span><b>M</b> Журнал</span><span><b>V</b> Мутация</span><span><b>Esc</b> Пауза</span>')
page += '<a style="color:#caaf89;font-size:12px" target="_blank" href="shots.txt">Выстрелы · Vincent Sevedge · CC BY 3.0</a>'
page += '<script>const names=' + json.dumps(names) + '</script>\n'
page += '<script src="_framework/blazor.webassembly.js" autostart="false"></script>\n'
page += '<script src="game.js"></script></body></html>'
(site / "index.html").write_text(page, "utf8")
