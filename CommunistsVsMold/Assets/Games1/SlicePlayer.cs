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
        // White UI paper can be emitted in one ordered mesh. Never cross a text or sprite boundary.
        internal struct PaperVertex { public Vector3 point; public Color32 ink; }
        List<PaperVertex> batch;
        public void ClearPaper(){
            if(batch==null||batch.Count==0)return;
            batch.Clear();SetVerticesDirty();
        }
        public void AddPaper(StageMark m, Color32 ink){
            batch??=new List<PaperVertex>(64);
            float a=m.angle*Mathf.Deg2Rad,c=Mathf.Cos(a),s=Mathf.Sin(a);
            var p=new Vector3(m.x,-m.y,0);
            var u=new Vector3(m.w*c,-m.w*s,0);
            var v=new Vector3(-m.h*s,-m.h*c,0);
            batch.Add(new PaperVertex{point=p,ink=ink});
            batch.Add(new PaperVertex{point=p+v,ink=ink});
            batch.Add(new PaperVertex{point=p+v+u,ink=ink});
            batch.Add(new PaperVertex{point=p+u,ink=ink});
            if(batch.Count==4)SetVerticesDirty();
        }
        public float[] Polygon {
            set { if(polygon!=value){polygon=value;SetVerticesDirty();} }
        }
        public float BlendLeft {
            set { if(blend!=value){blend=value;SetVerticesDirty();} }
        }
        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            if(batch!=null&&batch.Count>0){
                mesh.Clear();
                for(int i=0;i<batch.Count;i++)mesh.AddVert(batch[i].point,batch[i].ink,Vector2.zero);
                for(int i=0;i<batch.Count;i+=4){
                    mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i+2,i+3,i);
                }
                return;
            }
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
        CompetitiveMatch competition;
        CampaignData competitionData;
        SharedRaceWorld SharedRace=>session?.SharedRace;
        readonly StageLayers competitionLeft=new StageLayers(), competitionRight=new StageLayers(), competitionOverlay=new StageLayers();
#if ENABLE_INPUT_SYSTEM
        Gamepad competitionPad1,competitionPad2;
