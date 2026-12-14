using System;
using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kommunisty.Games1
{
    [DisallowMultipleComponent]
    public sealed class SlicePlayer : MonoBehaviour
    {
        SliceGame game;
        GUIStyle style;
        readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
        void Awake(){
            var file=Resources.Load<TextAsset>("Games1Campaign");
            if(file==null)throw new InvalidOperationException("Не найден Games1Campaign.json");
            game=new SliceGame(JsonUtility.FromJson<CampaignData>(file.text));
        }
        void Update(){
            if(game==null)return;
            int axis=0;string key=null;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            if(k!=null){
                axis=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
                if(k.digit1Key.wasPressedThisFrame)key="wake";
                else if(k.digit2Key.wasPressedThisFrame)key="sleep";
                else if(k.enterKey.wasPressedThisFrame)key=game.Flow.Done?"restart":"next";
                else if(k.rKey.wasPressedThisFrame)key="retry";
                else if(k.spaceKey.wasPressedThisFrame)key="jump";
                else if(k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame)key="dash";
                else if(k.sKey.wasPressedThisFrame)key="slide";
                else if(k.fKey.wasPressedThisFrame)key="fire";
                else if(k.eKey.wasPressedThisFrame)key="secret";
                else if(k.qKey.wasPressedThisFrame)key="switch";
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            axis=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            if(Input.GetKeyDown(KeyCode.Alpha1))key="wake";
            else if(Input.GetKeyDown(KeyCode.Alpha2))key="sleep";
            else if(Input.GetKeyDown(KeyCode.Return))key=game.Flow.Done?"restart":"next";
            else if(Input.GetKeyDown(KeyCode.R))key="retry";
            else if(Input.GetKeyDown(KeyCode.Space))key="jump";
            else if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))key="dash";
            else if(Input.GetKeyDown(KeyCode.S))key="slide";
            else if(Input.GetKeyDown(KeyCode.F))key="fire";
            else if(Input.GetKeyDown(KeyCode.E))key="secret";
            else if(Input.GetKeyDown(KeyCode.Q))key="switch";
#endif
            if(key!=null)game.Input(key);
            game.Tick(Time.deltaTime,axis);
        }
        Color Tint(string value){
            if(!colors.TryGetValue(value,out var c)){
                ColorUtility.TryParseHtmlString("#"+value,out c); colors[value]=c;
            }
            return c;
        }
        void Draw(StageMark m,Rect dst){
            if(m.art!=null){
                if(!art.TryGetValue(m.art,out var texture)){
                    texture=Resources.Load<Texture2D>("Games1Art/"+m.art);
                    art[m.art]=texture;
                    if(!texture)Debug.LogError("Нет Games1Art/"+m.art);
                }
                if(!texture)return;
                // UVs refer to the unscaled sheet, even when Unity imports at 2048.
                float w=m.art switch{"officer"=>2172,"carry"=>1261,"poses"=>1536,"sleep"=>1536,_=>1254};
                float h=m.art switch{"officer"=>724,"carry"=>1247,"poses"=>1024,"sleep"=>1024,_=>1254};
                var uv=m.r==0?new Rect(0,0,1,1):
                    new Rect((m.flip?m.r:m.l)/w,1-m.b/h,(m.r-m.l)*(m.flip?-1:1)/w,(m.b-m.t)/h);
                GUI.DrawTextureWithTexCoords(dst,texture,uv,true);
                return;
            }
            if(m.paper!=null){
                GUI.color=Tint(m.paper);GUI.DrawTexture(dst,Texture2D.whiteTexture);GUI.color=Color.white;
            }
            if(!string.IsNullOrEmpty(m.text)){
                style.normal.textColor=Tint(m.ink);style.fontSize=m.size;
                GUI.Label(dst,m.text,style);
            }
        }
        void OnGUI(){
            if(game==null)return;
            var ev=Event.current;
            if(ev.type!=EventType.Repaint && ev.type!=EventType.MouseDown)return;
            if(style==null)style=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,fontStyle=FontStyle.Bold};
            float scale=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            var matrix=GUI.matrix;var tint=GUI.color;
            try{
                GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1280*scale)/2,(Screen.height-720*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
                GUI.color=Color.white;
                foreach(var m in SliceStage.Compose(game)){
                    var rect=new Rect(m.x,m.y,m.w,m.h);
                    if(ev.type==EventType.Repaint)Draw(m,rect);
                    else if(ev.button==0&&ev.clickCount==1&&m.action!=null&&rect.Contains(ev.mousePosition)){
                        game.Input(m.action);ev.Use();break;
                    }
                }
            }finally{GUI.matrix=matrix;GUI.color=tint;}
        }
    }
}
