"""Экспорт рабочей раскадровки. Требуется python-docx. Исходный документ только читается."""
from pathlib import Path
from docx import Document
from collections import Counter
import json,re,sys,csv
base=Path(__file__).resolve().parents[1]
def config(file):
    return json.loads((base/'Checks'/file).read_text('utf-8-sig'))
def require(ok,where):
    if not ok: raise ValueError(where)
def export(src):
    plan=config('schedule.json')
    assets=config('assets.json')
    uses=config('scene-assets.json')
    tables=Document(src).tables
    require(len(tables)==12,'Ожидалось 12 таблиц')
    scenes=[]
    index={k:[] for k in assets}
    for n,t in enumerate(tables,1):
        for j,r in enumerate(t.rows[1:],1):
            k=f'{n:02}.{j:02}'
            require(len(r.cells)==4,k)
            shot=[q.text.strip() for q in r.cells[3].paragraphs if q.text.strip()]
            require(shot and shot[0]==k and k in uses and len(shot)>1,'Проверьте нумерацию '+k)
            if k in ['01.12','12.09']:continue
            text=r.cells[2].text.strip()
            require(text and '(заполнить)' not in text and text!='Нет эпизода',k+' нет решения')
            require(uses[k] and len(uses[k])==len(set(uses[k])),k+' ресурсы')
            for item in uses[k]:index[item].append(k)
            if k in plan['events']:
                require(shot[-1]==plan['labels'][k],k+' изменилось событие, сверьте schedule.json и CampaignFlow.cs')
                shot=shot[:-1]
            scenes.append(dict(id=k,chapter=f"{n:02} · "+plan['titles'][n-1],text=text,shot=' '.join(shot),events=plan['events'].get(k,[]),assets=uses[k]))
    require(len(scenes)==103 and all(index.values()),'Неполный набор сцен или лишние ресурсы')
    path=base/'Unity/Assets/Games1/Resources/Games1Campaign.json'
    path.write_text(json.dumps({'scenes':scenes},ensure_ascii=False,indent=2),encoding='utf-8')
    art={'plate_band':'plate.png','shawarma_boss':'shawarma.png','arch':'arch.png','lenin':'poses.png, rushshort.png, rushside.png, rushlong.png, action.png, sleep.png, hudfaces.png, hudimpact.png','mausoleum':'hall.png','red_square':'square.png','sunny_ochre_countryside':'rail.png','ibrahim_gorilla':'ibrahim.png','maxim_gun':'maxim.png','parabellum':'poses.png','mosin':'poses.png','obrez':'poses.png'}
    art.update({'officer':'officer.png','plague_officer':'officer.png','zombie':'squarecast.png','ostap_bender':'squarecast.png (временный силуэт)','press_kiosk':'squarecast.png','red_blue_choice':'props.png (бутерброд)','air_burst':'props.png','delorean':'props.png','boiling_water':'props.png'})
    groups={'music':'Звук','actor':'Персонажи','vehicle':'Транспорт','fx':'Эффекты','background':'Окружение','prop':'Предметы','shot':'Постановка','ui':'Интерфейс','weapon':'Оружие'}
    rows=[['Код','Тип','Название','Главы и локации','Сцены','Состояния','Пакет','Статус']]
    md=['# Реестр производства','',f'{len(index)} позиций. В одном пункте может быть несколько кадров, слоёв или звуков. Изображения со статусом «Проба» требуют сверки перед выпуском.','']
    for ty,group in groups.items():
        md+=['## '+group,'','| Ресурс | Главы | Сцены | Нужные состояния | Готовность |','|---|---|---|---|---|']
        for k,entry in sorted(assets.items(),key=lambda z:index[z[0]][0]):
            if entry['type']!=ty:continue
            ids=index[k]
            chapters=list(dict.fromkeys(int(z[:2]) for z in ids))
            full=', '.join(f"{n:02} "+plan['locations'][n-1] for n in chapters)
            packet=('А' if chapters[0]<=2 else 'Б' if chapters[0]<=5 else 'В' if chapters[0]<=9 else 'Г')+' · '+group
            state=entry['state'].replace('; ', ' · ')
            flag='Оригинал · Искрия-обложка.jpg' if k=='iskria_cover' else 'Проба · '+art[k] if k in art else 'Запланировано'
            if k=='shawarma_song':flag='Искрия · g1_rock.wav'
            rows.append([k,group,entry['name'],full,', '.join(ids),state,packet,flag])
            md.append('| '+' | '.join([entry['name']+' `'+k+'`',', '.join(map(str,chapters)),', '.join(ids),state,flag])+' |')
        md.append('')
    require(len(rows)==len(index)+1,'Неизвестный тип')
    (base/'Docs/Реестр.md').write_text('\n'.join(md),encoding='utf-8')
    with (base/'Docs/Реестр.csv').open('w',encoding='utf-8-sig',newline='') as f:
        csv.writer(f,delimiter=';',quoting=csv.QUOTE_ALL).writerows(rows)
    print(len(scenes),'scenes,',len(assets),'entries,',sum(map(len,index.values())),'references.',Counter(a['type'] for a in assets.values()))
if __name__=='__main__':
    export(Path(sys.argv[1]) if len(sys.argv)>1 else base.parent/'коммунисты-против-плесени-раскадровка-все-главы.docx')
