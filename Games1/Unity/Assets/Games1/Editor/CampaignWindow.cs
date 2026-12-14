using UnityEngine;
using UnityEditor;
using System;
using System.Linq;
using Kommunisty.Games1;

namespace Kommunisty.Games1.Tools
{
    public sealed class CampaignWindow : EditorWindow
    {
        private CampaignFlow flow;
        private string[] choices;
        private Vector2 scroll;
        private string error;
        [MenuItem("Tools/Игры1/Раскадровка")]
        static void Open() { GetWindow<CampaignWindow>("Игры1").Load(); }
        private void OnEnable() => Load();
        private void Load()
        {
            flow=null;
            try {
                var file=Resources.Load<TextAsset>("Games1Campaign");
                if (!file) throw new Exception("Нет Resources/Games1Campaign.json");
                var data=JsonUtility.FromJson<CampaignData>(file.text);
                flow=new CampaignFlow(data);
                choices=data.scenes.Select(s=>s.id+"   "+s.chapter).ToArray();
                scroll=Vector2.zero;
            } catch(Exception e) { flow=null; error=e.Message; }
        }
        private void OnGUI()
        {
            if(GUILayout.Button("Прочитать JSON заново")) Load();
            if(flow==null){EditorGUILayout.HelpBox(error??"Нет данных",MessageType.Error);return;}
            var i=EditorGUILayout.Popup(flow.CheckpointIndex,choices);
            if(i!=flow.CheckpointIndex) { flow.RestoreCheckpoint(i);scroll=Vector2.zero; }
            using(new EditorGUILayout.HorizontalScope()) {
                if(GUILayout.Button("Сначала")){flow.Restart();scroll=Vector2.zero;}
                if(flow.NeedsIntroChoice) {
                    if(GUILayout.Button("Проснуться")) flow.ChooseIntro(true);
                    if(GUILayout.Button("Спать")) flow.ChooseIntro(false);
                } else if(!flow.IsFinished && GUILayout.Button("Дальше")){flow.Advance();scroll=Vector2.zero;}
            }
            var s=flow.CurrentScene;
            scroll=EditorGUILayout.BeginScrollView(scroll);
            GUILayout.Label(s.chapter, EditorStyles.wordWrappedLabel);
            SceneBoard.Draw(s);
            if(flow.Blackout) EditorGUILayout.HelpBox("Затемнение · Коммунисты против… Плесени",MessageType.Info);
            else if(flow.IsFinished) EditorGUILayout.HelpBox("Ветка сна · Выход в меню",MessageType.Info);
            var style=new GUIStyle(EditorStyles.wordWrappedLabel){fontSize=15};
            GUILayout.Label(s.text,style);
            EditorGUILayout.Space();
            EditorGUILayout.HelpBox(s.shot,MessageType.None);
            GUILayout.Label("События · "+string.Join(", ",s.events),EditorStyles.wordWrappedLabel);
            GUILayout.Label("Предметы · "+string.Join(", ",flow.Items),EditorStyles.wordWrappedLabel);
            GUILayout.Label("Умения · "+string.Join(", ",flow.Skills),EditorStyles.wordWrappedLabel);
            GUILayout.Label("Форма · "+flow.Form+(flow.ThirstActive?"   жажда":"")+(flow.ItemsConfiscated?"   конфискация":"")+(flow.InChariot?"   колесница":""),EditorStyles.wordWrappedLabel);
            GUILayout.Label("Ресурсы · "+string.Join(", ",s.assets),EditorStyles.wordWrappedLabel);
            EditorGUILayout.EndScrollView();
        }
    }
}
