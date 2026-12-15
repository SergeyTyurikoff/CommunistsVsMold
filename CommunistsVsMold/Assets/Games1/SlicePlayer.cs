using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Kommunisty.Games1
{
    // Two quads share the same texture. Only the leading edge of the second
    // panorama fades in, leaving the rest of the tile fully opaque.
    internal sealed class StageImage : RawImage
    {
        float blend;
        float[] polygon;
        public float[] Polygon {
            set { if(polygon!=value){polygon=value;SetVerticesDirty();} }
        }
        public float BlendLeft {
            set { if(blend!=value){blend=value;SetVerticesDirty();} }
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if(polygon!=null){
                mesh.Clear();
                for(int i=0;i<polygon.Length;i+=2)
                    mesh.AddVert(new Vector3(polygon[i],-polygon[i+1],0),color,Vector2.zero);
                for(int i=2;i<polygon.Length/2;i++)mesh.AddTriangle(0,i-1,i);
                return;
            }
            base.OnPopulateMesh(mesh);
            if(blend<=0 || mesh.currentVertCount!=4)return;
            UIVertex bl=default,tl=default,tr=default,br=default;
            mesh.PopulateUIVertex(ref bl,0);
            mesh.PopulateUIVertex(ref tl,1);
            mesh.PopulateUIVertex(ref tr,2);
            mesh.PopulateUIVertex(ref br,3);
            float fraction=Mathf.Clamp01(blend/rectTransform.rect.width);
            UIVertex lo=bl,hi=tl;
            lo.position=Vector3.Lerp(bl.position,br.position,fraction);
            hi.position=Vector3.Lerp(tl.position,tr.position,fraction);
            lo.uv0=Vector4.Lerp(bl.uv0,br.uv0,fraction);
            hi.uv0=Vector4.Lerp(tl.uv0,tr.uv0,fraction);
            bl.color.a=tl.color.a=0;
            mesh.Clear();
            mesh.AddVert(bl);mesh.AddVert(tl);mesh.AddVert(hi);mesh.AddVert(lo);
            mesh.AddVert(tr);mesh.AddVert(br);
            mesh.AddTriangle(0,1,2);mesh.AddTriangle(2,3,0);
            mesh.AddTriangle(3,2,4);mesh.AddTriangle(4,5,3);
        }
    }

    [DisallowMultipleComponent]
    public sealed class SlicePlayer : MonoBehaviour
    {
        SliceGame game;
        GameSession session;
        const string SaveKey="games1.story.v1";
        Vector2 cursor;
        bool tracking;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        void OnApplicationFocus(bool focus){if(!focus)session?.Pause();}
        Camera sceneCamera;
        RectTransform stage;
        Font font;
        readonly List<StageImage> images = new List<StageImage>();
        readonly List<Text> labels = new List<Text>();
        int usedImages, usedLabels;
        float scale;
        AudioSource effects;
        readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
        void Awake(){
            var file=Resources.Load<TextAsset>("Games1Campaign");
            if(file==null)throw new InvalidOperationException("Не найден Games1Campaign.json");
            session=new GameSession(JsonUtility.FromJson<CampaignData>(file.text),PlayerPrefs.GetString(SaveKey));
            game=session.Game;
            effects=gameObject.AddComponent<AudioSource>();
            effects.playOnAwake=false;
            effects.volume=.43f;
            sceneCamera = FindAnyObjectByType<Camera>();
            if (!sceneCamera) throw new InvalidOperationException("Не найдена камера Games1");
#if UNITY_WEBGL && !UNITY_EDITOR
            font = Resources.Load<Font>("PT_Sans-Web-Bold");
            if (!font) throw new InvalidOperationException("Missing Games1 Web font");
#else
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#endif
            var canvas = new GameObject("Games1 Canvas", typeof(Canvas)).GetComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = sceneCamera;
            canvas.planeDistance = 1;
            stage = new GameObject("Stage", typeof(RectTransform), typeof(RectMask2D)).GetComponent<RectTransform>();
            stage.SetParent(canvas.transform, false);
            stage.sizeDelta = new Vector2(1280,720);
            Resize();
        }
        void Update(){
            if(game==null)return;
            int axis=0;string key=null;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            if(k!=null){
                axis=(k.dKey.isPressed||k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed||k.leftArrowKey.isPressed?1:0);
                if(k.iKey.wasPressedThisFrame)key="bag";
                else if(k.bKey.wasPressedThisFrame)key="store";
                else if(k.escapeKey.wasPressedThisFrame)key="close";
                else if(k.digit1Key.wasPressedThisFrame)key="one";
                else if(k.digit2Key.wasPressedThisFrame)key="two";
                else if(k.digit3Key.wasPressedThisFrame)key=game.AtIntro?"chapter3":"ammo";
                else if(k.digit4Key.wasPressedThisFrame)key="chapter4";
                else if(k.tKey.wasPressedThisFrame)key="turbo";
                else if(k.enterKey.wasPressedThisFrame)key=game.Flow.Done?"restart":"next";
                else if(k.rKey.wasPressedThisFrame)key="retry";
                else if(k.wKey.wasPressedThisFrame||k.spaceKey.wasPressedThisFrame)key="jump";
                else if(k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame)key="dash";
                else if(k.sKey.wasPressedThisFrame)key="slide";
                else if(k.fKey.wasPressedThisFrame)key="fire";
                else if(k.eKey.wasPressedThisFrame)key="secret";
                else if(k.qKey.wasPressedThisFrame)key="switch";
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            axis=(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow)?1:0)-(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow)?1:0);
            if(Input.GetKeyDown(KeyCode.I))key="bag";
            else if(Input.GetKeyDown(KeyCode.B))key="store";
            else if(Input.GetKeyDown(KeyCode.Escape))key="close";
            else if(Input.GetKeyDown(KeyCode.Alpha1))key="one";
            else if(Input.GetKeyDown(KeyCode.Alpha2))key="two";
            else if(Input.GetKeyDown(KeyCode.Alpha3))key=game.AtIntro?"chapter3":"ammo";
            else if(Input.GetKeyDown(KeyCode.Alpha4))key="chapter4";
            else if(Input.GetKeyDown(KeyCode.T))key="turbo";
            else if(Input.GetKeyDown(KeyCode.Return))key=game.Flow.Done?"restart":"next";
            else if(Input.GetKeyDown(KeyCode.R))key="retry";
            else if(Input.GetKeyDown(KeyCode.W)||Input.GetKeyDown(KeyCode.Space))key="jump";
            else if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift))key="dash";
            else if(Input.GetKeyDown(KeyCode.S))key="slide";
            else if(Input.GetKeyDown(KeyCode.F))key="fire";
            else if(Input.GetKeyDown(KeyCode.E))key="secret";
            else if(Input.GetKeyDown(KeyCode.Q))key="switch";
