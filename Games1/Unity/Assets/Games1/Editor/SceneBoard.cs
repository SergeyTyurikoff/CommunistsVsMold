using UnityEngine;

namespace Kommunisty.Games1.Tools
{
    // Static composition samples only. No scene objects or camera changes.
    internal static class SceneBoard
    {
        private static Texture2D Load(string name) =>
            Resources.Load<Texture2D>("Games1Art/" + name);

        public static void Draw(SceneData s)
        {
            string id = s.id;
            string bg = id.StartsWith("01.") ? "hall" :
                        id.StartsWith("02.") ? "square" :
                        id.StartsWith("05.") ? "rail" :
                        id == "06.01" ? "paper" :
                        id == "09.03" || id == "09.04" || id == "09.05" ? "arch" : null;
            if (bg == null) return;
            Rect r = GUILayoutUtility.GetAspectRect(16f / 9f, GUILayout.MaxHeight(340));
            if (Event.current.type != EventType.Repaint) return;
            GUI.BeginGroup(r);
            try {
                Rect frame = new Rect(0,0,r.width,r.height);
                Texture2D back = bg == "paper" ? null : Load(bg);
                if (back) GUI.DrawTexture(frame, back, ScaleMode.ScaleAndCrop);
                else UnityEditor.EditorGUI.DrawRect(frame, new Color(.86f,.80f,.68f));
                if (id=="01.04" || id=="01.11") {
                    UnityEditor.EditorGUI.DrawRect(frame,Color.black);
                    GUI.Label(frame, id=="01.04" ? "Вы выиграли. Можете скачать другую игру" : "Коммунисты против… Плесени",
                        new GUIStyle(GUI.skin.label){ alignment=TextAnchor.MiddleCenter, normal={textColor=Color.white}, wordWrap=true });
                    return;
                }
                if (bg=="paper") {
                    DrawFigure("maxim",.5f,.91f,.8f,r);
                    return;
                }
                if (bg=="arch") {
                    if (id!="09.05") DrawFigure("shawarma",.74f,.79f,.69f,r);
                    UnityEditor.EditorGUI.DrawRect(new Rect(.50f*r.width,.78f*r.height,.47f*r.width,.18f*r.height),new Color(.31f,.18f,.11f));
                    DrawFigure("plate",.718f,.885f,.215f,r);
                }
                if (id=="02.09") DrawFigure("ibrahim",.76f,.86f,.23f,r);
                if (id=="01.01" || id=="01.02" || id=="01.03") return;
                Texture2D sheet=Load("poses");
                if (!sheet) return;
                int pose = bg=="hall" ? (id=="01.05"?0:2) : bg=="square" ?
                    (string.CompareOrdinal(id,"02.06")>=0 ? 1 : 2) : 0;
                float size = r.height*.39f;
                GUI.DrawTextureWithTexCoords(new Rect(.32f*r.width-size*.5f,.85f*r.height-size,size,size),
                    sheet,new Rect(pose/3f,.5f,1f/3f,.5f),true);
            }
            finally { GUI.EndGroup(); }
        }

        private static void DrawFigure(string key,float center,float baseline,float height,Rect parent)
        {
            Texture2D t=Load(key);
            if (!t) return;
            float h=parent.height*height;
            float w=h*t.width/t.height;
            GUI.DrawTexture(new Rect(parent.width*center-w*.5f,parent.height*baseline-h,w,h),t);
        }
    }
}
