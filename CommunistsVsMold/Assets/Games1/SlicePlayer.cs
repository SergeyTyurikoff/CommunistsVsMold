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
    public sealed partial class SlicePlayer : MonoBehaviour
    {
        SliceGame game;
        GameSession session;
        string saveKey="games1.story.v1";
        partial void ConfigureWindowsCheck();
        Vector2 cursor;
        bool tracking;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        bool waitNeutral,unfocused,holdAim;
        bool isolatedCheck=false;
        string unsaved;
        float retryAt;
        void OnApplicationFocus(bool focus){
            if(isolatedCheck)return;
            unfocused=!focus;
            if(focus)return;
            SuspendPlayer();
        }
        void SuspendPlayer(){
            tracking=false;holdAim=false;waitNeutral=true;
#if UNITY_ANDROID && !UNITY_EDITOR
            ResetAndroidControls(true);
#endif
            session?.Pause();
            renderFrame=null;
            if(effects)effects.Stop();
            if(music)music.Pause();
            if(voice)voice.Pause();
            FlushSave(true);
        }
        void OnApplicationQuit(){
            FlushSave(true);
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR && ENABLE_MONO
            // 2D Animation 14.0.3 registers a fallback even in our UI-only scene.
            // With no SpriteSkin manager its shutdown callback never runs. Reuse
            // the package's idempotent cleanup only on player exit on this version.
            if(Application.unityVersion!="6000.4.4f1")return;
            const string gpu="UnityEngine.U2D.Animation.GpuDeformationSystem, Unity.2D.Animation.Runtime";
            var flags=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static;
            var type=Type.GetType(gpu,false);
            var clear=type?.GetMethod("ClearFallbackBuffer",flags,null,Type.EmptyTypes,null);
            if(clear==null||type.GetField("s_FallbackBuffer",flags)?.GetValue(null) is not ComputeBuffer buffer||!buffer.IsValid())return;
            try{
                clear.Invoke(null,null);
                if(isolatedCheck)Debug.Log("G1WIN sprite fallback released="+!buffer.IsValid());
            }catch(System.Reflection.TargetInvocationException ex){Debug.LogException(ex);}
#endif
        }
        void FlushSave(bool force=false){
            if(unsaved==null||!force&&Time.unscaledTime<retryAt)return;
            try{
                PlayerPrefs.SetString(saveKey,unsaved);
                PlayerPrefs.Save();
                unsaved=null;retryAt=0;
            }catch(PlayerPrefsException){
                if(retryAt==0)Debug.LogWarning("Games1: не удалось записать профиль.");
                retryAt=Time.unscaledTime+2;
            }
        }
        Camera sceneCamera;
        RectTransform stage;
        Font font;
        readonly List<StageImage> images = new List<StageImage>();
        readonly List<Text> labels = new List<Text>();
        int usedImages, usedLabels;
        float scale;
        Vector2 stageCenter;
        AudioSource effects, music, voice;
        string playingScore, spoken;
        float duck=1, scoreMix=.4f;
        List<StageMark> renderFrame;
        void SyncMusic(List<StageMark> frame){
            if(session.AudioPaused || session.Volume==0){
                voice.Pause();
                music.Pause();
                effects.Stop();
                return;
            }
            var line=session.VoiceFor(frame);
            if(spoken!=line){
                voice.Stop();
                spoken=line;
                if(spoken!=null&&session.Volume>0){
                    voice.clip=Resources.Load<AudioClip>(spoken);
                    if(voice.clip)voice.Play();
                }
            }
            voice.volume=session.Volume*.01f*(session.VoiceVolume*.01f);
            voice.UnPause();
            bool audible=voice.isPlaying&&session.VoiceVolume>0;
            duck=Mathf.MoveTowards(duck,audible?.22f:1,Time.unscaledDeltaTime*(audible?22:1.75f));
            scoreMix=Mathf.MoveTowards(scoreMix,session.ScoreGain,Time.unscaledDeltaTime*1.1f);
            effects.volume=session.Volume*.01f*(session.EffectsVolume*.01f);
            if(session.Audio!=null&&session.Volume>0&&!session.AudioPaused)foreach(string cue in session.Audio.Split(',')){
                if(!clips.TryGetValue(cue,out var clip))clips[cue]=clip=Resources.Load<AudioClip>(cue);
                if(clip)effects.PlayOneShot(clip, session.EffectGain(cue,audible));
            }
            string track=session.Music;
            music.volume=session.Volume*.01f*(session.MusicVolume*.01f)*scoreMix*duck;
            if(track==null){
                if(game.Id==SliceFlow.Shawarma&&(game.Lost||game.ShawarmaWon)){music.Stop();playingScore=null;}
                else if(music.isPlaying)music.Pause();
                return;
            }
            if(track!=playingScore){
                playingScore=track;
                music.clip=Resources.Load<AudioClip>(track);
                if(music.clip)music.Play();
            }else if(!music.isPlaying)music.UnPause();
        }

        static int Controller(out Vector2 left,out Vector2 right){
            int mask=0;
            left=right=Vector2.zero;
#if ENABLE_INPUT_SYSTEM
            var pad=Gamepad.current;
            if(pad==null)return 0;
            left=pad.leftStick.ReadValue();right=pad.rightStick.ReadValue();
            void Set(int i,bool pressed){if(pressed)mask|=1<<i;}
            Set(0,pad.buttonSouth.isPressed);Set(1,pad.buttonEast.isPressed);
            Set(2,pad.buttonWest.isPressed);Set(3,pad.buttonNorth.isPressed);
            Set(4,pad.leftShoulder.isPressed);Set(5,pad.rightShoulder.isPressed);
            Set(6,pad.leftTrigger.isPressed);Set(7,pad.rightTrigger.isPressed);
            Set(8,pad.selectButton.isPressed);Set(9,pad.startButton.isPressed);
            Set(10,pad.leftStickButton.isPressed);Set(11,pad.rightStickButton.isPressed);
            Set(12,pad.dpad.up.isPressed);Set(13,pad.dpad.down.isPressed);
            Set(14,pad.dpad.left.isPressed);Set(15,pad.dpad.right.isPressed);
#elif ENABLE_LEGACY_INPUT_MANAGER
            left=new Vector2(Input.GetAxisRaw("Horizontal"),Input.GetAxisRaw("Vertical"));
            for(int i=0;i<12;i++)
                if(Input.GetKey((KeyCode)((int)KeyCode.JoystickButton0+i)))mask|=1<<i;
#endif
            return mask;
        }
        readonly Dictionary<string,Texture2D> art=new Dictionary<string,Texture2D>();
        readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
        static readonly HashSet<string> printed=new HashSet<string>(
            "action arms bellows bender boutprints caravan cloudpants racers workers workers_run carry courier iskriapeople newfoes newfoes_pass newfoes_step newfoes_attack enemycast enemywalk foes fungus hudfaces hudimpact ibrahim inspector maxim minitrain moldlenin moldrest moldrun moldswing medusa northcast hoodmove officer poses reactions run rushlong rushshort rushside shawarma sleep snapjaw squarecast stationcast stationwalk torso whitecoat".Split(' '));
        Material printInk;
        void OnDestroy(){
            if(printInk)Destroy(printInk);
        }
        void Awake(){
#if UNITY_ANDROID && !UNITY_EDITOR
            LoadLayout();
            // Games1 is authored for a wide, 16:9 canvas. Keep the phone in landscape
            // so the stage and its touch controls retain the same comfortable layout.
            Screen.autorotateToPortrait=false;
            Screen.autorotateToPortraitUpsideDown=false;
            Screen.autorotateToLandscapeLeft=true;
            Screen.autorotateToLandscapeRight=true;
            Screen.orientation=ScreenOrientation.AutoRotation;
#endif
            var press=Resources.Load<Shader>("Games1Linocut");
            if(press&&press.isSupported){
                printInk=new Material(press);
            }
            var file=Resources.Load<TextAsset>("Games1Campaign");
            if(file==null)throw new InvalidOperationException("Не найден Games1Campaign.json");
            ConfigureWindowsCheck();
            string profile=PlayerPrefs.GetString(saveKey);
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("G1.Batch",false)){profile=null;isolatedCheck=true;}
#endif
            session=new GameSession(JsonUtility.FromJson<CampaignData>(file.text),profile);
            game=session.Game;
            effects=gameObject.AddComponent<AudioSource>();
            effects.playOnAwake=false;
            effects.volume=.43f;
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            music=gameObject.AddComponent<AudioSource>();
            music.playOnAwake=false;music.loop=true;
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
            if(unfocused)return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(androidPaused)return;
#endif
            if(game==null)return;
            int axis=0;string key=null;
#if ENABLE_INPUT_SYSTEM
            var k=Keyboard.current;
            bool HeldLetter(char c)=>c=='!'?k.leftShiftKey.isPressed||k.rightShiftKey.isPressed:k[(Key)((int)Key.A+c-'A')].isPressed;
            bool PressLetter(char c)=>c=='!'?k.leftShiftKey.wasPressedThisFrame||k.rightShiftKey.wasPressedThisFrame:k[(Key)((int)Key.A+c-'A')].wasPressedThisFrame;
            if(k!=null){
                axis=(HeldLetter(session.Bindings[1])||k.rightArrowKey.isPressed?1:0)-(HeldLetter(session.Bindings[0])||k.leftArrowKey.isPressed?1:0);
                if((session.Screen!=null||game.PanelOpen)&&k.upArrowKey.wasPressedThisFrame)key="up";
                else if((session.Screen!=null||game.PanelOpen)&&k.downArrowKey.wasPressedThisFrame)key="down";
                else if((session.Screen!=null||game.PanelOpen)&&k.leftArrowKey.wasPressedThisFrame)key="left";
                else if((session.Screen!=null||game.PanelOpen)&&k.rightArrowKey.wasPressedThisFrame)key="right";
                else if(k.escapeKey.wasPressedThisFrame)key="close";
                else if(k.tabKey.wasPressedThisFrame && session.Screen==null)key="reload";
                else if(k.digit1Key.wasPressedThisFrame)key="one";
                else if(k.digit2Key.wasPressedThisFrame)key="two";
                else if(k.digit3Key.wasPressedThisFrame)key=game.AtIntro?"chapter3":"ammo";
                else if(k.digit6Key.wasPressedThisFrame)key="chapter6";
                else if(k.digit7Key.wasPressedThisFrame)key="chapter7";
                else if(k.digit8Key.wasPressedThisFrame)key="chapter8";
                else if(k.digit9Key.wasPressedThisFrame)key="chapter9";
                else if(k.digit0Key.wasPressedThisFrame)key="chapter10";
                else if(k.minusKey.wasPressedThisFrame)key="chapter11";
                else if(k.equalsKey.wasPressedThisFrame)key="chapter12";
                else if(k.digit5Key.wasPressedThisFrame)key="chapter5";
                else if(k.digit4Key.wasPressedThisFrame)key="chapter4";
                else if(k.backspaceKey.wasPressedThisFrame)key="skip";
                else if(k.enterKey.wasPressedThisFrame)key=session.Screen==null&&game.Flow.Done?"restart":"next";
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            bool HeldLetter(char c)=>c=='!'?Input.GetKey(KeyCode.LeftShift)||Input.GetKey(KeyCode.RightShift):Input.GetKey((KeyCode)((int)KeyCode.A+c-'A'));
            bool PressLetter(char c)=>c=='!'?Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift):Input.GetKeyDown((KeyCode)((int)KeyCode.A+c-'A'));
            axis=(HeldLetter(session.Bindings[1])||Input.GetKey(KeyCode.RightArrow)?1:0)-(HeldLetter(session.Bindings[0])||Input.GetKey(KeyCode.LeftArrow)?1:0);
            if((session.Screen!=null||game.PanelOpen)&&Input.GetKeyDown(KeyCode.UpArrow))key="up";
            else if((session.Screen!=null||game.PanelOpen)&&Input.GetKeyDown(KeyCode.DownArrow))key="down";
            else if((session.Screen!=null||game.PanelOpen)&&Input.GetKeyDown(KeyCode.LeftArrow))key="left";
            else if((session.Screen!=null||game.PanelOpen)&&Input.GetKeyDown(KeyCode.RightArrow))key="right";
            else if(Input.GetKeyDown(KeyCode.Escape))key="close";
            else if(Input.GetKeyDown(KeyCode.Tab)&&session.Screen==null)key="reload";
            else if(Input.GetKeyDown(KeyCode.Alpha1))key="one";
            else if(Input.GetKeyDown(KeyCode.Alpha2))key="two";
            else if(Input.GetKeyDown(KeyCode.Alpha3))key=game.AtIntro?"chapter3":"ammo";
            else if(Input.GetKeyDown(KeyCode.Alpha6))key="chapter6";
            else if(Input.GetKeyDown(KeyCode.Alpha7))key="chapter7";
            else if(Input.GetKeyDown(KeyCode.Alpha8))key="chapter8";
            else if(Input.GetKeyDown(KeyCode.Alpha9))key="chapter9";
            else if(Input.GetKeyDown(KeyCode.Alpha0))key="chapter10";
            else if(Input.GetKeyDown(KeyCode.Minus))key="chapter11";
            else if(Input.GetKeyDown(KeyCode.Equals))key="chapter12";
            else if(Input.GetKeyDown(KeyCode.Alpha5))key="chapter5";
            else if(Input.GetKeyDown(KeyCode.Alpha4))key="chapter4";
            else if(Input.GetKeyDown(KeyCode.Backspace))key="skip";
            else if(Input.GetKeyDown(KeyCode.Return))key=session.Screen==null&&game.Flow.Done?"restart":"next";
#endif
#if ENABLE_INPUT_SYSTEM
            if(k!=null)
#elif ENABLE_LEGACY_INPUT_MANAGER
            if(true)
#endif
#if ENABLE_INPUT_SYSTEM || ENABLE_LEGACY_INPUT_MANAGER
            {
                if(key==null && KeyboardSpace())key="jump";
                for(int i=0;i<27&&key==null;i++){
                    char c=i==26?'!':(char)('A'+i);
                    // The ram is sampled separately below. It must not swallow W or Q.
                    if(game.Mounted&&session.CanAim&&c==session.Bindings[5])continue;
                    if(PressLetter(c))key=session.Physical(c);
                }
            }
            bool KeyboardSpace() {
#if ENABLE_INPUT_SYSTEM
                return k.spaceKey.wasPressedThisFrame;
#else
                return Input.GetKeyDown(KeyCode.Space);
#endif
            }
#endif
            Resize();
            Vector2 point=cursor;
            bool click=false,fire=false,runHeld=false,fireHeld=false,mouseHeld=false;
#if ENABLE_INPUT_SYSTEM
            var mouse=Mouse.current;
            if(mouse!=null){point=mouse.position.ReadValue();click=mouse.leftButton.wasPressedThisFrame;}
            fire=k!=null&&!session.Binding&&PressLetter(session.Bindings[5]);
            fireHeld=k!=null&&!session.Binding&&HeldLetter(session.Bindings[5]);
            runHeld=k!=null&&!session.Binding&&HeldLetter(session.Bindings[4]);
            mouseHeld=mouse!=null&&mouse.leftButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            fireHeld=!session.Binding&&HeldLetter(session.Bindings[5]);
            runHeld=!session.Binding&&HeldLetter(session.Bindings[4]);
            mouseHeld=Input.GetMouseButton(0);
            point=Input.mousePosition;click=Input.GetMouseButtonDown(0);fire=!session.Binding&&PressLetter(session.Bindings[5]);
#endif
            bool touchInput=false;
#if UNITY_ANDROID && !UNITY_EDITOR
            touchInput=SampleAndroidTouch(ref axis,ref key,ref runHeld,ref fireHeld,out var touchAim,out var touchAction);
            if(touchInput){
                // Legacy input can also report a touch as a mouse press.
                click=false;mouseHeld=false;tracking=false;
            }
#endif
            var local=Local(point);
            bool inside=OnCanvas(local);
            bool moved=point!=cursor&&inside&&!touchInput;
            if(!inside)tracking=false;
            else if(moved||click)tracking=session.CanAim;
            if(fire&&!game.Mounted)tracking=false;
            cursor=point;
            string action=click?Hit(local):fire&&key!="fire"?"fire":null;
            if(click)holdAim=action=="aim";
            if(!mouseHeld||!inside||!session.CanAim)holdAim=false;
            int mask=Controller(out var left,out var right);
            if(waitNeutral){
                waitNeutral=mask!=0||left.sqrMagnitude>.12f||right.sqrMagnitude>.12f;
                mask=0;left=right=Vector2.zero;
            }
            bool pointer=session.Screen!=null?moved:tracking,aimHeld=holdAim;
#if UNITY_ANDROID && !UNITY_EDITOR
            if(touchAction!=null)action=touchAction;
            if(touchAim!=Vector2.zero){
                local=AndroidAimPoint(touchAim);
                pointer=aimHeld=true;
                action??="aim";
                right=Vector2.zero;
            }
            string touchScene=game.Id;
            string touchScreen=session.Screen;
            int touchAttempt=game.Attempt;
            bool touchWasGameplay=session.CanAim, touchWasRoad=game.OnRoad, touchWasMounted=game.Mounted;
#endif
            if(moved)session.MouseMoved();
            session.Frame(Time.deltaTime,axis,key,action,local.x,local.y,pointer,
                mask,left.x,-left.y,right.x,-right.y,runHeld,fireHeld,aimHeld);
#if UNITY_ANDROID && !UNITY_EDITOR
            if(touchWasGameplay!=session.CanAim||touchScreen!=session.Screen||game!=session.Game||
                touchScene!=session.Game.Id||touchAttempt!=session.Game.Attempt||touchWasRoad!=session.Game.OnRoad||
                touchWasMounted!=session.Game.Mounted)ResetAndroidControls();
#endif
            game=session.Game;
            renderFrame=session.Draw();
            SyncMusic(renderFrame);
            var save=session.TakeSave();
#if UNITY_EDITOR
            if(UnityEditor.SessionState.GetBool("G1.Batch",false))save=null;
#endif
            if(save!=null)unsaved=save;
            FlushSave();
        }
