using System;

namespace Kommunisty.Games1
{
    public sealed partial class SliceStage
    {
        void StationShutter(float width){
            if(width<=0)return;
            Box(0,0,width,622,"110E0C");
            Box(1280-width,0,width,622,"110E0C");
            Box(width-4,94,4,528,Brass);
            Box(1280-width,94,4,528,Brass);
        }

        void LineStory(SliceGame g){
            float t=g.Time;
            int beat=g.Beat;
            string label=LinePlace(g);
            if(g.Flow.Done){
                Box(0,0,1280,622,"1D211CA8");
                Box(321,207,638,176,Black);
                Box(321,207,638,5,Gold);
                Box(336,231,608,74,null,"Глава VIII пройдена",41);
                Box(336,311,608,45,null,"Впереди — Дворцовая площадь",24,Gold);
                Button(430,420,"Enter    /    Вернуться в Мавзолей","restart");
                return;
            }
            Head(326,386);
            switch(g.Id){
                case "06.01":
                    if(beat==0){
                        float fall=Unit(t/.86f);
                        float opening=1-Unit(t/.92f);
                        Cutout(405,76,470,82,"1B1811",0,17,118,0,381,12,470,42,397,82,74,68);
                        for(int i=0;i<6;i++){
                            float x=452+i*65;
                            Stroke(x,114,x+37,93+i%3*8,4,i%2==0?Gold:Cream);
                            if(fall<1)Stroke(x,114+t*(120+i*39),x+14,105+t*(120+i*39),4,Brass);
                        }
                        Pose(644-400*fall,0);marks[marks.Count-1].y-=600*(1-fall*fall);
                        Art("maxim",458,597,121,450,162,1530,708,width:239);
                        Wheels(482,571,t*6,1,16);
                        if(opening>0f){
                            Box(0,0,430*opening,622,Ink);
                            Box(1280-430*opening,0,430*opening,622,Ink);
                        }
                    }else{
                        Porter(320,612,t,1);
                        Cell(0,(int)(t*8)%4,1120-84*t,612,205,false);
                        Cell(1,(int)(t*8)%4,1000-121*t,279,185,true);
                        var m=marks[marks.Count-1];m.x+=m.w;m.y+=m.h;m.angle=180;
                        label="ПОЛУЧЕНО    /    МАКСИМ    •    ЛКМ ИЛИ F";
                    }
                    break;
                case "06.02":case "06.03":
                    Box(0,70,1280,305,"382B27AB");
                    int muralStart=marks.Count;
                    CarriagePrint(0);
                    for(int i=muralStart;i<marks.Count;i++)marks[i].fixedSize=true;
                    if(g.Id=="06.02")Box(114,383,490,40,Cream,"ЗАТО У НАШЕГО ЛЕНИНА ОГРОМНЫЙ ЧЛЕН",19,Black);
                    Art("poses",827,572,172,44,15,432,499,true);
                    marks[marks.Count-1].artTint="ABD4CF";
                    Porter(g.Id=="06.02"?258+Unit(t/3)*266:524,612,t,1);
                    Head(529,384);
                    if(g.Id=="06.03")Talk("ЛЕНИН","Это уже не портрет. Это симулякр какой-то, мазафака.");
                    break;
                case "06.04":case "06.05":case "06.06":
                    bool gust=g.Id=="06.06"&&beat==2;
                    Inspector(922+(g.Id=="06.04"?450*(1-Unit(t/1.26f)):0),305);
                    if(gust){
                        WindLines(829,314,-1,t);
                        Mosaic(g,326-550*Unit((t-1)/.61f),612,false);
                        if(t>1.55f)Box(0,0,1280,622,Black);
                    }else Porter(326,612,t,1);
                    if(g.Id=="06.05")Talk("КОНТРОЛЁР","Вы не купили билет.");
                    if(g.Id=="06.06"&&beat==0)Talk("ЛЕНИН","Я этот поезд взял.");
                    if(g.Id=="06.06"&&beat==1)Talk("КОНТРОЛЁР","А билет?");
                    break;
                case "06.07":case "06.08":
                    Box(0,0,1280,622,"090909");
                    if(g.Id=="06.08")Talk("КОНТРОЛЁР","Одежда конфискована.");
                    label="";break;
                case "06.09":
                    Art("vosstanie",640,622,622,width:1280);
                    LuggageCart(1270-428*t,t*6);
                    float shutter=346+294*Unit((t-2.1f)/.8f);
                    StationShutter(shutter);
                    Box(0,0,1280,94,"110E0C");
                    label="САНКТ-ПЕТЕРБУРГ    /    МОСКОВСКИЙ ВОКЗАЛ";break;
                case "07.01":case "07.02":case "07.03":
                    Mosaic(g,314,612,g.Id=="07.03"&&t>.76f);
                    if(g.Id=="07.01"){
                        StationShutter(640*(1-Unit(t/.92f)));
                        label="ПЛОЩАДЬ ВОССТАНИЯ";
                    }
                    if(g.Id=="07.02")Talk("ЛЕНИН","И что теперь делать? Опа, у меня остались только эти таблетки.");
                    if(g.Id=="07.03")label="ВПЛОТНУЮ К ВРАГУ    /    ЛКМ ИЛИ F";
                    break;
                case "07.04":
                    for(int i=0;i<11;i++)Box(402+(i*207)%505+(i%2==0?1:-1)*t*81,380+i*15,115,60,"FFF6D980");
                    Mosaic(g,639,612-7*Math.Abs((float)Math.Sin(t*8)),true);
                    string[] beats={"ВЕРНУТЬ","СВОЁ","ЛЮБОЙ","ЦЕНОЙ"};
                    for(int i=0;i<4;i++)if(t>=i*.72f)Box(152+244*i,173,237,80,i==3?Red:Black,beats[i],34);
                    break;
                case "07.05":
                    Mosaic(g,314,612,true);
                    Talk("ЛЕНИН","Мне нужны мои шмотки и пукалки.");break;
                case "07.06":case "07.07":
                    LuggageCart(663,0);
                    Inspector(991);
                    Mosaic(g,314,612,true);
                    if(g.Id=="07.06")StoryLine("07.06",0);
                    else Talk("ЛЕНИН","Я овладею тобой.");
                    label="ВЫДАЧА БАГАЖА";break;
                case "07.08":
                    Pose(326,0);Inspector(814,282);
                    if(beat==0){
                        LuggageCart(580,0);
                        float half=636*(1-Unit(t/1.16f));
                        Box(0,0,half,622,Black);Box(1280-half,0,half,622,Black);
                        label="БАГАЖ ВОЗВРАЩЁН";
                        Talk("БОРТПРОВОДНИЦА","Ваш багаж, гражданин.");
                    }else{
                        if(t<.85f)Talk("ЛЕНИН","А моральный ущерб?");
                        else Talk("БОРТПРОВОДНИЦА","Не был задекларирован.");
                        label="АРСЕНАЛ ВОЗВРАЩЁН";
                    }
                    break;
                case "08.01":
                    Pose(244,0);
                    if(beat==0){
                        Box(30,146,449,57,Red,"ОБХОД ЧЕРЕЗ НОВУЮ ГОЛЛАНДИЮ    →",20);

                    }else{
                        for(int i=0;i<3;i++)Cell(i%2,0,840+115*i,612,205,false);
                        Talk("ЛЕНИН","Освободите проход!");
                        label="ЛКМ ИЛИ F    /    ОСВОБОДИТЕ ПРОХОД";
                    }
                    break;
                case "08.02":case "08.03":
                    Pose(306,0);
                    Art("bellows",440,612-Unit(t/1.12f)*61,112,width:121);
                    for(int i=0;i<3;i++)Cell(5,0,791+149*i,612,207,false);
                    label=g.Id=="08.02"?"ПОЛУЧЕНО    /    ГАЗОМЁТ":"ЕЩЁ ОДНА ШЕРЕНГА    /    E    СМЕНА СНАРЯЖЕНИЯ";
                    break;
                case "08.04":
                    float fallTime=Unit((t-1.92f)/.62f);
                    Box(636,226,16,137,"934638");Box(630,219,28,12,Black);
                    Stroke(644,221,644,192,6,Black);Stroke(629,190,644,210,6,Black);
                    Pose(326,3);
                    if(t>1&&t<1.92f)Stroke(818,453,790,387,19,Cream);
                    Art("whitecoat",835+61*fallTime,614,239-183*fallTime,width:159+72*fallTime);
                    label="К ДВОРЦОВОЙ ПЛОЩАДИ";break;
            }
            Box(27,640,867,56,null,label,20,Gold);
        }
    }
}