#endif
        const string LiveKey="games1.story.v1";
        string saveKey=LiveKey;
        string BackupPath=>System.IO.Path.Combine(Application.persistentDataPath,"games1.story.recovery");
        static bool DiskError(Exception e)=>e is System.IO.IOException or UnauthorizedAccessException or
            NotSupportedException or System.Security.Cryptography.CryptographicException;
        partial void ConfigureWindowsCheck();
        Vector2 cursor;
        bool tracking;
        readonly Dictionary<string,AudioClip> clips=new Dictionary<string,AudioClip>();
        bool waitNeutral,unfocused,holdAim;
        bool isolatedCheck=false;
        string unsaved;
        float retryAt;
        SliceGame packOwner;
        int picked=-1, grabColumn, grabRow;
        Vector2 pressPoint;
        string packLayout="";
        void CancelPackDrag(){
            if(packOwner!=null){packOwner.PackHover=packOwner.PackDrag=packOwner.PackTarget=-1;}
            picked=-1;
        }
        void BindPack(){
            if(game==packOwner)return;
            CancelPackDrag();packOwner=game;
            int reserve=game.Pack.Reserve,partner=game.Pack.Partner;
            if(packLayout.Length>0)game.Pack.Restore(packLayout);
            // A resumed chapter owns its pair, even if another run used the grid.
            game.Pack.SetPair(reserve,partner); // Even an empty pair belongs to this save.
        }
        void StorePack(){
            packLayout=game.Pack.Save();
            if(isolatedCheck)return;
            try{PlayerPrefs.SetString(saveKey+".pack",packLayout);PlayerPrefs.Save();}
            catch(PlayerPrefsException){Debug.LogWarning("Games1: раскладка сохранена только до выхода.");}
        }
        void PackPointer(Vector2 pos,bool down,bool held,bool pin,string key,ref string action){
            BindPack();
            if(session.Screen!=null||!game.InventoryOpen||key=="close"||key=="pause"||key=="bag"||key=="store"){
                if(picked>=0)action=null;
                CancelPackDrag();return;
            }
            game.SyncPack();
            int cell=SliceGame.GridCell(pos.x,pos.y);
            int hover=game.Pack.At(cell);
            game.PackHover=hover;
            if(pin&&hover>=0)game.PackPin=game.PackPin==hover?-1:hover;
            if(down&&hover>=0){
                picked=hover;pressPoint=pos;
                grabColumn=cell%10-game.Pack.Cell(picked)%10;
                grabRow=cell/10-game.Pack.Cell(picked)/10;
                game.PackPin=-1;
            }
            if(picked<0)return;
            action=null;
            if(game.Pack.Cell(picked)<0){CancelPackDrag();return;}
            if((pos-pressPoint).sqrMagnitude>36||game.PackDrag>=0){
                game.PackDrag=picked;
                game.PackX=pos.x;game.PackY=pos.y;
                int col=cell%10-grabColumn,row=cell/10-grabRow;
                game.PackTarget=cell>=0&&col>=0&&row>=0?row*10+col:-1;
            }
            if(held)return;
            if(game.PackDrag<0){
                if(hover==picked)action="pack:"+picked;
            }else if(picked<7&&pos.x>=692&&pos.x<806&&pos.y>=107&&pos.y<192){
                action="pack:"+picked;
            }else if(SliceGame.ReserveSlot(pos.x,pos.y)){
                game.TryAssignReserve(picked);
            }else if(game.Pack.Move(picked,game.PackTarget))StorePack();
            CancelPackDrag();
        }

        void OnApplicationFocus(bool focus){
            if(!focus)CancelPackDrag();
            if(!focus)ReleaseMenuCursor();
            if(SharedRace!=null){unfocused=!focus;if(!focus){SharedRace.Paused=true;if(music)music.Pause();}return;}
            if(competition!=null){unfocused=!focus;if(!focus)competition.Paused=true;return;}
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
            if(ambience)ambience.Pause();
            FlushSave(true);
        }
        void OnApplicationQuit(){
            ReleaseMenuCursor();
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
            if(SharedRace!=null)return;
            if(competition!=null)return;
            if(unsaved==null||!force&&Time.unscaledTime<retryAt)return;
            try{
                WriteProfile(unsaved,PlayerPrefs.Save);
                if(!isolatedCheck&&saveKey==LiveKey){
                    try{GameSession.MirrorProfile(BackupPath,unsaved);}
                    catch(Exception e) when(DiskError(e)){Debug.LogWarning("Games1: резервная копия профиля не обновилась.");}
                }
                unsaved=null;retryAt=0;
            }catch(PlayerPrefsException){
                if(retryAt==0)Debug.LogWarning("Games1: не удалось записать профиль.");
                retryAt=Time.unscaledTime+2;
            }
        }
        void WriteProfile(string candidate,Action persist){
            string previous=PlayerPrefs.HasKey(saveKey)?PlayerPrefs.GetString(saveKey):null;
            try{
                PlayerPrefs.SetString(saveKey,candidate);
                persist();
            }catch(PlayerPrefsException){
                // Save may fail after SetString has changed Unity's in-memory cache.
                // Keep the candidate for retry but prevent a later flush of the wrong slot.
                try{
                    if(previous==null)PlayerPrefs.DeleteKey(saveKey);
                    else PlayerPrefs.SetString(saveKey,previous);
                }catch(PlayerPrefsException){Debug.LogWarning("Games1: не удалось восстановить профиль в памяти.");}
                throw;
            }
        }
        Camera sceneCamera;
        Font font;
        sealed class StageLayers
        {
            public RectTransform Root;
            public readonly List<StageImage> Images=new List<StageImage>();
            public readonly List<Text> Labels=new List<Text>();
            public int UsedImages, UsedLabels;
            int visibleImages, visibleLabels;

            public void Begin()=>UsedImages=UsedLabels=0;
            public void End(){
                for(int i=UsedImages;i<visibleImages;i++)Images[i].enabled=false;
                for(int i=UsedLabels;i<visibleLabels;i++)Labels[i].enabled=false;
                visibleImages=UsedImages;
                visibleLabels=UsedLabels;
            }
            // Disabled pooled graphics otherwise keep Unity texture references alive.
            public void CollectLiveArt(HashSet<Texture> keep){
                for(int i=0;i<UsedImages;i++)if(Images[i].texture)keep.Add(Images[i].texture);
                for(int i=UsedImages;i<Images.Count;i++)Images[i].texture=null;
            }

        }
        readonly StageLayers stage=new StageLayers();
        static readonly StageMark SaveWarning=new StageMark{x=365,y=548,w=550,h=42,paper="902517",ink="FFF0CD",size=19,
            text="Прогресс не записан. Повторяем сохранение…"};
        float scale;
        Vector2 stageCenter;
        AudioSource effects, music, voice, ambience;
        string playingBed;
        void SyncAmbience(string name,bool spokenNow){
            if(name==null){
                if(playingBed!=null)ambience.Stop();
                playingBed=null;
                return;
            }
            if(playingBed!=name){
                if(playingBed!=null){
                    ambience.volume=Mathf.MoveTowards(ambience.volume,0,Time.unscaledDeltaTime*1.1f);
                    if(ambience.volume>.001f)return;
                }
                playingBed=name;
                ambience.clip=Resources.Load<AudioClip>(name);
                ambience.volume=0;
                if(ambience.clip)ambience.Play();
            }else if(!ambience.isPlaying)ambience.UnPause();
            float target=session.Volume*.01f*(session.EffectsVolume*.01f)*session.AirLevel(spokenNow);
            ambience.volume=Mathf.MoveTowards(ambience.volume,target,Time.unscaledDeltaTime*.5f);
        }
        string playingScore, spoken, playedReel;
        float duck=1, scoreMix=.4f, screamMixLeft;
        bool lowFx;
        List<StageMark> renderFrame;
        float wrapResume,bedResume;
        string interruptedBed;
        void SyncMusic(List<StageMark> frame){
            if(session.AudioPaused || session.Volume==0){
                voice.Pause();
                music.Pause();
                ambience.Pause();
                effects.Stop();
                return;
            }
            if(game.Flow.Campaign.Blackout){
                if(playingScore!=null||spoken!=null||playingBed!=null||effects.isPlaying){
                    effects.Stop();voice.Stop();music.Stop();ambience.Stop();
                    playingScore=spoken=playingBed=null;
                }
                return;
            }
            var line=session.VoiceFor(frame);
            // Combat captions come and go every few frames. They shouldn't restart
            // the same archive take or keep the music ducked for the entire fight.
            string reel=session.Archive;
            if(reel==null)playedReel=null;
            else if(line==null&&spoken==reel)line=reel;
            else if(line==reel){
                if(playedReel==reel&&spoken!=reel)line=null;
                else playedReel=reel;
            }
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
            if(session.EffectsVolume>0&&session.Audio?.Contains("g1_fx_wilhelm")==true)screamMixLeft=1.15f;
            else screamMixLeft=Mathf.Max(0,screamMixLeft-Time.unscaledDeltaTime);
            float targetGain=audible?.22f:screamMixLeft>0?.48f:1f;
            duck=Mathf.MoveTowards(duck,targetGain,Time.unscaledDeltaTime*(targetGain<duck?22:1.75f));
            scoreMix=Mathf.MoveTowards(scoreMix,session.ScoreGain,Time.unscaledDeltaTime*1.1f);
            effects.volume=session.Volume*.01f*(session.EffectsVolume*.01f);
            if(session.Audio!=null&&session.Volume>0&&!session.AudioPaused)foreach(string cue in session.Audio.Split(',')){
                if(!clips.TryGetValue(cue,out var clip))clips[cue]=clip=Resources.Load<AudioClip>(cue);
                if(clip)effects.PlayOneShot(clip, session.EffectGain(cue,audible));
            }
            SyncAmbience(session.AmbientBed,audible);
            string track=session.Music;
            music.volume=session.Volume*.01f*(session.MusicVolume*.01f)*scoreMix*duck;
            if(track==null){
                if(game.Id=="01.11"&&game.Beat==0||game.Id==SliceFlow.Shawarma&&(game.Lost||game.ShawarmaWon)){music.Stop();playingScore=null;}
                else if(music.isPlaying)music.Pause();
                return;
            }
            if(track!=playingScore){
                bool overlay=track=="g1_rock"&&game.WrapBeat>0;
                if(overlay){interruptedBed=playingScore;bedResume=music.clip?music.time:0;}
                else if(playingScore=="g1_rock"&&music.clip)wrapResume=music.time;
                float resume=overlay?wrapResume:track==interruptedBed?bedResume:0;
                if(!overlay)interruptedBed=null;
                playingScore=track;
                music.clip=Resources.Load<AudioClip>(track);
                if(music.clip){
                    if(resume>0&&resume<music.clip.length-.05f)music.time=resume;
                    music.Play();
                }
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
        // Experiment, off by default. Windows A/B uses -games1-art-cache;
        // a separate Android test build can set G1_CHAPTER_ART_CACHE.
        bool chapterArtCache, artProfile;
        int artChapter=-1,artBoundary;
        AsyncOperation artSweep;
        bool artSweepPending;
        readonly HashSet<Texture> liveArt=new HashSet<Texture>();
        readonly List<string> staleArt=new List<string>();
        readonly float[] artFrameMs=new float[120];
        int artFrameCount,profileChapter=-1;
        void ConfigureArtExperiment(){
            var args=System.Environment.GetCommandLineArgs();
            chapterArtCache=System.Array.IndexOf(args,"-games1-art-cache")>=0;
            artProfile=System.Array.IndexOf(args,"-games1-art-profile")>=0;
#if G1_CHAPTER_ART_CACHE
            chapterArtCache=true;
#endif
#if G1_ART_PROFILE
            artProfile=true;
#endif
        }
        void MaintainChapterArt(){
            if(!chapterArtCache)return;
            // Run after the new frame is drawn: preserve anything used by its
            // graphics, including menu/cut transitions and shared art.
            if(session.Screen!=null||artChapter==game.Chapter)return;
            if(artChapter!=-1){
                artBoundary++;
                liveArt.Clear();staleArt.Clear();
                stage.CollectLiveArt(liveArt);
#if UNITY_ANDROID && !UNITY_EDITOR
                touchLayers.CollectLiveArt(liveArt);
#endif
                foreach(var pair in art)if(!pair.Value||!liveArt.Contains(pair.Value))staleArt.Add(pair.Key);
                foreach(string name in staleArt)art.Remove(name);
                liveArt.Clear();
                // Ask Unity to unload unused assets (not an individual asset
                // that could still be shared with another scene or preview).
                if(staleArt.Count>0)artSweepPending=true;
                if(artProfile)Debug.Log($"G1ART trim chapter={game.Chapter} boundary={artBoundary} removed={staleArt.Count} kept={art.Count}");
                staleArt.Clear();
                // Starting an unload can hitch. If the previous operation is
                // still busy, retain the request until ANOTHER chapter boundary,
                // never start a second sweep later in the middle of combat.
                if(artSweepPending){
                    if(artSweep==null||artSweep.isDone){
                        artSweepPending=false;artSweep=Resources.UnloadUnusedAssets();
                        if(artProfile)Debug.Log($"G1ART sweep chapter={game.Chapter} boundary={artBoundary} state=started");
                    }else if(artProfile)Debug.Log($"G1ART sweep chapter={game.Chapter} boundary={artBoundary} state=deferred");
                }
            }
            artChapter=game.Chapter;
        }
        void SampleArtProfile(){
            if(!artProfile)return;
            if(profileChapter!=game.Chapter){profileChapter=game.Chapter;artFrameCount=0;}
            artFrameMs[artFrameCount++]=Time.unscaledDeltaTime*1000f;
            if(artFrameCount<artFrameMs.Length)return;
            artFrameCount=0;System.Array.Sort(artFrameMs);
            long cachedBytes=0;
            foreach(var pair in art)if(pair.Value)cachedBytes+=UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(pair.Value);
            Debug.Log(System.FormattableString.Invariant($"G1ART sample chapter={game.Chapter} scene={game.Id} cache={chapterArtCache} textures={art.Count} cached_native_bytes={cachedBytes} unity_allocated_bytes={UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong()} median_ms={artFrameMs[59]:F3} p95_ms={artFrameMs[113]:F3} max_ms={artFrameMs[119]:F3} sweep={artSweep!=null&&!artSweep.isDone}"));
        }

        readonly Dictionary<string,Color> colors=new Dictionary<string,Color>();
        static readonly HashSet<string> printed=new HashSet<string>(
            "action arms bellows bender boutprints caravan cloudpants racers workers workers_run carry courier iskriapeople g1kit g1inventory g1specialists newfoes newfoes_pass newfoes_step newfoes_attack enemycast enemywalk foes fungus hudfaces hudimpact ibrahim inspector shaurmator slide366 props366 food366 decks366 hood366 maxim minitrain moldlenin moldrest moldrun moldswing medusa northcast hoodmove hoodalt officer poses reactions run rushlong rushshort rushside shawarma feast326 sleep snapjaw squarecast stationcast stationwalk torso whitecoat whitewalk".Split(' '));
        Material printInk;
        void OnDestroy(){
            ReleaseMenuCursor();

            if(printInk)Destroy(printInk);
        }
#if UNITY_ANDROID && !UNITY_EDITOR && ENABLE_LEGACY_INPUT_MANAGER
        bool? previousTouchMouseSimulation;
        void OnEnable(){
            previousTouchMouseSimulation=Input.simulateMouseWithTouches;
            Input.simulateMouseWithTouches=false;
        }
#endif
        void OnDisable(){
            ReleaseMenuCursor();
#if UNITY_ANDROID && !UNITY_EDITOR
            ResetAndroidControls(true);
#endif
#if UNITY_ANDROID && !UNITY_EDITOR && ENABLE_LEGACY_INPUT_MANAGER
            if(previousTouchMouseSimulation.HasValue){
                Input.simulateMouseWithTouches=previousTouchMouseSimulation.Value;
                previousTouchMouseSimulation=null;
            }
#endif
        }
        void Awake(){
            // Resolve the manual test profile before ANY preference access and
            // before configuring the automated Windows check. Invalid requests
            // never create a session or fall through to the ordinary save.
            var launchArgs=System.Environment.GetCommandLineArgs();
            if(!ManualTestProfile.TryResolve(launchArgs,out var manualSuffix,out var profileError)){
                Debug.LogError("G1MANUAL "+profileError);enabled=false;Application.Quit(2);return;
            }
            if(!CompetitiveMatch.TryLaunch(launchArgs,manualSuffix!=null,out var competitiveLaunch)){
                Debug.LogError("G1COMPETITIVE requires a single flag, without a manual or automated profile");enabled=false;Application.Quit(2);return;
            }
            if(!SharedRaceWorld.TryLaunch(launchArgs,manualSuffix!=null,competitiveLaunch,out var sharedLaunch)){
                Debug.LogError("G1SHARED invalid launch or conflicting profile/mode");enabled=false;Application.Quit(2);return;
            }
#if !(UNITY_STANDALONE_WIN && !UNITY_EDITOR && ENABLE_INPUT_SYSTEM)
            if(sharedLaunch){Debug.LogError("G1SHARED requires the Windows Input System player");enabled=false;Application.Quit(2);return;}
            if(competitiveLaunch){Debug.LogError("G1COMPETITIVE requires the Windows Input System player");enabled=false;Application.Quit(2);return;}
#endif
            if(manualSuffix!=null){
#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
                saveKey+=manualSuffix;
                Time.captureFramerate=0;
                Debug.Log("G1MANUAL isolated profile, manual controls, captureFramerate=0");
#else
                Debug.LogError("G1MANUAL supported only in the Windows player");enabled=false;Application.Quit(2);return;
#endif
            }
            ConfigureArtExperiment();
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
            var data=JsonUtility.FromJson<CampaignData>(file.text);
            if(sharedLaunch){
                competitionData=data;session=GameSession.StartSharedRace(data);Time.captureFramerate=0;
#if ENABLE_INPUT_SYSTEM
                if(Gamepad.all.Count>0)competitionPad1=Gamepad.all[0];
                if(Gamepad.all.Count>1)competitionPad2=Gamepad.all[1];
#endif
                Debug.Log("G1SHARED one wagon arcade world, two heroes, no profile access");
            }else if(competitiveLaunch){
                competitionData=data;competition=new CompetitiveMatch(data);Time.captureFramerate=0;
#if ENABLE_INPUT_SYSTEM
                if(Gamepad.all.Count>0)competitionPad1=Gamepad.all[0];
                if(Gamepad.all.Count>1)competitionPad2=Gamepad.all[1];
#endif
                Debug.Log("G1COMPETITIVE local two-world race, no profile access");
            }else{
                if(manualSuffix==null)ConfigureWindowsCheck();
                string profile=PlayerPrefs.GetString(saveKey);
#if UNITY_EDITOR
                if(UnityEditor.SessionState.GetBool("G1.Batch",false)){profile=null;isolatedCheck=true;}
#endif
                if(!isolatedCheck&&saveKey==LiveKey){
                    try{
                        string recovered=GameSession.RecoverProfile(profile,BackupPath);
                        if(recovered!=profile){
                            profile=unsaved=recovered;
                            Debug.Log("Games1: профиль восстановлен из последней полной записи.");
                        }
                    }catch(Exception e) when(DiskError(e)){Debug.LogWarning("Games1: резервная копия недоступна.");}
                }
                if(!isolatedCheck)packLayout=PlayerPrefs.GetString(saveKey+".pack","");
                session=new GameSession(data,profile);
                lowFx=!isolatedCheck&&PlayerPrefs.GetInt(saveKey+".effectsLite",Application.isMobilePlatform?1:0)!=0;
                session.LightEffects=lowFx;
                game=session.Game;
            }
            effects=gameObject.AddComponent<AudioSource>();
            effects.playOnAwake=false;
            effects.volume=.43f;
            voice=gameObject.AddComponent<AudioSource>();
            voice.playOnAwake=false;
            music=gameObject.AddComponent<AudioSource>();
            music.playOnAwake=false;music.loop=true;
            ambience=gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake=false;ambience.loop=true;ambience.volume=0;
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
            stage.Root=new GameObject("Stage",typeof(RectTransform),typeof(RectMask2D)).GetComponent<RectTransform>();
            stage.Root.SetParent(canvas.transform,false);
            stage.Root.sizeDelta=new Vector2(1280,720);
            if(competition!=null){
                SetupCompetitionLayer(competitionLeft,"Player 1",8,138,.4875f,true);
                SetupCompetitionLayer(competitionRight,"Player 2",648,138,.4875f,true);
                SetupCompetitionLayer(competitionOverlay,"Competition scoreboard",0,0,1,false);
            }
#if UNITY_ANDROID && !UNITY_EDITOR
            touchLayers.Root=new GameObject("Touch Controls",typeof(RectTransform)).GetComponent<RectTransform>();
            touchLayers.Root.SetParent(canvas.transform,false);
            touchLayers.Root.sizeDelta=stage.Root.sizeDelta;
#endif
            Resize();
        }
        void Update(){
            if(unfocused)return;
            if(SharedRace!=null){Resize();UpdateSharedRace();return;}
            if(competition!=null){Resize();UpdateCompetition();return;}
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
                // Resolve the bound jump before F and the rest of the alphabet.
                // Holding fire must not consume the only jump edge at a broken lip.
                if(key==null&&(KeyboardSpace()||session.CanAim&&!session.Binding&&PressLetter(session.Bindings[2])))key="jump";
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
            fire=k!=null&&!session.Binding&&PressLetter(session.FireKey);
            fireHeld=k!=null&&!session.Binding&&HeldLetter(session.FireKey);
            runHeld=k!=null&&!session.Binding&&HeldLetter(session.Bindings[4]);
            mouseHeld=mouse!=null&&mouse.leftButton.isPressed;
#elif ENABLE_LEGACY_INPUT_MANAGER
            fireHeld=!session.Binding&&HeldLetter(session.FireKey);
            runHeld=!session.Binding&&HeldLetter(session.Bindings[4]);
            mouseHeld=Input.GetMouseButton(0);
            point=Input.mousePosition;click=Input.GetMouseButtonDown(0);fire=!session.Binding&&PressLetter(session.FireKey);
#endif
            BindPack();
            int oldReserve=game.Pack.Reserve, oldPartner=game.Pack.Partner;
            bool touchInput=false;
#if UNITY_ANDROID && !UNITY_EDITOR
            touchInput=SampleAndroidTouch(ref axis,ref key,ref runHeld,ref fireHeld,click||fire,
                out var touchAim,out var touchAction);
            // A mouse press suppressed during touch must be released before mouse input resumes.
            touchInput|=androidMouseBlocked;
            if(touchInput){
                androidMouseBlocked=mouseHeld;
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
            bool pin=false;float wheel=0;
#if ENABLE_INPUT_SYSTEM
            pin=mouse!=null&&mouse.rightButton.wasPressedThisFrame;
            if(mouse!=null)wheel=mouse.scroll.ReadValue().y;
#elif ENABLE_LEGACY_INPUT_MANAGER
            pin=Input.GetMouseButtonDown(1);wheel=Input.mouseScrollDelta.y;
#endif
            if(!touchInput)PackPointer(local,click,mouseHeld,pin,key,ref action);
            if(wheel!=0&&inside&&!touchInput&&!mouseHeld&&!click&&key==null&&session.Screen==null)
                action=game.WheelGear(wheel<0?1:-1);
            if(click)holdAim=action=="aim";
            if(action!=null&&action.StartsWith("quick:",StringComparison.Ordinal)){
                tracking=holdAim=fireHeld=false;
                if(key=="fire")key=null;
            }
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
                pointer=true;
                if(fireTouchActive){aimHeld=true;action="aim";}
                right=Vector2.zero;
                session.MouseMoved();
            }
            string touchScene=game.Id;
            string touchScreen=session.Screen;
            int touchAttempt=game.Attempt;
            bool touchWasGameplay=session.CanAim, touchWasRoad=game.OnRoad, touchWasMounted=game.Mounted;
            bool touchWasPanel=game.PanelOpen, touchWasInventory=game.InventoryOpen;
#endif

            if(moved)session.MouseMoved();
            session.Frame(Time.deltaTime,axis,key,action,local.x,local.y,pointer,
                mask,left.x,-left.y,right.x,-right.y,runHeld,fireHeld,aimHeld);
            if(game==session.Game&&(oldReserve!=game.Pack.Reserve||oldPartner!=game.Pack.Partner))StorePack();
#if UNITY_ANDROID && !UNITY_EDITOR
            if(touchWasGameplay!=session.CanAim||touchScreen!=session.Screen||game!=session.Game||
                touchScene!=session.Game.Id||touchAttempt!=session.Game.Attempt||touchWasRoad!=session.Game.OnRoad||
                touchWasMounted!=session.Game.Mounted||touchWasPanel!=session.Game.PanelOpen||
                touchWasInventory!=session.Game.InventoryOpen)ResetAndroidControls(androidTouchDown);
#endif
            game=session.Game;
            if(SharedRace!=null){
                ReleaseMenuCursor();renderFrame=null;
                BeginSquareAudio();
                return;
            }

#if UNITY_ANDROID && !UNITY_EDITOR
            if(session.CanAim)LayoutAndroidButtons();
#endif
            if(lowFx!=session.LightEffects&&!isolatedCheck){
                lowFx=session.LightEffects;
                PlayerPrefs.SetInt(saveKey+".effectsLite",lowFx?1:0);
            }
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
        const float UpperRow=296, PrimaryRow=411, LowerRow=524, MainButtonHeight=98, LowerButtonHeight=94;
        const float PadWidth=124, PadPitch=144, ControlGap=8, ButtonScaleStep=.09f;
        const string TouchKey="games1.touch.";
        const string TouchInk="211D19", TouchCream="F6E7C4", TouchGold="E5AC4A", TouchMuted="A99B82";
        readonly int[] layout=new int[4];
        float StickRadius=>56f*ButtonScale;
        float StickKnobRadius=>23f*ButtonScale;
        float ButtonScale=>1f+ButtonScaleStep*(layout[0]-1);
        float Raise=>layout[1]*18f;
        float Sensitivity=>1f+.3f*(layout[3]-1);
        string ButtonPaper=>layout[2]==0?"211D1959":layout[2]==1?"211D19AE":"211D19EC";
        float[] StickBase,StickKnob;
        readonly StageLayers touchLayers=new StageLayers();
        float touchSideSpace;
        float BankX(bool right,float inset)=>right?1280+touchSideSpace-inset:inset-touchSideSpace;
        Rect StickArea(bool right){
            // Reserve the first two columns and start below the largest primary-row button.
            const float inset=16, width=272, height=126;
            float y=PrimaryRow-Raise+MainButtonHeight*(1f+ButtonScaleStep)/2+ControlGap;
            return new Rect(BankX(right,inset)-(right?width:0),y,width,height);
        }
        Rect PadRect(bool right,int col,float y,float height){
            float w=PadWidth*ButtonScale,h=height*ButtonScale;
            return new Rect(BankX(right,84+PadPitch*col)-w/2,y-Raise-h/2,w,h);
        }
        Rect RunButton=>PadRect(false,0,UpperRow,MainButtonHeight);
        Rect FireButton=>PadRect(true,0,PrimaryRow,MainButtonHeight);
        bool TouchSettings=>session.Screen=="pause"||session.Screen=="chapterPause"||session.Screen=="matchPause";
        static Rect OptionRect(int i)=>new Rect(26,212+76*i,272,62);
        readonly string[] touchOptions=new string[4];

        struct AndroidButton
        {
            public Rect Area;
            public string Command, Label;
            public bool Ready, Active;
        }

        struct AndroidCommand
        {
            public string Action;
            public bool StageTap;
        }

        readonly List<AndroidButton> androidButtons=new List<AndroidButton>(13);
        void LayoutAndroidButtons(){
            androidButtons.Clear();
            void Add(bool right,int col,float y,string command,string label,bool ready=true,bool active=false){
                androidButtons.Add(new AndroidButton{Area=PadRect(right,col,y,y==LowerRow?LowerButtonHeight:MainButtonHeight),Command=command,
                    Label=label,Ready=ready,Active=active});
            }
            // This order breaks ties between buttons pressed in the same frame.
            Add(false,2,UpperRow,"pause","ПАУЗА");
            if(game.PounceLearned)Add(false,1,PrimaryRow,"pounce","НАСКОК",game.CanPounce);
            Add(true,1,PrimaryRow,"quickWater","КИПЯТОК",game.BagAvailable&&game.Drinks>0&&game.Life<game.MaxLife);
            Add(true,2,PrimaryRow,"slide",game.CanDrop?"СПУСК":"ПОДКАТ",game.CanSlide||game.CanDrop,game.Sliding);
            Add(false,0,PrimaryRow,"jump","ПРЫЖОК",!session.InPractice);
            Add(false,1,UpperRow,"dash","РЫВОК",game.CanDash,game.Dashing);
            Add(true,2,UpperRow,"turbo",game.CanSnap?"КРОКОДИЛ":game.CanBounce?"ПОДСКОК":"ГРИБ",
                active:game.Mushroom||game.AutoMold);
            bool canSwitch=game.CanSwitch&&(game.Id!="02.06"||game.Beat>0)&&game.Id!="03.11"&&game.Id!="03.14";
            Add(true,0,UpperRow,"switch","СМЕНА",canSwitch,game.Switching);
            Add(true,1,UpperRow,"reload",game.Reloading?"ЗАРЯЖАЮ":"ЗАРЯДИТЬ",game.CanReload,game.Reloading);
            if(game.MoonshineUnlocked)
                Add(true,1,LowerRow,"quickMoon","САМОГОНКА",game.CanDrinkMoon,game.PreferMoon);
            Add(true,2,LowerRow,game.Tempted?"deal":"secret",game.Tempted?"ПРЕМИЯ":"ДЕЙСТВИЕ");
            Add(false,2,PrimaryRow,"bag","РЮКЗАК",game.BagAvailable);
            Add(false,2,LowerRow,"stats",game.Points>0?"НАВЫКИ +":"НАВЫКИ",game.CanInspect);
        }

        void LoadLayout(){
            for(int i=0;i<layout.Length;i++)
                layout[i]=Mathf.Clamp(PlayerPrefs.GetInt(TouchKey+i,i==1?0:1),0,2);
            RefreshStickDiscs();
            for(int i=0;i<touchOptions.Length;i++)RefreshTouchOption(i);
        }
        void RefreshStickDiscs(){
            StickBase=TouchDisc(StickRadius);
            StickKnob=TouchDisc(StickKnobRadius);
        }
        void RefreshTouchOption(int i){
            touchOptions[i]=i switch {
                0=>"РАЗМЕР   "+Mathf.RoundToInt(ButtonScale*100)+"%",
                1=>"ВЫСОТА   "+(layout[1]+1)+" / 3",
                2=>"ВИДИМОСТЬ   "+(layout[2]+1)+" / 3",
                _=>"ЧУВСТВИТЕЛЬНОСТЬ   "+Mathf.RoundToInt(Sensitivity*100)+"%"
            };
        }
        bool ChangeLayout(Vector2 tap){
            for(int i=0;i<layout.Length;i++){
                if(!OptionRect(i).Contains(tap))continue;
                layout[i]=(layout[i]+1)%3;
                try{
                    PlayerPrefs.SetInt(TouchKey+i,layout[i]);
                    PlayerPrefs.Save();
                }catch(PlayerPrefsException){
                    Debug.LogWarning("Games1: не удалось записать настройки сенсорного управления.");
                }
                if(i==0)RefreshStickDiscs();
                RefreshTouchOption(i);
                ResetAndroidControls(androidTouchDown);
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

        readonly List<AndroidContact> androidContacts=new List<AndroidContact>(10);
#if !ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
        HashSet<int> legacySafeFingers=new HashSet<int>(), nextLegacySafeFingers=new HashSet<int>();
#endif
        readonly HashSet<int> claimedAndroidContacts=new HashSet<int>();
        readonly Queue<AndroidCommand> touchCommands=new Queue<AndroidCommand>(16);
        AndroidStick moveStick, aimStick;
        int? runFinger, fireFinger;
        Vector2 lastTouchAim;
        bool jumpLatched, runTouchActive, fireTouchActive;
        bool androidPaused, waitTouchNeutral, androidTouchDown, androidMouseBlocked;
        ScreenOrientation touchOrientation;
        Rect touchViewport, touchVisible;
        string touchButtonCommand;
        int touchOption=-1;
        float touchFeedbackUntil;

        bool compareGesture;
        int? packFinger;
        float packPressedAt;
        void ResetAndroidControls(bool waitForRelease){
            CancelPackDrag();
            packFinger=null;compareGesture=false;
            moveStick=aimStick=default;
            runFinger=fireFinger=null;
            jumpLatched=runTouchActive=fireTouchActive=false;
            lastTouchAim=Vector2.zero;
            touchCommands.Clear();
            touchButtonCommand=null;
            touchOption=-1;
#if !ENABLE_INPUT_SYSTEM && ENABLE_LEGACY_INPUT_MANAGER
            legacySafeFingers.Clear();
            nextLegacySafeFingers.Clear();
#endif
            waitTouchNeutral|=waitForRelease;
        }

        void OnApplicationPause(bool paused){
            androidPaused=paused;
            if(paused)SuspendPlayer();
        }

        bool ReadAndroidContacts(out bool down,out bool pressed){
            androidContacts.Clear();
            bool touched=false;
            down=pressed=false;
#if ENABLE_INPUT_SYSTEM
            var screen=Touchscreen.current;
            if(screen==null)return false;
            foreach(var touch in screen.touches){
                var phase=touch.phase.ReadValue();
                bool began=touch.press.wasPressedThisFrame;
                bool released=touch.press.wasReleasedThisFrame;
                bool held=phase==UnityEngine.InputSystem.TouchPhase.Began||phase==UnityEngine.InputSystem.TouchPhase.Moved||
                    phase==UnityEngine.InputSystem.TouchPhase.Stationary;
                // Terminal phases can remain in their slot. Only current edges
                // count as input, and cancellation never reaches the inventory.
                if(!held&&!began&&!released)continue;
                touched=true;
                if(phase==UnityEngine.InputSystem.TouchPhase.None||
                    phase==UnityEngine.InputSystem.TouchPhase.Canceled)continue;
                int id=touch.touchId.ReadValue();
                if(!held&&!began&&packFinger!=id)continue;
                down|=held;
                Vector2 start=touch.startPosition.ReadValue();
                if(!touchVisible.Contains(start))continue;
                pressed|=began;
                androidContacts.Add(new AndroidContact{
                    Id=id,Began=began,Down=held,
                    Position=Local(touch.position.ReadValue()),
                    Start=Local(start)
                });
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            // Legacy reports the current position only. Keep safe starts while
            // their contacts are present, including when a finger leaves the safe area.
            nextLegacySafeFingers.Clear();
            for(int i=0;i<Input.touchCount;i++){
                var touch=Input.GetTouch(i);
                touched=true;
                if(touch.phase==UnityEngine.TouchPhase.Canceled)continue;
                bool held=touch.phase!=UnityEngine.TouchPhase.Ended;
                int id=touch.fingerId;
                if(!held&&packFinger!=id)continue;
                down|=held;
                bool began=touch.phase==UnityEngine.TouchPhase.Began;
                if(!(began?touchVisible.Contains(touch.position):legacySafeFingers.Contains(id)))continue;
                if(held)nextLegacySafeFingers.Add(id);
                pressed|=began;
                Vector2 local=Local(touch.position);
                androidContacts.Add(new AndroidContact{
                    Id=id,Began=began,Down=held,Position=local,Start=local
                });
            }
            var previousSafeFingers=legacySafeFingers;
            legacySafeFingers=nextLegacySafeFingers;
            nextLegacySafeFingers=previousSafeFingers;
#endif
            return touched;
        }

        bool ReadAndroidControl(Rect area,ref int? finger,out AndroidContact contact,out bool captured){
            captured=false;
            if(finger.HasValue){
                foreach(var candidate in androidContacts){
                    if(!candidate.Down||candidate.Id!=finger.Value||candidate.Began||
                        !claimedAndroidContacts.Add(candidate.Id))continue;
                    contact=candidate;
                    return true;
                }
                finger=null;
            }
            // A finger can acquire a control only where it began.
            foreach(var candidate in androidContacts){
                if(!candidate.Down||!candidate.Began||!area.Contains(candidate.Start)||
                    !claimedAndroidContacts.Add(candidate.Id))continue;
                finger=candidate.Id;
                contact=candidate;
                captured=true;
                return true;
            }
            contact=default;
            return false;
        }

        bool ReadAndroidStick(Rect area,ref AndroidStick stick,out bool captured){
            // A stick retains its finger until release, even beyond the initial pad.
            if(!ReadAndroidControl(area,ref stick.Finger,out var contact,out captured)){
                stick=default;
                return false;
            }
            if(captured)stick.Origin=contact.Start;
            stick.Offset=(contact.Position-stick.Origin)*Sensitivity/(68f*ButtonScale);
            return true;
        }

        bool AndroidButtonPressed(Rect area){
            foreach(var contact in androidContacts)
                if(contact.Began&&area.Contains(contact.Start)&&claimedAndroidContacts.Add(contact.Id))return true;
            return false;
        }

        bool SampleAndroidTouch(ref int axis,ref string key,ref bool runHeld,ref bool fireHeld,bool physicalAction,
            out Vector2 aim,out string action){
            aim=Vector2.zero;
            action=null;
            claimedAndroidContacts.Clear();
            bool wasDown=androidTouchDown;
            bool touched=ReadAndroidContacts(out androidTouchDown,out bool pressed);
            if(waitTouchNeutral){
                waitTouchNeutral=androidTouchDown;
                // The neutralizing frame also consumes synthetic mouse events from
                // the old contact, including the first frame after a focus change.
                return true;
            }
            if(touched&&!packFinger.HasValue&&!compareGesture&&picked>=0)CancelPackDrag();
            int comparisonFingers=0;
            if(session.Screen==null&&game.InventoryOpen){
                foreach(var touch in androidContacts)
                    if(touch.Down)comparisonFingers++;
            }
            if(comparisonFingers>1){
                // The first finger fixes the left comparison card. The second previews,
                // never buys, sells, drops or equips. Consume both releases as well.
                if(!compareGesture){
                    int first=-1;
                    foreach(var touch in androidContacts){
                        if(!touch.Down)continue;
                        if(touch.Id==packFinger&&!touch.Began){first=picked;break;}
                        if(first<0&&touch.Began)
                            first=game.Pack.At(SliceGame.GridCell(touch.Start.x,touch.Start.y));
                    }
                    CancelPackDrag();packFinger=null;compareGesture=true;
                    if(first>=0)game.PackPin=first;
                }
                game.PackHover=-1;
                foreach(var touch in androidContacts){
                    if(!touch.Down)continue;
                    int preview=game.Pack.At(SliceGame.GridCell(touch.Position.x,touch.Position.y));
                    if(preview>=0&&preview!=game.PackPin){game.PackHover=preview;break;}
                }
                key=null;action=null;return true;
            }
            if(compareGesture){
                if(comparisonFingers==0){compareGesture=false;game.PackHover=-1;}
                key=null;action=null;return true;
            }
            if(packFinger.HasValue){
                foreach(var finger in androidContacts){
                    if(finger.Id!=packFinger||finger.Began)continue;
                    if(!game.InventoryOpen||session.Screen!=null)break;
                    Vector2 at=finger.Position;
                    float slop=12f*ButtonScale;
                    if((at-pressPoint).sqrMagnitude<slop*slop&&game.PackDrag<0)at=pressPoint;
                    if(!OnCanvas(at)&&!finger.Down){CancelPackDrag();packFinger=null;return true;}
                    if(picked>=0&&game.PackDrag<0&&at==pressPoint&&Time.unscaledTime-packPressedAt>=.42f){
                        int pinned=picked;
                        CancelPackDrag();game.PackPin=game.PackPin==pinned?-1:pinned;
                        packFinger=null;
                        return true;
                    }
                    PackPointer(at,false,finger.Down,false,key,ref action);
                    if(!finger.Down||picked<0)packFinger=null;
                    return true;
                }
                // Cancellation or focus loss must never turn into a drop or sale.
                CancelPackDrag();packFinger=null;return true;
            }
            if(!session.CanAim){
                foreach(var contact in androidContacts){
                    if(!contact.Began||!OnCanvas(contact.Start))continue;
                    if(TouchSettings&&ChangeLayout(contact.Start))break;
                    action=Hit(contact.Start);
                    if(session.Screen==null&&game.InventoryOpen&&SliceGame.GridCell(contact.Start.x,contact.Start.y)>=0){
                        PackPointer(contact.Start,true,contact.Down,false,key,ref action);
                        if(contact.Down&&picked>=0){packFinger=contact.Id;packPressedAt=Time.unscaledTime;}
                        return true;
                    }
                    if(action!=null)break;
                }
                return touched||wasDown;
            }

            Rect moveArea=StickArea(false), aimArea=StickArea(true);
            Rect runButton=RunButton, fireButton=FireButton;
            bool stickJump=false;
            if(ReadAndroidStick(moveArea,ref moveStick,out bool captured)){
                if(captured)jumpLatched=false;
                float horizontal=moveStick.Offset.x;
                axis=Mathf.Abs(horizontal)>StickDeadZone?Math.Sign(horizontal):0;
                float up=-moveStick.Offset.y;
                if(up<=JumpReset)jumpLatched=false;
                else if(up>=JumpThreshold&&!jumpLatched)jumpLatched=stickJump=true;
            }else jumpLatched=false;

            if(ReadAndroidStick(aimArea,ref aimStick,out _)&&aimStick.Offset.sqrMagnitude>StickDeadZone*StickDeadZone)
                aim=lastTouchAim=aimStick.Offset.normalized;
            runTouchActive=ReadAndroidControl(runButton,ref runFinger,out _,out _);
            fireTouchActive=ReadAndroidControl(fireButton,ref fireFinger,out _,out _);
            if(game.Mounted)fireHeld|=runTouchActive;
            else runHeld|=runTouchActive;
            if(fireTouchActive)
                aim=lastTouchAim!=Vector2.zero?lastTouchAim:new Vector2(axis!=0?axis:game.Facing,0);

            if(pressed||stickJump)QueueAndroidButtons(pressed,stickJump);
            if(pressed)QueueAndroidStageTaps(moveArea,aimArea,runButton,fireButton);
            if(key==null&&(!physicalAction||touched)&&touchCommands.Count>0){
                var command=touchCommands.Dequeue();
                if(command.StageTap){
                    if(aim==Vector2.zero&&!fireTouchActive)action=command.Action;
                }else key=command.Action;
                if(!command.StageTap){
                    touchButtonCommand=command.Action;
                    touchFeedbackUntil=Time.unscaledTime+.15f;
                }
            }
            return touched||wasDown;
        }

        void QueueAndroidButtons(bool pressed,bool stickJump){
            foreach(var button in androidButtons){
                if(touchCommands.Count<12&&button.Ready&&((pressed&&AndroidButtonPressed(button.Area))||(stickJump&&button.Command=="jump")))
                    touchCommands.Enqueue(new AndroidCommand{Action=button.Command});
            }
        }

        void QueueAndroidStageTaps(Rect moveArea,Rect aimArea,Rect runButton,Rect fireButton){
            foreach(var contact in androidContacts){
                Vector2 start=contact.Start;
                if(!contact.Began||claimedAndroidContacts.Contains(contact.Id)||!OnCanvas(start)||
                    moveArea.Contains(start)||aimArea.Contains(start)||
                    runButton.Contains(start)||fireButton.Contains(start))continue;
                bool overButton=false;
                foreach(var button in androidButtons)overButton|=button.Area.Contains(start);
                if(overButton)continue;
                string hit=Hit(start);
                if(touchCommands.Count<12&&hit!=null&&hit!="aim"&&hit!="panel")touchCommands.Enqueue(new AndroidCommand{Action=hit,StageTap=true});
            }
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
            bool feedback=Time.unscaledTime<touchFeedbackUntil;
            if(TouchSettings){
                for(int i=0;i<touchOptions.Length;i++)
                    TouchButton(OptionRect(i),touchOptions[i],active:feedback&&touchOption==i);
                return;
            }
            if(!session.CanAim)return;
            TouchStick(StickArea(false).center,moveStick,"ДВИЖЕНИЕ");
            TouchStick(StickArea(true).center,aimStick,"ПРИЦЕЛ");
            TouchButton(RunButton,game.Mounted?"ТАРАН":"БЕГ",active:runTouchActive||game.NewControl("run"));
            TouchButton(FireButton,"ОГОНЬ",active:fireTouchActive||game.NewControl("fire"));
            foreach(var button in androidButtons)
                TouchButton(button.Area,button.Label,button.Ready,button.Active||game.NewControl(button.Command)||feedback&&touchButtonCommand==button.Command);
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
            DrawTouchMark(new Rect(center.x-StickRadius,center.y-StickRadius,2f*StickRadius,2f*StickRadius),
                ButtonPaper,polygon:StickBase);
            Vector2 knob=center+Vector2.ClampMagnitude(stick.Offset,1f)*(StickRadius-StickKnobRadius);
            DrawTouchMark(new Rect(knob.x-StickKnobRadius,knob.y-StickKnobRadius,2f*StickKnobRadius,2f*StickKnobRadius),
                stick.Finger.HasValue?TouchGold:TouchCream,polygon:StickKnob);
            DrawTouchMark(new Rect(center.x-63,center.y+StickRadius-24,126,24),TouchInk,caption,TouchCream,19);
        }

        void TouchButton(Rect area,string label,bool ready=true,bool active=false){
            DrawTouchMark(area,TouchSettings?TouchInk:ButtonPaper);
            DrawTouchMark(new Rect(area.x,area.y,area.width,4),ready||active?TouchGold:"635243");
            float width=area.width-8;
            int size=Mathf.Clamp((int)(width/(.73f*label.Length)),15,23);
            DrawTouchMark(new Rect(area.x+4,area.center.y-16,width,32),active?TouchGold:TouchInk,
                label,active?TouchInk:ready?TouchCream:TouchMuted,size);
        }

        readonly StageMark touchMark=new StageMark();
        void DrawTouchMark(Rect area,string paper,string label=null,string ink=null,int size=0,float[] polygon=null){
            touchMark.x=area.x;touchMark.y=area.y;touchMark.w=area.width;touchMark.h=area.height;
            touchMark.paper=paper;touchMark.text=label;touchMark.ink=ink;touchMark.size=size;
            touchMark.polygon=polygon;
            Draw(touchMark,touchLayers);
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
                Rect clipped=Rect.MinMaxRect(Mathf.Max(viewport.xMin,safe.xMin),Mathf.Max(viewport.yMin,safe.yMin),
                    Mathf.Min(viewport.xMax,safe.xMax),Mathf.Min(viewport.yMax,safe.yMax));
                visible=clipped.width>0&&clipped.height>0?clipped:new Rect(viewport.center,Vector2.zero);
            }
#endif
            float nextScale=Mathf.Max(0,Mathf.Min(visible.width/1280f,visible.height/720f));
            var nextOffset=visible.center-viewport.center;
#if UNITY_ANDROID && !UNITY_EDITOR
            var orientation=Screen.orientation;
            if(touchViewport.width>0&&(orientation!=touchOrientation||touchViewport!=viewport||touchVisible!=visible))
                ResetAndroidControls(true);
            touchOrientation=orientation;
            touchViewport=viewport;
            touchVisible=visible;
            touchSideSpace=nextScale>0?Mathf.Max(0,(visible.width/nextScale-1280)*.5f):0;
#endif
            if(Mathf.Approximately(scale,nextScale)&&stageCenter==visible.center&&stage.Root.anchoredPosition==nextOffset)return;
            scale=nextScale;
            stageCenter=visible.center;
            stage.Root.anchoredPosition=nextOffset;
            stage.Root.localScale=Vector3.one*scale;
#if UNITY_ANDROID && !UNITY_EDITOR
            touchLayers.Root.anchoredPosition=nextOffset;
            touchLayers.Root.localScale=stage.Root.localScale;
#endif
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
            // A choice or a button above always consumes the click first.
            if(session.Screen==null&&!game.PanelOpen&&game.Cinematic)return "next";
            return session.CanAim?"aim":null;
        }

        // Reuse graphics in draw order within each canvas layer.
        T Layer<T>(StageLayers layers,List<T> pool,ref int used,StageMark mark) where T : Graphic
        {
            if (used == pool.Count)
            {
                var layer = new GameObject(typeof(T).Name, typeof(RectTransform)).AddComponent<T>();
                layer.raycastTarget = false;
                layer.rectTransform.SetParent(layers.Root,false);
                layer.rectTransform.anchorMin = layer.rectTransform.anchorMax = layer.rectTransform.pivot = Vector2.up;
                if(layer is Text label){
                    label.font=font;
#if UNITY_WEBGL && !UNITY_EDITOR
                    label.fontStyle=FontStyle.Normal; // The embedded face is already bold.
#else
                    label.fontStyle=FontStyle.Bold;
#endif
                    label.alignment=TextAnchor.MiddleCenter;
                    label.supportRichText=false;
                    label.verticalOverflow=VerticalWrapMode.Overflow;
                }
                pool.Add(layer);
            }
            var graphic = pool[used++];
            graphic.enabled = true;
            var rect = graphic.rectTransform;
            int order=layers.UsedLabels+layers.UsedImages-1;
            if (rect.GetSiblingIndex() != order) rect.SetSiblingIndex(order);
            rect.anchoredPosition = new Vector2(mark.x,-mark.y);
            rect.sizeDelta = new Vector2(mark.w,mark.h);
            rect.localRotation = mark.angle==0 ? Quaternion.identity : Quaternion.Euler(0,0,-mark.angle);
            return graphic;
        }

        void LateUpdate()
        {
            if(SharedRace!=null){stage.Begin();foreach(var mark in SliceStage.SharedRaceFrame(SharedRace))Draw(mark,stage);stage.End();return;}
            if(competition!=null){DrawCompetition();return;}
            if (game == null) return;
            stage.Begin();
            renderFrame??=session.Draw();
            DrawFrame(renderFrame);
#if UNITY_ANDROID && !UNITY_EDITOR
            touchLayers.Begin();
            DrawAndroidTouchControls();
            if(unsaved!=null)Draw(SaveWarning,touchLayers);
            touchLayers.End();
#else
            renderFrame=null;
            if(unsaved!=null)Draw(SaveWarning,stage);
#endif
            stage.End();
            MaintainChapterArt();
            SampleArtProfile();
        }

        void SetupCompetitionLayer(StageLayers layers,string name,float x,float y,float zoom,bool clip){
            var root=new GameObject(name,typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(stage.Root,false);
            root.anchorMin=root.anchorMax=root.pivot=Vector2.up;
            root.anchoredPosition=new Vector2(x,-y);root.sizeDelta=new Vector2(1280,720);
            root.localScale=Vector3.one*zoom;
            if(clip)root.gameObject.AddComponent<RectMask2D>();
            layers.Root=root;
        }
#if ENABLE_INPUT_SYSTEM
        CompetitiveInput CompetitionInput(bool right,CompetitiveMatch.Side side,Gamepad pad){
            var result=new CompetitiveInput();
            var keyboard=Keyboard.current;
            bool Press(Key key)=>keyboard!=null&&keyboard[key].wasPressedThisFrame;
            bool Held(Key key)=>keyboard!=null&&keyboard[key].isPressed;
            Key left=right?Key.LeftArrow:Key.A, move=right?Key.RightArrow:Key.D;
            Key up=right?Key.UpArrow:Key.W, down=right?Key.DownArrow:Key.S;
            Key confirm=right?Key.Enter:Key.Space, fire=right?Key.RightCtrl:Key.F;
            var s=side.Session;var g=s.Game;
            bool menu=g.PanelOpen||s.Screen!=null;
            result.Axis=menu?0:(Held(move)?1:0)-(Held(left)?1:0);
            if(menu){
                result.Key=Press(up)?"up":Press(down)?"down":Press(left)?"left":Press(move)?"right":
                    Press(confirm)?"next":Press(right?Key.H:Key.G)?"close":null;
            }else{
                result.Key=Press(right?Key.L:Key.R)?"retry":
                    Press(up)||Press(confirm)?(g.OnRoad||g.Arena?"jump":"next"):
                    Press(down)?"slide":Press(right?Key.K:Key.Q)?"switch":
                    Press(right?Key.O:Key.E)?"secret":Press(right?Key.P:Key.T)?"turbo":
                    Press(right?Key.N:Key.B)?"bag":Press(right?Key.M:Key.C)?"stats":
                    Press(right?Key.J:Key.Tab)?"reload":null;
                if(result.Key==null&&Press(right?Key.RightShift:Key.LeftShift))result.Key="dash";
            }
            result.Fire=Held(fire);
            if(pad!=null&&pad.added){
                var l=pad.leftStick.ReadValue();var r=pad.rightStick.ReadValue();
                result.Lx=l.x;result.Ly=-l.y;result.Rx=r.x;result.Ry=-r.y;
                int mask=0;
                void Set(int bit,bool pressed){if(pressed)mask|=1<<bit;}
                Set(0,pad.buttonSouth.isPressed);Set(1,pad.buttonEast.isPressed);
                Set(2,pad.buttonWest.isPressed);Set(3,pad.buttonNorth.isPressed);
                Set(4,pad.leftShoulder.isPressed);Set(5,pad.rightShoulder.isPressed);
                Set(6,pad.leftTrigger.isPressed);Set(7,pad.rightTrigger.isPressed);
                Set(8,pad.selectButton.isPressed); // Start belongs to the shared pause, never either world.
                Set(10,pad.leftStickButton.isPressed);Set(11,pad.rightStickButton.isPressed);
                Set(12,pad.dpad.up.isPressed);Set(13,pad.dpad.down.isPressed);
                Set(14,pad.dpad.left.isPressed);Set(15,pad.dpad.right.isPressed);
                result.Buttons=mask;
            }
            return result;
        }
#endif
        void UpdateCompetition(){
#if ENABLE_INPUT_SYSTEM
            var keyboard=Keyboard.current;
            bool Start(Gamepad pad)=>pad!=null&&pad.added&&pad.startButton.wasPressedThisFrame;
            if(!competition.Ended&&((keyboard!=null&&keyboard.escapeKey.wasPressedThisFrame)||Start(competitionPad1)||Start(competitionPad2)))
                competition.Paused=!competition.Paused;
            if(competition.Ended&&keyboard!=null&&keyboard.f2Key.wasPressedThisFrame){competition=new CompetitiveMatch(competitionData);return;}
            competition.Step(Time.unscaledDeltaTime,CompetitionInput(false,competition.Left,competitionPad1),
                CompetitionInput(true,competition.Right,competitionPad2));
#endif
        }
        void DrawCompetition(){
            void World(StageLayers layers,CompetitiveMatch.Side side){
                layers.Begin();foreach(var mark in side.Session.Draw())Draw(mark,layers);layers.End();
            }
            World(competitionLeft,competition.Left);World(competitionRight,competition.Right);
            competitionOverlay.Begin();
            void Label(float x,float y,float w,float h,string paper,string text,int size,string ink="F6E7C4")=>
                Draw(new StageMark{x=x,y=y,w=w,h=h,paper=paper,text=text,size=size,ink=ink},competitionOverlay);
            var left=competition.Left;var right=competition.Right;
            string winner=competition.Leader<0?"Игрок 1":competition.Leader>0?"Игрок 2":"Ничья";
            string time=GameSession.ClockText((int)((CompetitiveMatch.Limit-competition.Elapsed)*1000));
            Label(0,0,1280,50,"211D19",(competition.Ended?"ИТОГ: ":competition.Paused?"ПАУЗА • лидер: ":"ГОНКА • лидер: ")+winner+"   |   "+time,28);
            string Stats(CompetitiveMatch.Side side)=>$"{side.Points}/1000   •   Убито {side.Session.RunKills}   •   Поражений {side.Session.RunDeaths}";
            Label(8,54,624,72,"244A3B","ИГРОК 1  |  "+Stats(left),20);
            Label(648,54,624,72,"56372B","ИГРОК 2  |  "+Stats(right),20);
            string Result(CompetitiveMatch.Side side)=>side.FinishedAt.HasValue?"Финиш  "+GameSession.ClockText((int)(side.FinishedAt.Value*1000)):
                "Прогресс  "+(side.Points/10)+"%   •   Серия ×"+side.Session.RunChain;
            Label(8,506,624,44,"244A3B",Result(left),22);
            Label(648,506,624,44,"56372B",Result(right),22);
            Label(8,558,624,68,"211D19","A/D ход · W/ПРОБЕЛ прыжок/далее · F огонь · Q оружие · R повтор",15);
            Label(648,558,624,68,"211D19","←/→ ход · ↑/ENTER прыжок/далее · правый CTRL огонь · K оружие · L повтор",15);
            Label(8,631,1264,64,"211D19",competition.Ended?"F2 — новый заезд   •   Закройте окно для выхода":
                "ESC / START — общая пауза   •   Глава VI   •   Две независимые карты, без сохранения",20,"E5AC4A");
            competitionOverlay.End();
        }

        static readonly StageMark paperBounds=new StageMark{w=1280,h=720};
        static bool CanBatch(StageMark m)=>m.paper!=null&&m.art==null&&m.polygon==null&&string.IsNullOrEmpty(m.text);
        void DrawFrame(List<StageMark> frame){
            for(int i=0;i<frame.Count;){
                var m=frame[i];
                if(m.angle==0&&m.polygon==null&&string.IsNullOrEmpty(m.text)&&
                    (m.x>1281||m.y>721||m.x+m.w< -1||m.y+m.h< -1)){i++;continue;}
                if(!CanBatch(m)||i+1>=frame.Count||!CanBatch(frame[i+1])){Draw(m,stage);i++;continue;}
                var paper=Layer(stage,stage.Images,ref stage.UsedImages,paperBounds);
                paper.ClearPaper();paper.Polygon=null;paper.BlendLeft=0;
                paper.material=null;paper.texture=Texture2D.whiteTexture;paper.color=Color.white;
                int stop=Math.Min(frame.Count,i+2048);
                do{
                    var mark=frame[i++];
                    paper.AddPaper(mark,Tint(mark.paper));
                }while(i<stop&&CanBatch(frame[i]));
            }
        }

        Color Tint(string value){
            if(!colors.TryGetValue(value,out var c)){
                ColorUtility.TryParseHtmlString("#"+value,out c); colors[value]=c;
            }
            return c;
        }
        void Draw(StageMark m,StageLayers layers){
            if(m.art!=null){
                if(!art.TryGetValue(m.art,out var texture)){
                    texture=Resources.Load<Texture2D>("Games1Art/"+m.art);
                    art[m.art]=texture;
                    if(!texture)Debug.LogError("Нет Games1Art/"+m.art);
                    else if(artProfile)Debug.Log($"G1ART load name={m.art} size={texture.width}x{texture.height} format={texture.format} native_bytes={UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(texture)}");
                }
                if(!texture)return;
                // UVs refer to the unscaled sheet, even when Unity imports at 2048.
                float w=m.art switch{"officer" or "moldlenin"=>2172,"carry"=>1261,"landmarks"=>1536,"run"=>1536,"poses"=>1536,"sleep"=>1536,_=>texture.width};
                float h=m.art switch{"officer" or "moldlenin"=>724,"carry"=>1247,"landmarks"=>1024,"run"=>1024,"poses"=>1024,"sleep"=>1024,_=>texture.height};
                var uv=m.r==0?new Rect(m.flip?1:0,0,m.flip?-1:1,1):
                    new Rect((m.flip?m.r:m.l)/w,1-m.b/h,(m.r-m.l)*(m.flip?-1:1)/w,(m.b-m.t)/h);
                var picture=Layer(layers,layers.Images,ref layers.UsedImages,m);
                picture.ClearPaper();picture.Polygon = null;
                picture.BlendLeft = m.blendLeft;
                picture.material=printed.Contains(m.art)?printInk:null;
                picture.texture = texture;
                picture.uvRect = uv;
                var tint=m.artTint==null?Color.white:Tint(m.artTint);
                picture.color = new Color(tint.r,tint.g,tint.b,1-Mathf.Clamp01(m.transparency));
                return;
            }
            if(m.paper!=null){
                var paper=Layer(layers,layers.Images,ref layers.UsedImages,m);
                paper.material=null;
                paper.ClearPaper();paper.Polygon = m.polygon;
                paper.BlendLeft = 0;
                paper.color = Tint(m.paper);
                paper.texture = Texture2D.whiteTexture;
                paper.uvRect = new Rect(0,0,1,1);
            }
            if (!string.IsNullOrEmpty(m.text))
            {
                var label=Layer(layers,layers.Labels,ref layers.UsedLabels,m);
                label.color = Tint(m.ink);
                label.fontSize = m.size;
                label.text = m.text;
            }
        }
    }
}