#if UNITY_ANDROID && !UNITY_EDITOR
        const float StickDeadZone=.22f, JumpThreshold=.58f, JumpReset=.26f;
        const string TouchKey="games1.touch.";
        const string TouchInk="211D19", TouchCream="F6E7C4", TouchGold="E5AC4A", TouchMuted="A99B82";
        readonly int[] layout=new int[4];
        float StickRadius=>56f*ButtonScale;
        float StickKnobRadius=>23f*ButtonScale;
        float ButtonScale=>1f+.09f*(layout[0]-1);
        float Raise=>layout[1]*18f;
        float Sensitivity=>1f+.3f*(layout[3]-1);
        string ButtonPaper=>layout[2]==0?"211D1959":layout[2]==1?"211D19AE":"211D19EC";
        float[] StickBase,StickKnob;
        // Keep both thumb banks above the HUD portrait (y=598) and outside the center lane.
        Rect MoveArea=>new Rect(16,468-Raise,280,126);
        Rect AimArea=>new Rect(984,468-Raise,280,126);
        Rect PadRect(bool right,int col,float y,float height){
            float w=118*ButtonScale,h=height*ButtonScale;
            float x=85+140*col;
            return new Rect((right?1280-x:x)-w/2,y-Raise-h/2,w,h);
        }
        Rect RunButton=>PadRect(false,0,340,56);
        bool TouchSettings=>session.Screen=="pause"||session.Screen=="chapterPause"||session.Screen=="matchPause";
        static Rect OptionRect(int i)=>new Rect(26,212+76*i,272,62);

        struct AndroidButton
        {
            public Rect Area;
            public string Command, Label;
            public bool Ready, Active;
        }

        readonly List<AndroidButton> androidButtons=new List<AndroidButton>(12);
        void LayoutAndroidButtons(){
            androidButtons.Clear();
            const float upper=340, primary=420, inner=438, lower=504;
            void Add(bool right,int col,float y,string command,string label,bool ready=true,bool active=false){
                androidButtons.Add(new AndroidButton{Area=PadRect(right,col,y,y==primary?84:56),Command=command,
                    Label=label,Ready=ready,Active=active});
            }
            // Frame accepts one discrete command. Emergency actions have priority over utility taps.
            Add(false,2,upper,"pause","ПАУЗА");
            Add(true,0,primary,"quickWater","КИПЯТОК ×"+game.Drinks,game.BagAvailable&&game.Drinks>0&&game.Life<game.MaxLife);
            Add(true,2,primary,"slide",game.CanDrop?"СПУСК":"ПОДКАТ",game.CanSlide||game.CanDrop,game.Sliding);
            Add(false,0,primary,"jump","ПРЫЖОК");
            Add(false,1,upper,"dash","РЫВОК",game.CanDash,game.Dashing);
            Add(true,1,primary,"reload",game.Reloading?"ЗАРЯЖАЮ":"ЗАРЯДИТЬ",game.CanReload,game.Reloading);
            Add(true,1,upper,"turbo","ТУРБО");
            Add(false,1,primary,"pounce","НАСКОК",game.CanPounce);
            Add(true,2,lower,"secret","ДЕЙСТВИЕ");
            Add(true,0,upper,"switch","СМЕНА",game.CanSwitch);
            Add(false,2,inner,"bag","РЮКЗАК",game.BagAvailable);
            Add(false,2,lower,"stats",game.Points>0?"НАВЫКИ +"+game.Points:"НАВЫКИ",game.CanInspect);
        }

        void LoadLayout(){
            for(int i=0;i<layout.Length;i++)
                layout[i]=Mathf.Clamp(PlayerPrefs.GetInt(TouchKey+i,i==1?0:1),0,2);
            StickBase=TouchDisc(StickRadius);
            StickKnob=TouchDisc(StickKnobRadius);
            ResetAndroidControls();
        }
        bool ChangeLayout(Vector2 tap){
            for(int i=0;i<layout.Length;i++){
                if(!OptionRect(i).Contains(tap))continue;
                PlayerPrefs.SetInt(TouchKey+i,(layout[i]+1)%3);
                PlayerPrefs.Save();
                LoadLayout();
                touchOption=i;
                touchFeedbackUntil=Time.unscaledTime+.15f;
                return true;
            }
            return false;
        }

        struct AndroidContact
        {
            public int Id;
            public bool Began, Down;
            public Vector2 Position, Start;
        }

        struct AndroidStick
        {
            public int? Finger;
            public Vector2 Origin, Offset;
        }

        readonly List<AndroidContact> androidContacts=new List<AndroidContact>();
        AndroidStick moveStick, aimStick;
        int? runFinger;
        bool jumpLatched, jumpPending, runTouchActive;
        bool androidPaused, waitTouchNeutral;
        ScreenOrientation touchOrientation;
        string touchButtonCommand;
        int touchOption=-1;
        float touchFeedbackUntil;

        void ResetAndroidControls(bool waitForRelease=false){
            moveStick=aimStick=default;
            runFinger=null;
            jumpLatched=jumpPending=runTouchActive=false;
            touchButtonCommand=null;
            touchOption=-1;
            waitTouchNeutral|=waitForRelease;
        }

        void OnDisable()=>ResetAndroidControls(true);

        void OnApplicationPause(bool paused){
            androidPaused=paused;
            if(paused)SuspendPlayer();
        }

        bool ReadAndroidContacts(){
            androidContacts.Clear();
            bool touched=false;
#if ENABLE_INPUT_SYSTEM
            var screen=Touchscreen.current;
            if(screen==null)return false;
            foreach(var touch in screen.touches){
                var phase=touch.phase.ReadValue();
                bool began=touch.press.wasPressedThisFrame;
                bool down=phase!=UnityEngine.InputSystem.TouchPhase.Ended;
                if(phase==UnityEngine.InputSystem.TouchPhase.None||phase==UnityEngine.InputSystem.TouchPhase.Canceled||
                    !down&&!began){
                    touched|=touch.press.wasReleasedThisFrame;
                    continue;
                }
                touched=true;
                androidContacts.Add(new AndroidContact{
                    Id=touch.touchId.ReadValue(),
                    Began=began,Down=down,
                    Position=Local(touch.position.ReadValue()),
                    Start=Local(touch.startPosition.ReadValue())
                });
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            for(int i=0;i<Input.touchCount;i++){
                var touch=Input.GetTouch(i);
                touched=true;
                if(touch.phase==UnityEngine.TouchPhase.Ended||touch.phase==UnityEngine.TouchPhase.Canceled)continue;
                Vector2 local=Local(touch.position);
                androidContacts.Add(new AndroidContact{
                    Id=touch.fingerId,Began=touch.phase==UnityEngine.TouchPhase.Began,Down=true,Position=local,Start=local
                });
            }
#endif
            return touched;
        }

        bool ReadAndroidControl(Rect area,ref int? finger,out AndroidContact contact,out bool captured,bool holdOutside=false){
            captured=false;
            if(finger.HasValue){
                foreach(var candidate in androidContacts){
                    if(!candidate.Down||candidate.Id!=finger.Value||candidate.Began)continue;
                    contact=candidate;
                    return holdOutside||area.Contains(candidate.Position);
                }
                finger=null;
            }
            // A finger can acquire a control only where it began.
            foreach(var candidate in androidContacts){
                if(!candidate.Down||!candidate.Began||!area.Contains(candidate.Start))continue;
                finger=candidate.Id;
                contact=candidate;
                captured=true;
                return holdOutside||area.Contains(candidate.Position);
            }
            contact=default;
            return false;
        }

        bool ReadAndroidStick(Rect area,ref AndroidStick stick,out bool captured){
            // A stick retains its finger until release, even beyond the initial pad.
            if(!ReadAndroidControl(area,ref stick.Finger,out var contact,out captured,true)){
                stick=default;
                return false;
            }
            if(captured)stick.Origin=contact.Start;
            stick.Offset=(contact.Position-stick.Origin)*Sensitivity/(68f*ButtonScale);
            return true;
        }

        bool AndroidButtonPressed(Rect area){
            foreach(var contact in androidContacts)
                if(contact.Began&&area.Contains(contact.Start)&&area.Contains(contact.Position))return true;
            return false;
        }

        bool SampleAndroidTouch(ref int axis,ref string key,ref bool runHeld,ref bool fireHeld,
            out Vector2 aim,out string action){
            aim=Vector2.zero;
            action=null;
            bool touched=ReadAndroidContacts();
            if(waitTouchNeutral){
                waitTouchNeutral=androidContacts.Count>0;
                return touched;
            }
            if(!session.CanAim){
                foreach(var contact in androidContacts){
                    if(!contact.Began||!OnCanvas(contact.Start))continue;
                    if(TouchSettings&&ChangeLayout(contact.Start))break;
                    action=Hit(contact.Start);
                    if(action!=null)break;
                }
                return touched;
            }

            if(ReadAndroidStick(MoveArea,ref moveStick,out bool captured)){
                if(captured)jumpLatched=jumpPending=false;
                float horizontal=moveStick.Offset.x;
                axis=Mathf.Abs(horizontal)>StickDeadZone?Math.Sign(horizontal):0;
                float up=-moveStick.Offset.y;
                if(up<=JumpReset)jumpLatched=false;
                else if(up>=JumpThreshold&&!jumpLatched)jumpLatched=jumpPending=true;
            }else jumpLatched=jumpPending=false;

            if(ReadAndroidStick(AimArea,ref aimStick,out _)&&aimStick.Offset.sqrMagnitude>StickDeadZone*StickDeadZone)
                aim=aimStick.Offset.normalized;
            runTouchActive=ReadAndroidControl(RunButton,ref runFinger,out _,out _,true);
            if(game.Mounted){
                // A short tap can begin and end between two input updates.
                fireHeld|=runTouchActive||AndroidButtonPressed(RunButton);
            }else runHeld|=runTouchActive;

            if(androidContacts.Exists(contact=>contact.Began)){
                LayoutAndroidButtons();
                string mobileCommand=null;
                foreach(var button in androidButtons){
                    if(!button.Ready||!AndroidButtonPressed(button.Area))continue;
                    mobileCommand=touchButtonCommand=button.Command;
                    touchFeedbackUntil=Time.unscaledTime+.15f;
                    break;
                }
                if(mobileCommand==null)action=AndroidStageTap();
                else key=mobileCommand;
            }
            if(key=="jump"||action=="jump")jumpPending=false;
            if(key==null&&action==null&&jumpPending){
                key="jump";
                jumpPending=false;
            }
            return touched;
        }

        string AndroidStageTap(){
            foreach(var contact in androidContacts){
                Vector2 start=contact.Start;
                if(!contact.Began||MoveArea.Contains(start)||AimArea.Contains(start)||RunButton.Contains(start))continue;
                bool overButton=false;
                foreach(var button in androidButtons)overButton|=button.Area.Contains(start);
                if(overButton)continue;
                string hit=Hit(start);
                if(hit!=null&&hit!="aim"&&hit!="panel")return hit;
            }
            return null;
        }

        Vector2 AndroidAimPoint(Vector2 direction){
            // Keep the stick ray inside the vertical aiming band accepted by GameSession.
            var origin=new Vector2(Mathf.Clamp(game.X,1f,1278f),
                Mathf.Clamp(game.StickAimY,77f,620f));
            float distance=360f;
            if(direction.x>0)distance=Mathf.Min(distance,(1279.5f-origin.x)/direction.x);
            if(direction.x<0)distance=Mathf.Min(distance,(.5f-origin.x)/direction.x);
            if(direction.y>0)distance=Mathf.Min(distance,(621.5f-origin.y)/direction.y);
            if(direction.y<0)distance=Mathf.Min(distance,(76.5f-origin.y)/direction.y);
            return origin+direction*distance;
        }

        void DrawAndroidTouchControls(){
            if(session==null)return;
            bool feedback=Time.unscaledTime<touchFeedbackUntil;
            if(TouchSettings){
                TouchButton(OptionRect(0),"РАЗМЕР   "+Mathf.RoundToInt(ButtonScale*100)+"%",active:feedback&&touchOption==0);
                TouchButton(OptionRect(1),"ВЫСОТА   "+(layout[1]+1)+" / 3",active:feedback&&touchOption==1);
                TouchButton(OptionRect(2),"ВИДИМОСТЬ   "+(layout[2]+1)+" / 3",active:feedback&&touchOption==2);
                TouchButton(OptionRect(3),"ЧУВСТВИТЕЛЬНОСТЬ   "+Mathf.RoundToInt(Sensitivity*100)+"%",active:feedback&&touchOption==3);
                return;
            }
            if(!session.CanAim)return;
            TouchStick(MoveArea.center,moveStick,"ДВИЖЕНИЕ");
            TouchStick(AimArea.center,aimStick,"ПРИЦЕЛ");
            TouchButton(RunButton,game.Mounted?"ТАРАН":"БЕГ",active:runTouchActive);
            LayoutAndroidButtons();
            foreach(var button in androidButtons)
                TouchButton(button.Area,button.Label,button.Ready,button.Active||feedback&&touchButtonCommand==button.Command);
        }

        static float[] TouchDisc(float radius){
            const int segments=24;
            var polygon=new float[2*(segments+2)];
            polygon[0]=polygon[1]=radius;
            for(int i=0;i<=segments;i++){
                float angle=i*(2f*Mathf.PI/segments);
                polygon[2*i+2]=radius+Mathf.Cos(angle)*radius;
                polygon[2*i+3]=radius+Mathf.Sin(angle)*radius;
            }
            return polygon;
        }

        void TouchStick(Vector2 center,AndroidStick stick,string caption){
            Draw(new StageMark{x=center.x-StickRadius,y=center.y-StickRadius,w=2f*StickRadius,h=2f*StickRadius,
                paper=ButtonPaper,polygon=StickBase});
            Vector2 knob=center+Vector2.ClampMagnitude(stick.Offset,1f)*(StickRadius-StickKnobRadius);
            Draw(new StageMark{x=knob.x-StickKnobRadius,y=knob.y-StickKnobRadius,w=2f*StickKnobRadius,h=2f*StickKnobRadius,
                paper=stick.Finger.HasValue?TouchGold:TouchCream,polygon=StickKnob});
            Draw(new StageMark{x=center.x-48,y=center.y+StickRadius-20,w=96,h=20,
                paper=TouchInk,ink=TouchCream,size=15,text=caption});
        }

        void TouchButton(Rect area,string label,bool ready=true,bool active=false){
            Draw(new StageMark{x=area.x,y=area.y,w=area.width,h=area.height,paper=TouchSettings?TouchInk:ButtonPaper});
            Draw(new StageMark{x=area.x,y=area.y,w=area.width,h=4,paper=ready||active?TouchGold:"635243"});
            float width=area.width-12;
            int size=Mathf.Clamp((int)(width/(.8f*label.Length)),12,19);
            Draw(new StageMark{x=area.x+6,y=area.center.y-13,w=width,h=26,paper=active?TouchGold:TouchInk,
                ink=active?TouchInk:ready?TouchCream:TouchMuted,size=size,text=label});
        }
#endif
        void Resize()
        {
            Rect viewport=sceneCamera.targetTexture
                ?new Rect(0,0,sceneCamera.pixelWidth,sceneCamera.pixelHeight):sceneCamera.pixelRect;
            Rect visible=viewport;
#if UNITY_ANDROID && !UNITY_EDITOR
            // Keep the entire interface within the physical display's usable area.
            if(!sceneCamera.targetTexture){
                Rect safe=Screen.safeArea;
                var clipped=Rect.MinMaxRect(Mathf.Max(viewport.xMin,safe.xMin),Mathf.Max(viewport.yMin,safe.yMin),
                    Mathf.Min(viewport.xMax,safe.xMax),Mathf.Min(viewport.yMax,safe.yMax));
                if(clipped.width>0&&clipped.height>0)visible=clipped;
            }
#endif
            float nextScale = Mathf.Min(visible.width/1280f, visible.height/720f);
            var nextOffset=visible.center-viewport.center;
#if UNITY_ANDROID && !UNITY_EDITOR
            var orientation=Screen.orientation;
            if(scale>0&&(orientation!=touchOrientation||!Mathf.Approximately(scale,nextScale)||stageCenter!=visible.center))
                ResetAndroidControls(true);
            touchOrientation=orientation;
#endif
            if(Mathf.Approximately(scale,nextScale)&&stageCenter==visible.center&&stage.anchoredPosition==nextOffset)return;
            scale=nextScale;
            stageCenter=visible.center;
            stage.anchoredPosition=nextOffset;
            stage.localScale = Vector3.one * scale;
        }

        Vector2 Local(Vector2 point)
        {
            if(scale<=0)return new Vector2(-1,-1);
            return new Vector2(640 + (point.x-stageCenter.x)/scale, 360 - (point.y-stageCenter.y)/scale);
        }
        static bool OnCanvas(Vector2 p)=>p.x>=0&&p.x<1280&&p.y>=0&&p.y<720;
        string Hit(Vector2 local)
        {
            if(!OnCanvas(local))return null;
            var marks=renderFrame??session.Draw();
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
            foreach (var m in renderFrame??session.Draw()) Draw(m);
#if UNITY_ANDROID && !UNITY_EDITOR
            DrawAndroidTouchControls();
#endif
            renderFrame=null;
            if(unsaved!=null){
                Draw(new StageMark{x=365,y=548,w=550,h=42,paper="902517",ink="FFF0CD",size=19,
                    text="Прогресс не записан. Повторяем сохранение…"});
            }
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
                picture.material=printed.Contains(m.art)?printInk:null;
                picture.texture = texture;
                picture.uvRect = uv;
                picture.color = new Color(1,1,1,1-Mathf.Clamp01(m.transparency));
                return;
            }
            if(m.paper!=null){
                var paper = Layer(images,ref usedImages,m);
                paper.material=null;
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