#endif
            Resize();
            Vector2 point=cursor;
            bool click=false,fire=false;
#if ENABLE_INPUT_SYSTEM
            var mouse=Mouse.current;
            if(mouse!=null){point=mouse.position.ReadValue();click=mouse.leftButton.wasPressedThisFrame;}
            fire=k!=null&&k.fKey.wasPressedThisFrame;
#elif ENABLE_LEGACY_INPUT_MANAGER
            point=Input.mousePosition;click=Input.GetMouseButtonDown(0);fire=Input.GetKeyDown(KeyCode.F);
#endif
            if(point!=cursor||click)tracking=session.CanAim;
            if(fire)tracking=false;
            cursor=point;
            var local=Local(point);
            string action=click?Hit(local):fire&&key!="fire"?"fire":null;
            session.Advance(Time.deltaTime,axis,key,action,local.x,local.y,tracking);
            game=session.Game;
            var save=session.TakeSave();
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("G1.Batch",false))save=null;
#endif
            if(save!=null){PlayerPrefs.SetString(SaveKey,save);PlayerPrefs.Save();}
            effects.volume=session.Volume*.01f;
            if(session.Audio!=null&&session.Volume>0)foreach(string cue in session.Audio.Split(',')){
                if(!clips.TryGetValue(cue,out var clip))clips[cue]=clip=Resources.Load<AudioClip>(cue);
                if(clip)effects.PlayOneShot(clip);
            }
        }
        void Resize()
        {
            scale = Mathf.Min(sceneCamera.pixelWidth/1280f, sceneCamera.pixelHeight/720f);
            stage.localScale = Vector3.one * scale;
        }

        Vector2 Local(Vector2 point)
        {
            if(scale<=0)return new Vector2(-1,-1);
            var center = sceneCamera.targetTexture
                ? new Vector2(sceneCamera.pixelWidth/2f,sceneCamera.pixelHeight/2f)
                : sceneCamera.pixelRect.center;
            return new Vector2(640 + (point.x-center.x)/scale, 360 - (point.y-center.y)/scale);
        }
        string Hit(Vector2 local)
        {
            var marks=session.Draw();
            for(int i=marks.Count-1;i>=0;i--){
                var m=marks[i];
                if(m.action!=null&&new Rect(m.x,m.y,m.w,m.h).Contains(local))return m.action;
            }
            return session.CanAim?"aim":null;
        }

        // Reuse graphics in draw order. Only the stage is scaled, so text and hit areas stay aligned.
        T Layer<T>(List<T> pool, ref int used, StageMark mark) where T : Graphic
        {
            if (used == pool.Count)
            {
                var layer = new GameObject(typeof(T).Name, typeof(RectTransform)).AddComponent<T>();
                layer.raycastTarget = false;
                layer.rectTransform.SetParent(stage,false);
                layer.rectTransform.anchorMin = layer.rectTransform.anchorMax = layer.rectTransform.pivot = Vector2.up;
                pool.Add(layer);
            }
            var graphic = pool[used++];
            graphic.enabled = true;
            var rect = graphic.rectTransform;
            int order = usedLabels + usedImages - 1;
            if (rect.GetSiblingIndex() != order) rect.SetSiblingIndex(order);
            rect.anchoredPosition = new Vector2(mark.x,-mark.y);
            rect.sizeDelta = new Vector2(mark.w,mark.h);
            rect.localRotation = mark.angle==0 ? Quaternion.identity : Quaternion.Euler(0,0,-mark.angle);
            return graphic;
        }

        void LateUpdate()
        {
            if (game == null) return;
            usedImages = usedLabels = 0;
            foreach (var m in session.Draw()) Draw(m);
            for (int i=usedImages;i<images.Count;i++) images[i].enabled=false;
            for (int i=usedLabels;i<labels.Count;i++) labels[i].enabled=false;
        }

        Color Tint(string value){
            if(!colors.TryGetValue(value,out var c)){
                ColorUtility.TryParseHtmlString("#"+value,out c); colors[value]=c;
            }
            return c;
        }
        void Draw(StageMark m){
            if(m.art!=null){
                if(!art.TryGetValue(m.art,out var texture)){
                    texture=Resources.Load<Texture2D>("Games1Art/"+m.art);
                    art[m.art]=texture;
                    if(!texture)Debug.LogError("Нет Games1Art/"+m.art);
                }
                if(!texture)return;
                // UVs refer to the unscaled sheet, even when Unity imports at 2048.
                float w=m.art switch{"officer" or "moldlenin"=>2172,"carry"=>1261,"landmarks"=>1536,"run"=>1536,"poses"=>1536,"sleep"=>1536,_=>texture.width};
                float h=m.art switch{"officer" or "moldlenin"=>724,"carry"=>1247,"landmarks"=>1024,"run"=>1024,"poses"=>1024,"sleep"=>1024,_=>texture.height};
                var uv=m.r==0?new Rect(m.flip?1:0,0,m.flip?-1:1,1):
                    new Rect((m.flip?m.r:m.l)/w,1-m.b/h,(m.r-m.l)*(m.flip?-1:1)/w,(m.b-m.t)/h);
                var picture = Layer(images,ref usedImages,m);
                picture.Polygon = null;
                picture.BlendLeft = m.blendLeft;
                picture.texture = texture;
                picture.uvRect = uv;
                picture.color = Color.white;
                return;
            }
            if(m.paper!=null){
                var paper = Layer(images,ref usedImages,m);
                paper.Polygon = m.polygon;
                paper.BlendLeft = 0;
                paper.color = Tint(m.paper);
                paper.texture = Texture2D.whiteTexture;
                paper.uvRect = new Rect(0,0,1,1);
            }
            if (!string.IsNullOrEmpty(m.text))
            {
                var label = Layer(labels,ref usedLabels,m);
                label.font = font;
#if UNITY_WEBGL && !UNITY_EDITOR
                label.fontStyle = FontStyle.Normal; // The embedded face is already bold.
#else
                label.fontStyle = FontStyle.Bold;
#endif
                label.alignment = TextAnchor.MiddleCenter;
                label.color = Tint(m.ink);
                label.fontSize = m.size;
                label.supportRichText = false;
                label.verticalOverflow = VerticalWrapMode.Overflow;
                label.text = m.text;
            }
        }
    }
}
