#if UNITY_STANDALONE_WIN && !UNITY_EDITOR && ENABLE_INPUT_SYSTEM
using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Kommunisty.Games1
{
    public sealed partial class SliceGame
    {
        internal bool PrepareChapterAudit306(int chapter)
        {
            var (scene,item,start)=chapter switch{
                1=>("01.05","",220), 2=>("02.03","obrez",Kettle), 3=>("03.03","pistol",3200),
                4=>("04.02","mosin",3380), 5=>("05.02","mosin",RoofSchool), 6=>("06.01","maxim",220),
                7=>("07.03","special",220), 8=>("08.03","gas",Formation), 9=>("09.03","maxim",4660),
                10=>("10.03","mosin",MurinoEast), 11=>("11.03","maxim",2840), 12=>("12.06","obrez",MirrorStart),
                _=>throw new ArgumentOutOfRangeException(nameof(chapter))
            };
            if(!Flow.RestoreCheckpoint(scene,item,false,false))return false;
            ResetStage();WorldX=start;StartRoad();EnterDialogue();
            return Chapter==chapter&&OnRoad;
        }

        internal bool PrepareFlight346(bool pit){
            string scene=pit?"10.03":"07.06";
            if(!Flow.RestoreCheckpoint(scene,pit?"conductor":"special",false,false))return false;
            ResetStage();WorldX=pit?MurinoEast:SquareBags;
            StartRoad();EndDialogue();
            if(pit){
                WorldX=(PitLeft+PitRight)*.5f;
                bool hit=false;
                DamageEarlySupports(WorldX,612f,100f,1,EarlyPitLimit,null,ref hit);
                return hit&&StationPitOpen;
            }
            WorldX=Luggage;
            return OnRoad&&Baggage;
        }
        internal bool PreparePerformance284(string scene, int start)
        {
            if(!Flow.RestoreCheckpoint(scene,"maxim",false,false))return false;
            ResetStage();
            WorldX=start;
            StartRoad();
            EndDialogue();
            if(scene=="10.03"){
                WorldX=PitLeft-40;
                bool hit=false;
                DamageEarlySupports((PitLeft+PitRight)*.5f,612f,100f,1,EarlyPitLimit,null,ref hit);
                if(!hit||!StationPitOpen||!Input("turbo"))return false;
            }
            return OnRoad;
        }
    }

    // Exercise the shipped player twice. No window messages, desktop input or changes to the main save.
    public sealed partial class SlicePlayer
    {
        partial void ConfigureWindowsCheck()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-games1-check");
            if (i < 0) return;
            if (i + 2 >= args.Length || !Guid.TryParseExact(args[i + 1], "N", out var id)
                || (args[i + 2] != "arsenal346" && args[i + 2] != "manual326" && args[i + 2] != "quarry306" && args[i + 2] != "chapters306" && args[i + 2] != "perf284" && args[i + 2] != "timing204" && args[i + 2] != "pack190" && args[i + 2] != "arms190" && args[i + 2] != "fungus189" && args[i + 2] != "shop189" && args[i + 2] != "save" && args[i + 2] != "resume" && args[i + 2] != "lens" && args[i + 2] != "jets" && args[i + 2] != "floor" && args[i + 2] != "pace182" && args[i + 2] != "opening181" && args[i + 2] != "wide" && args[i + 2] != "drill" && args[i + 2] != "street" && args[i + 2] != "dialogue" && args[i + 2] != "series" && args[i + 2] != "arsenal" && args[i + 2] != "mirror" && args[i + 2] != "counter76" && args[i + 2] != "rush73" && args[i + 2] != "cart82" && args[i + 2] != "cart73" && args[i + 2] != "feast" && args[i + 2] != "controls" && args[i + 2] != "duo185" && args[i + 2] != "echo4" && args[i + 2] != "echo6" && args[i + 2] != "dry188" && args[i + 2] != "drain187" && args[i + 2] != "journey214" && args[i + 2] != "journey204" && args[i + 2] != "route186" && args[i + 2] != "deep184" && args[i + 2] != "square" && args[i + 2] != "wagon152" && args[i + 2] != "white152" && args[i + 2] != "title255"))
            {
                Application.Quit(2);
                throw new ArgumentException("Expected -games1-check <guid:N> arsenal346|manual326|quarry306|chapters306|perf284|timing204|pack190|arms190|shop189|fungus189|save|resume|feast|pace182|opening181|wide|drill|street|dialogue|series|arsenal|mirror|controls|counter76|rush73|cart73|cart82|square|duo185|echo4|echo6|dry188|drain187|route186|journey214|journey204|deep184|wagon152|white152|title255");
            }
            isolatedCheck=true;
            saveKey += ".check." + id.ToString("N");
            StartCoroutine(new WindowsCheck(this).Run(args[i + 2], id));
        }

        sealed partial class WindowsCheck
        {
            readonly SlicePlayer player;
            GameSession Session => player.session;
            SliceGame Game => player.game;
            string Profile => PlayerPrefs.GetString(player.saveKey);
            Keyboard keyboard;
            Gamepad pad;
            Mouse mouse;
            string folder;
            int frame;
            Texture2D pixels;
            readonly float[] samples = new float[2048];
            public WindowsCheck(SlicePlayer target) => player = target;

            void Check(bool ok, string step)
            {
                string message = $"G1WIN {step} screen={Session.Screen ?? "play"} scene={Game.Id} x={Game.WorldX} road={Game.OnRoad}";
                if (!ok)
                {
                    PlayerPrefs.DeleteKey(player.saveKey);
                    PlayerPrefs.Save();
                    Application.Quit(1);
                    throw new InvalidOperationException(message);
                }
                Debug.Log(message);
            }

            void Current()
            {
                keyboard.MakeCurrent();
                mouse.MakeCurrent();
                pad.MakeCurrent();
            }

            IEnumerator Press(Key key, int frames = 2)
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));
                for (int i = 0; i < frames; i++) yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return null;
            }

            IEnumerator Button(GamepadButton button)
            {
                InputSystem.QueueStateEvent(pad, new GamepadState().WithButton(button));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(pad, new GamepadState());
                yield return null;
            }

            IEnumerator Click(string action)
            {
                var mark = Session.Draw().FirstOrDefault(m => m.action == action);
                Check(mark != null, "mouse " + action);
                var pos = player.sceneCamera.pixelRect.center + player.scale *
                    new Vector2(mark.x + mark.w / 2 - 640, 360 - mark.y - mark.h / 2);
                var state = new MouseState { position = pos };
                InputSystem.QueueStateEvent(mouse, state);
                yield return null;
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left));
                yield return null;
                InputSystem.QueueStateEvent(mouse, state.WithButton(MouseButton.Left, false));
                yield return null;
            }

            IEnumerator Signal(bool expected, string label)
            {
                yield return new WaitForSecondsRealtime(.35f);
                float peak = 0;
                for (int i = 0; i < 12; i++)
                {
                    AudioListener.GetOutputData(samples, 0);
                    foreach (float sample in samples) peak = Mathf.Max(peak, Mathf.Abs(sample));
                    yield return null;
                }
                Check((peak > .0001f) == expected, label + " peak=" + peak);
            }

            IEnumerator Save()
            {
                Check(!Session.Saved && Profile == "", "fresh");
                yield return Click("settings");
                yield return Click("keys");
                yield return Click("bind2");
                yield return Press(Key.L);
                Check(Session.Bindings[1] == 'L', "remap");
                yield return Press(Key.Escape);
                for (int i = 0; i < 6; i++) yield return Click("quieter");
                Check(Session.Volume == 0, "mute");
                yield return Press(Key.Escape);
                yield return Click("chapters");
                yield return Click("chapter4");
                int beats = Game.Beats;
                for (int i = 0; i < beats && !Game.OnRoad; i++) yield return Press(Key.Enter);
                Check(Game.Id == "04.01" && Game.OnRoad && Session.Music != null, "station");
                yield return Signal(false, "muted");
                yield return Press(Key.Escape);
                yield return Click("settings");
                for (int i = 0; i < 5; i++) yield return Click("louder");
                yield return Press(Key.Escape);
                Check(Session.Screen == "pause" && Session.Selection == "settings", "pause focus");
                yield return Button(GamepadButton.DpadUp);
                yield return Button(GamepadButton.South);
                Check(Session.Screen == null && Session.Volume == 50, "pad resume");
                yield return Signal(true, "music");
                yield return Button(GamepadButton.Start);
                Check(Session.Screen == "pause", "pad pause");
                yield return Signal(false, "paused");
                Check(Session.Volume == 50 && Session.Saved && SnapshotMatches(), "saved");
                Debug.Log($"G1SAVE id={Game.Id} coins={Game.Coins} weapon={Game.Flow.Selected} ammo={Game.Ammo}");
            }

            bool SnapshotMatches()
            {
                var fields = Profile.Split('|');
                return fields.Length == 11 && Session.Slot == 0 &&
                    fields[7] == Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(Game.Checkpoint()));
            }

            // Capture the shipped Unity mix at the same clock as the video, without a microphone.
            MixFile liveMix;
            sealed class MixFile : IDisposable
            {
                FileStream stream;
                readonly int channels;
                float[] pcm;
                byte[] bytes;
                public MixFile(string folder){
                    channels=AudioSettings.speakerMode switch{
                        AudioSpeakerMode.Mono=>1, AudioSpeakerMode.Quad=>4, AudioSpeakerMode.Surround=>5,
                        AudioSpeakerMode.Mode5point1=>6, AudioSpeakerMode.Mode7point1=>8, _=>2
                    };
                    if(!AudioRenderer.Start())throw new InvalidOperationException("Audio capture unavailable");
                    try{
                        int rate=AudioSettings.outputSampleRate;
                        stream=File.Create(Path.Combine(folder,$"mix-{rate}-{channels}.f32"));
                        Debug.Log($"G1WIN mix rate={rate} channels={channels}");
                    }catch{AudioRenderer.Stop();throw;}
                }
                public void Record(){
                    int n=AudioRenderer.GetSampleCountForCaptureFrame()*channels;
                    if(n<=0)return;
                    using var block=new Unity.Collections.NativeArray<float>(n,Unity.Collections.Allocator.Temp);
                    if(!AudioRenderer.Render(block))throw new InvalidOperationException("Audio frame unavailable");
                    if(pcm==null||pcm.Length!=n){
                        pcm=new float[n];bytes=new byte[n*sizeof(float)];
                    }
                    block.CopyTo(pcm);
                    Buffer.BlockCopy(pcm,0,bytes,0,bytes.Length);
                    stream.Write(bytes,0,bytes.Length);
                }
                public void Dispose(){
                    if(stream==null)return;
                    AudioRenderer.Stop();
                    stream.Dispose();
                    stream=null;
                }
            }

            bool snapshotsOnly, requestedFrame, lessonVideo, titleVideo;
            int lessonFrames;
            const int TitleFrames=24*6;
            IEnumerator Capture(bool withMix=false)
            {
                // A hidden Windows window can have an empty back buffer. Read the actual
                // scene camera and its ScreenSpaceCamera canvas into a reusable target.
                var camera = player.sceneCamera;
                var target = RenderTexture.GetTemporary(camera.pixelWidth, camera.pixelHeight, 24);
                pixels = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
                using var mix=liveMix=withMix?new MixFile(folder):null;
                camera.targetTexture = target;
                try
                {
                    while (true)
                    {
                        yield return new WaitForEndOfFrame();
                        mix?.Record();
                        int framesNeeded=titleVideo?TitleFrames:24*16;
                        string videoPath=Path.Combine(folder,titleVideo?"title":"lesson");
                        bool startClip=titleVideo?Game.Id=="01.11"&&Game.Beat==0&&Game.Time>=.16f:Game.OnRoad&&Game.Training;
                        bool recordingLesson=(titleVideo||lessonVideo)&&lessonFrames<framesNeeded&&(lessonFrames>0||startClip);
                        if(recordingLesson){
                            if(lessonFrames==0){
                                Directory.CreateDirectory(videoPath);
                                liveMix=new MixFile(videoPath);
                            }
                            liveMix.Record();
                        }
                        if(snapshotsOnly&&!requestedFrame&&!recordingLesson)continue;
                        requestedFrame=false;
                        var previous = RenderTexture.active;
                        try
                        {
                            Canvas.ForceUpdateCanvases();
                            camera.Render();
                            RenderTexture.active = target;
                            pixels.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0, false);
                            pixels.Apply(false);
                        }
                        finally { RenderTexture.active = previous; }
                        if(recordingLesson){
                            File.WriteAllBytes(Path.Combine(videoPath,$"{lessonFrames++:D5}.jpg"),pixels.EncodeToJPG(94));
                            if(lessonFrames==framesNeeded){liveMix.Dispose();liveMix=null;}
                        }else File.WriteAllBytes(Path.Combine(folder, $"{frame++:D5}.jpg"), pixels.EncodeToJPG(94));
                    }
                }
                finally
                {
                    camera.targetTexture = null;
                    RenderTexture.ReleaseTemporary(target);
                    UnityEngine.Object.Destroy(pixels);
                }
            }

            IEnumerator Hold(float seconds, string shot = null)
            {
                yield return new WaitForSeconds(seconds);
                if (shot == null) yield break;
                requestedFrame=true;
                yield return new WaitForEndOfFrame();
                if(snapshotsOnly&&requestedFrame)yield return new WaitForEndOfFrame();
                var colors = pixels.GetRawTextureData<byte>();
                int min = 255, max = 0;
                for (int i = 0; i < colors.Length; i += 127)
                {
                    min = Math.Min(min, colors[i]);
                    max = Math.Max(max, colors[i]);
                }
                Check(max - min > 32, "visible " + shot);
                File.WriteAllBytes(Path.Combine(folder, shot + ".png"), pixels.EncodeToPNG());
            }

            IEnumerator Resume(Guid id)
            {
                Check(Session.Saved && Session.SavedScene == "04.01" && Session.Volume == 50 &&
                    Session.Bindings[1] == 'L' && Session.Selection == "continue", "profile restored");
                folder = Path.Combine(Application.temporaryCachePath, "Games1-" + id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures=" + folder);
                Time.captureFramerate = 24;
                var recording = player.StartCoroutine(Capture());
                yield return Hold(1.7f, "menu");
                yield return Button(GamepadButton.South);
                Check(Session.Screen == null && Game.OnRoad && SnapshotMatches(), "continue");
                Debug.Log($"G1SAVE id={Game.Id} coins={Game.Coins} weapon={Game.Flow.Selected} ammo={Game.Ammo}");
                string checkpoint = Game.Checkpoint();
                float start = Game.WorldX;
                yield return Press(Key.L, 33);
                Check(Game.WorldX > start + 10, "remapped movement");
                Check(player.music.clip && player.music.clip.name=="g1_metal_run1" && player.music.isPlaying, "station score");
                Check(player.voice.clip && player.voice.clip.name=="g1_archive_comrades", "station archive");
                Debug.Log("G1WIN score="+player.music.clip.name+" voice="+player.voice.clip.name);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.F));
                yield return null;
                Check(Session.Audio?.Contains("g1_mosin") == true && player.effects.isPlaying, "shot cue");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return Hold(.1f, "station");
                yield return Press(Key.T);
                Check(Game.RoadRam,"station turbo");
                yield return Press(Key.L, 24);
                yield return Hold(.1f, "moldRush");
                Check(Game.Scattered>0,"ram contact");
                yield return Press(Key.L, 40);
                Check(!Game.Mushroom&&Game.Charge<1,"ram cooldown");
                yield return Press(Key.R);
                Check(Game.CanRam&&Game.WorldX==start,"ram restored");
                yield return Press(Key.Space);
                yield return Press(Key.L, 23);
                yield return Press(Key.Escape);
                float paused = Game.WorldX;
                yield return Press(Key.L, 8);
                Check(Session.Screen == "pause" && Game.WorldX == paused, "input blocked");
                yield return Click("home");
                string before = Profile;
                yield return Hold(.5f);
                int firstFrame=frame;
                yield return Click("chapters");
                Check(Session.PracticeMode&&Session.RoutePage==4,"safe mode");
                yield return Hold(1.5f,"route");
                yield return Button(GamepadButton.DpadRight);
                yield return Hold(.8f,"eighth");
                yield return Click("chapter2");
                for(int beat=0;beat<10&&!Game.Training;beat++)yield return Press(Key.Enter);
                for(int tick=0;tick<24*35&&!Game.Training;tick++)yield return null;
                Check(Game.Training&&Game.OnRoad,"lesson");
                Debug.Log($"G1WIN lesson start {frame}");
                yield return Hold(.8f,"lessonStart");
                yield return Press(Key.W);
                yield return Hold(.93f,"lessonJump");
                yield return Press(Key.L,17);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.L,Key.LeftShift));
                yield return null;
                yield return null;
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Hold(.46f,"lessonDash");
                yield return Press(Key.S);
                yield return Hold(.66f,"lessonWater");
                Check(Game.LessonMask==15&&Game.LessonStep==4,"out of order lesson");
                Debug.Log($"G1WIN lesson end {frame}");
                yield return Press(Key.Escape);
                yield return Click("route");
                yield return Click("chapter11");
                Check(Session.InPractice&&Game.Chapter==11,"single chapter");
                yield return Hold(.45f);
                yield return Press(Key.Escape);
                yield return Hold(1.2f,"chapterPause");
                yield return Button(GamepadButton.South);
                int seenPhases=0;
                for(int tick=0;tick<24*85&&Session.Screen==null;tick++){
                    if(Game.Lost)break;
                    if(Game.Id=="11.06"&&Game.OnRoad){
                        var e=Game.Enemies.FirstOrDefault(b=>b.Kind==LastKind.Medusa&&b.Health>0);
                        if(e!=null&&e.Cooldown>.06f&&e.Cooldown<.52f){
                            int phaseId=e.Health*3<=e.MaxHealth?3:e.Health*3<=2*e.MaxHealth?2:1;
                            if((seenPhases&(1<<phaseId))==0){
                                seenPhases|=1<<phaseId;
                                Debug.Log($"G1WIN medusa phase {phaseId} frame {frame}");
                                File.WriteAllBytes(Path.Combine(folder,$"medusa{phaseId}.png"),pixels.EncodeToPNG());
                            }
                        }
                    }
                    bool jump=Game.Id=="11.01"&&Game.OnRoad&&Game.Stones.Any(x=>x-Game.WorldX>135&&x-Game.WorldX<170);
                    var keys=Game.OnRoad ? (jump?new KeyboardState(Key.L,Key.W):
                        tick%2==0?new KeyboardState(Key.L,Key.F):new KeyboardState(Key.L)) :
                        tick%14==0 ? new KeyboardState(Key.Enter) : new KeyboardState();
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(Session.Screen=="chapterResult"&&Game.Id=="11.07","chapter complete");
                yield return Hold(1.8f,"chapterResult");
                yield return Click("route");
                yield return Hold(1.1f,"return");
                yield return Press(Key.Escape);
                Check(!Session.InPractice&&Session.Screen=="home"&&Profile==before&&Game.WorldX==paused,
                    "chapter profile and world intact");
                Debug.Log($"G1WIN chapter clip {firstFrame} {frame}");
                yield return Click("bill");
                yield return Hold(1.3f, "bill");
                yield return Button(GamepadButton.South);
                Check(Session.Screen == "ready", "bout selection");
                yield return Button(GamepadButton.East);
                Check(Session.Screen == "bill" && !Session.InMatch, "cancel bout");
                yield return Click("bout4");
                yield return Hold(.9f);
                yield return Press(Key.Enter);
                Check(Session.InMatch && Session.Screen == null, "fight");
                yield return Hold(.5f);
                yield return Press(Key.F);
                yield return Hold(.2f, "bout");
                Check(Game.StyleRank=="D"&&Session.Draw().Any(m=>m.literalText&&m.text==Game.StyleRank),
                    "grade independent of D to L remap");
                yield return Hold(.8f);
                yield return Button(GamepadButton.Start);
                Check(Session.Screen == "matchPause", "pause bout");
                yield return Hold(.8f);
                yield return Click("resume");
                Check(Session.Screen==null,"resume bout");
                Debug.Log("G1WIN duel="+frame);
                int phase=1;
                for(int tick=0;tick<850&&Session.Screen==null;tick++)
                {
                    var keys=new KeyboardState();
                    if(tick%5==0)keys.Set(Key.F,true);
                    if(Game.Grounded&&!Game.Sliding&&Game.Hazards.Any(p=>p.dx<0&&p.x>=Game.WorldX&&p.x-Game.WorldX<116))
                        keys.Set(Key.S,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(Game.ShowPhase>phase&&Game.ShowPhase<=3&&Game.ShowCue<.95f)
                    {
                        phase=Game.ShowPhase;
                        yield return new WaitForEndOfFrame();
                        File.WriteAllBytes(Path.Combine(folder,"phase"+phase+".png"),pixels.EncodeToPNG());
                    }
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(Session.Screen=="score"&&Session.RoundWon&&phase==3&&Game.CounterHits>0,"three phases, counter and win");
                Check(Game.StarTaken&&Game.StyleCoins==0&&Game.LongestChain>=3,"risk star, chain, no payout");
                Debug.Log($"G1WIN style={Game.StyleRank} points={Game.StylePoints} peak={Game.LongestChain}");
                yield return Hold(.75f,"verdict");
                Debug.Log("G1WIN duelEnd="+frame+" time="+Session.RoundMs+" replies="+Game.CounterHits);
                yield return Click("bill");
                yield return Hold(.6f);
                yield return Press(Key.Escape);
                Check(Session.Screen == "home" && !Session.InMatch && before.Split('|').Take(10).SequenceEqual(Profile.Split('|').Take(10)), "slots unchanged");
                yield return Hold(.9f);
                yield return Click("continue");
                Check(Session.Screen == null && Game.Checkpoint() == checkpoint, "campaign restored");
                yield return Hold(.45f);
                Debug.Log("G1WIN chase=" + frame);
                bool rose = false, kicked = false, riding = false, combo = false, stained = false;
                for (int tick = 0; tick < 223; tick++)
                {
                    bool jump = tick == 26 || tick == 34 || tick == 134 || tick == 142;
                    bool forward = tick < 49 || (tick >= 71 && tick < 122) || tick >= 160;
                    var state = new KeyboardState();
                    if (forward) state.Set(Key.L, true);
                    if (jump) state.Set(Key.W, true);
                    if (tick == 70) state.Set(Key.S, true);
                    if (Game.WorldX >= 1292 && Game.WorldX < 1390 && Game.Grounded && Game.CanDash)
                        state.Set(Key.LeftShift, true);
                    if (tick == 54 || (tick >= 99 && tick % 8 == 3)) state.Set(Key.F, true);
                    InputSystem.QueueStateEvent(keyboard, state);
                    yield return null;
                    rose |= Game.CameraLift > 38;
                    kicked |= Game.AirKick > 0;
                    riding |= Game.Grounded && Game.Height == 205;
                    combo |= Game.ComboBoost;
                    if(!stained&&Game.SprayLeft>.68f&&Game.SprayLeft<.94f&&tick!=44&&tick!=89&&tick!=57&&tick!=100&&tick!=148&&tick!=190){
                        stained=true;
                        yield return new WaitForEndOfFrame();
                        File.WriteAllBytes(Path.Combine(folder,"spray.png"),pixels.EncodeToPNG());
                        Debug.Log($"G1WIN spray={frame} chain={Game.Chain} defeats={Game.Defeated}");
                    }
                    if (tick == 44 || tick == 89 || tick == 57 || tick == 100 || tick == 148 || tick == 190)
                    {
                        yield return new WaitForEndOfFrame();
                        string tag = tick switch { 44 => "high", 57 => "ride", 89 => "rush", 100 => "dash",
                            148 => "cross", _ => "combo" };
                        File.WriteAllBytes(Path.Combine(folder, tag + ".png"), pixels.EncodeToPNG());
                    }
                }
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Check(rose && kicked && Game.RushActive && !Game.Lost, "air jump, camera and rush");
                Debug.Log($"G1WIN ride={riding} breaks={Game.BrokenScenery} combo={combo} pincer={Game.Formations}");
                Check(riding && Game.BrokenScenery>0 && Game.Formations>0, "moving deck, dash and pincer");
                yield return Hold(.3f);
                yield return Press(Key.C);
                Check(Game.StatsOpen && Game.Unclaimed>0,"draft available");
                yield return Hold(.55f, "tree");
                yield return Click("decrees");
                yield return Hold(1.7f, "cards");
                int choice=0;
                for(int i=0;i<3;i++)if(SliceGame.ForProfit(Game.Offer(i)))choice=i;
                int idPicked=Game.Offer(choice);
                yield return Click("pick"+choice);
                Check(Game.HasCard(idPicked),"decree claimed");
                yield return Hold(.8f, "accepted");
                yield return Press(Key.Escape);
                Check(!Game.PanelOpen,"return to rush");
                yield return Hold(.35f);
                player.StopCoroutine(recording);
                Debug.Log("G1WIN frames=" + frame);
                // Measure the live player separately from readback and JPEG encoding.
                Time.captureFramerate = 0;
                for (int i = 0; i < 6; i++) yield return null;
                var deltas = new float[90];
                double last = Time.realtimeSinceStartupAsDouble;
                for (int i = 0; i < deltas.Length; i++)
                {
                    yield return null;
                    double now = Time.realtimeSinceStartupAsDouble;
                    deltas[i] = (float)((now - last) * 1000);
                    last = now;
                }
                Array.Sort(deltas);
                Debug.Log($"G1WIN frame ms median={deltas[45]:F1} p95={deltas[85]:F1} rush={Game.RushActive} scene={Game.Id}");
                PlayerPrefs.DeleteKey(player.saveKey);
                PlayerPrefs.Save();
            }

            // Use the ordinary menu, virtual devices and the live player camera. No gameplay shortcuts.
            IEnumerator Series()
            {
                Time.captureFramerate=30;
                yield return Press(Key.Digit9);
                yield return Press(Key.Backspace);
                Check(Game.Id=="09.01"&&Game.OnRoad,"campaign before marathon");
                yield return Press(Key.Escape);
                yield return Click("home");
                string checkpoint=Session.SavedScene;
                yield return Click("bill");
                yield return Click("marathon");
                for(int bout=1;bout<=5;bout++){
                    Check(Session.Series&&Session.Bout==bout&&Session.Screen=="ready","round "+bout);
                    yield return Click("fight");
                    for(int i=0;i<1500&&Session.Screen==null;i++){
                        var keys=new KeyboardState();
                        if(bout==1)keys.Set(Key.D,true);
                        if(i%2==0){
                            if(bout==1&&Game.CanTransform)keys.Set(Key.T,true);
                            else keys.Set(Key.F,true);
                        }
                        if(Game.Grounded){
                            bool jump=bout==1&&Game.OilFlight>0&&Game.OilFlight<.32f||
                                bout==2&&Game.EngineJumpCue||
                                bout==3&&Game.Hazards.Any(h=>h.kind==0&&h.x>=Game.WorldX&&h.x-Game.WorldX<152)||
                                bout==5&&Game.Hazards.Any(h=>h.kind==SliceGame.CartSkid&&h.x>=Game.WorldX&&h.x-Game.WorldX<180);
                            if(jump)keys.Set(Key.W,true);
                            if(bout==4&&Game.CanSlide&&Game.Hazards.Any(h=>h.dx<0&&h.x>=Game.WorldX&&h.x-Game.WorldX<116))
                                keys.Set(Key.S,true);
                        }
                        InputSystem.QueueStateEvent(keyboard,keys);
                        yield return null;
                    }
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    Check(Session.RoundWon&&Session.Screen=="score"&&Session.SplitMs(bout)>0,"won "+bout);
                    if(bout<5)yield return Click("following");
                }
                Check(Session.BestMs(6)==Session.TotalMs,"marathon record");
                yield return Click("bill");
                yield return Press(Key.Escape);
                yield return Click("continue");
                Check(checkpoint==Game.Id&&Game.OnRoad&&!Session.InMatch,"campaign resumed");
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Feast(Guid id)
            {
                Time.captureFramerate=24;
                yield return Press(Key.Digit9);
                if(!Game.OnRoad)yield return Press(Key.Backspace);
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                Coroutine recording=null;
                bool street=false,opening=false,meal=false;
                int phases=0;
                string last=null;
                for(int i=0;i<24*220&&Game.Chapter==9&&!Game.Lost;i++){
                    var g=Game;
                    if(last!=g.Id){
                        last=g.Id;
                        Debug.Log($"G1WIN route {last} hp={g.Life} gear={g.Flow.Selected}");
                    }
                    var keys=new KeyboardState();
                    if(g.OnRoad){
                        bool feast=g.ShawarmaFight;
                        if(!feast)keys.Set(Key.D,true);
                        if(g.Height<0&&g.Grounded)keys.Set(Key.W,true);
                        if(g.Flow.Selected!="maxim"&&i%8==0&&g.CanSwitch)keys.Set(Key.Q,true);
                        else if(g.Enemies.Any(e=>e.Health>0&&e.World>=g.WorldX&&e.World-g.WorldX<786))keys.Set(Key.F,true);
                        if(g.Life<60&&g.Drinks>0&&i%12==1)keys.Set(Key.Digit1,true);
                        if(g.Id=="09.02"||feast){
                            var e=g.Enemies[0];
                            if(g.Grounded&&g.Hazards.Any(h=>h.kind==(feast?SliceGame.ShawarmaWave:0)&&
                                h.x>g.WorldX&&h.x-g.WorldX<170))keys.Set(Key.W,true);
                            if(feast){
                                if(e.LockedPhase>0)phases|=1<<e.LockedPhase;
                                if(SliceGame.ShawarmaColumnAttack(e)&&Math.Abs(g.WorldX-e.DropOrigin)<126)
                                    keys.Set(e.DropOrigin<g.CameraX+400?Key.D:Key.A,true);
                            }
                        }
                    }
                    InputSystem.QueueStateEvent(keyboard,keys);
                    if(recording==null&&g.Id=="09.03"&&g.OnRoad)
                        recording=player.StartCoroutine(Capture(true));
                    yield return null;
                    if(recording==null)continue;
                    if(!street&&g.Id=="09.03"&&g.Time>1.3f){street=true;yield return Hold(.01f,"street");}
                    if(!opening&&g.ShawarmaFight&&g.Time>2.1f&&g.Flash){opening=true;yield return Hold(.01f,"feast");}
                    if(!meal&&g.Id=="09.05"&&g.Time>1.19f){meal=true;yield return Hold(.01f,"sauce");}
                    if(meal&&g.Id=="09.05"&&g.Beat==1&&g.Time>1.5f)break;
                }
                if(recording!=null)player.StopCoroutine(recording);
                liveMix?.Dispose();
                PlayerPrefs.DeleteKey(player.saveKey);
                Check(!Game.Lost&&street&&opening&&meal&&phases==14,$"feast phases={phases} life={Game.Life}");
            }

            IEnumerator Dialogue(Guid id)
            {
                Time.captureFramerate=24;
                yield return Press(Key.Digit9);
                if(!Game.OnRoad)yield return Press(Key.Backspace);
                for(int i=0;i<650&&Game.Id=="09.01"&&!Game.Lost;i++){
                    var keys=new KeyboardState(Key.D);
                    if(Game.Flow.Selected!="maxim"&&i%8==0&&Game.CanSwitch)keys.Set(Key.Q,true);
                    else if(Game.Enemies.Any(e=>e.Health>0&&e.World>=Game.WorldX))keys.Set(Key.F,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                Check(Game.Id=="09.02"&&Game.Talking&&Game.Talker!=null,"king dialogue");
                Check(Game.Flow.Selected=="maxim","Maxim equipped via Q");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture(true));
                var boss=Game.Talker;
                bool first=false,second=false,attack=false,warning=false;
                for(int i=0;i<205&&!Game.Lost;i++){
                    var keys=new KeyboardState();
                    if(i<24)keys.Set(Key.D,true);
                    keys.Set(Key.F,true);
                    if(Game.Grounded&&Game.Hazards.Any(h=>h.kind==0&&h.x>Game.WorldX&&h.x-Game.WorldX<178))keys.Set(Key.W,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(!Game.Talking)continue;
                    var marks=Session.Draw();
                    if(marks.Any(m=>m.action=="next"||m.action=="skip"))Check(false,"caption captured input");
                    attack|=Game.Hazards.Count>0;
                    var voice=Session.VoiceFor(marks);
                    if(!first&&i>=9&&voice=="g1_line_54"&&boss.Health<boss.MaxHealth){
                        first=true;yield return Hold(.01f,"king");
                    }
                    if(!second&&voice=="g1_line_26"&&Game.LineLeft<2.32f){
                        second=true;yield return Hold(.01f,"reply");
                    }
                    if(!warning&&marks.Any(m=>m.text=="Хвост · прыжок")){
                        warning=true;yield return Hold(.01f,"warning");
                    }
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(first&&second&&attack&&!Game.Talking&&!Game.Lost,"automatic exchange under fire");
                Check(warning,"live defense cue");
                player.StopCoroutine(recording);
                Debug.Log("G1WIN frames="+frame);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Street(Guid id)
            {
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                Time.captureFramerate=24;
                yield return Press(Key.Digit0);
                if(!Game.OnRoad)yield return Press(Key.Backspace);
                for(int i=0;i<60&&!Game.OnRoad;i++)yield return null;
                Check(Game.OnRoad&&Game.Id=="10.01","Murino");
                var recording=player.StartCoroutine(Capture());
                yield return Hold(.47f,"seed");
                Check(Game.Hazards.Any(h=>h.hoodSeed),"ordinary seeds");
                yield return Hold(.7f);
                for(int tick=0;tick<330&&Game.Id=="10.01"&&!Game.Lost;tick++){
                    var keys=new KeyboardState();
                    keys.Set(Key.D,true);
                    if(tick%4==0&&Game.Enemies.Any(e=>e.Health>0&&e.World>=Game.WorldX))keys.Set(Key.F,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                Check(Game.Id=="10.02"&&Game.Talking&&Game.Talker!=null,"live speech");
                var actor=Game.Talker;
                float start=Game.WorldX;
                int hp=actor.Health;
                for(int i=0;i<12;i++){
                    var keys=new KeyboardState();
                    keys.Set(Key.D,true);
                    if(i==1||i==9)keys.Set(Key.F,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Hold(.12f,"dialogue");
                Check(Game.Talking&&Game.WorldX>start&&actor.Health>0&&actor.Health<hp,"moving and dealing damage");
                Check(!Session.Draw().Any(m=>m.action=="next"||m.action=="skip"),"hands free");
                yield return Press(Key.W);
                yield return Hold(1.95f);
                Check(!Game.Talking&&!Game.Lost,"released");
                for(int i=0;i<6;i++)yield return Press(Key.F);
                yield return Hold(.45f,"after");
                Check(actor.Health==0,"finishing shot");
                player.StopCoroutine(recording);
                Debug.Log("G1WIN frames="+frame);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Drill(Guid id)
            {
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                Time.captureFramerate=24;
                yield return Click("bill");
                var recording=player.StartCoroutine(Capture());
                yield return Hold(.8f,"poster");
                yield return Click("bout4");
                yield return Hold(1.1f,"options");
                yield return Click("drill");
                Check(Session.Drill&&Session.Screen==null,"training");
                bool warned=false;
                for(int tick=0;tick<1100&&Session.Screen==null;tick++){
                    var keys=new KeyboardState();
                    if(tick%4==0)keys.Set(Key.F,true);
                    if(Game.CanSlide&&Game.Hazards.Any(h=>h.dx<0&&h.x>=Game.WorldX&&h.x-Game.WorldX<115))
                        keys.Set(Key.S,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(!warned&&Game.Time>1.6f&&Session.Draw().Any(m=>m.text=="Семечки · подкат")){
                        warned=true;
                        yield return Hold(.05f,"coach");
                    }
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(warned&&Session.Screen=="score"&&Session.RoundWon&&Profile==""&&Session.BestMs(4)==0,"unranked win");
                yield return Hold(1.4f,"training-result");
                player.StopCoroutine(recording);
                Debug.Log("G1WIN frames="+frame);
                yield return Click("replay");
                Check(Session.Drill&&Session.Screen==null&&Session.RoundHits==0,"training replay");
                yield return Press(Key.Escape);
                yield return Click("bill");
                Check(!Session.InMatch&&Profile=="","return without writing");
            }

            IEnumerator Controls(Guid id){
                Time.captureFramerate=30;
                int width=Screen.width,height=Screen.height;
                yield return Click("bill");
                yield return Click("bout4");
                yield return Click("fight");
                yield return Button(GamepadButton.Start);
                Check(Session.Screen=="matchPause","pad pause before resize");
                var sizes=new[]{new Vector2Int(1024,768),new Vector2Int(1280,576),new Vector2Int(width,height)};
                for(int index=0;index<sizes.Length;index++){
                    var size=sizes[index];
                    Screen.SetResolution(size.x,size.y,FullScreenMode.Windowed);
                    for(int i=0;i<100&&(Screen.width!=size.x||Screen.height!=size.y);i++)yield return null;
                    yield return null;
                    var cam=player.sceneCamera;
                    Check(cam.pixelWidth==size.x&&cam.pixelHeight==size.y,"viewport "+cam.pixelWidth+"x"+cam.pixelHeight);
                    Check((player.Local(cam.pixelRect.center)-new Vector2(640,360)).sqrMagnitude<.01f,"aim center");
                    yield return Click("resume");
                    Check(Session.Screen==null,"mouse resume after resize");
                    if(size.x*9!=size.y*16){
                        var border=size.x*9>size.y*16?new Vector2(1,size.y/2):new Vector2(size.x/2,1);
                        Check(player.Hit(player.Local(border))==null,"no shot from letterbox");
                    }
                    if(index+1<sizes.Length)yield return Button(GamepadButton.Start);
                }
                yield return Button(GamepadButton.DpadRight);
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture());
                bool prepare=false,defend=false,seen=false;
                for(int tick=0;tick<280&&!defend;tick++){
                    var state=new GamepadState{leftStick=new Vector2(.01f,.03f)};
                    var cue=SliceStage.Lesson(Session);
                    if(cue.key==3&&cue.lead>0&&cue.lead<.7f&&Session.FightKey(3)=="B")prepare=true;
                    if(!seen&&Session.Draw().Any(m=>m.text=="Жми сейчас!")){
                        yield return new WaitForEndOfFrame();
                        File.WriteAllBytes(Path.Combine(folder,"slide.png"),pixels.EncodeToPNG());
                        seen=true;
                    }
                    if(cue.key==3&&cue.lead>0&&cue.lead<.16f){
                        state=state.WithButton(GamepadButton.East);
                        defend=true;
                    }
                    InputSystem.QueueStateEvent(pad,state);
                    yield return null;
                }
                InputSystem.QueueStateEvent(pad,new GamepadState());
                Check(prepare&&seen&&defend&&Game.Sliding,"B on incoming volley");
                yield return Hold(.32f);
                Check(Game.Wounds==0,"seed dodged");
                player.StopCoroutine(recording);
                yield return Button(GamepadButton.Start);
                yield return Click("bill");
                yield return Click("bout1");
                yield return Click("fight");
                bool ram=false,ready=false;
                for(int i=0;i<1200&&Session.Screen==null;i++){
                    var state=new GamepadState{leftStick=Vector2.right};
                    if(!Game.Shield)state.rightTrigger=1;
                    if(Game.Grounded&&Game.OilFlight>0&&Game.OilFlight<.31f)state=state.WithButton(GamepadButton.South);
                    if(Game.CanTransform&&Session.FightKey(8)=="LT"){
                        if(!ready){
                            ready=true;
                            recording=player.StartCoroutine(Capture());
                            yield return Hold(.12f,"turbo");
                        }
                        state.leftTrigger=1;
                    }
                    InputSystem.QueueStateEvent(pad,state);
                    yield return null;
                    ram|=Game.Mushroom;
                }
                InputSystem.QueueStateEvent(pad,new GamepadState());
                Check(ready&&ram&&Session.RoundWon,"RT then LT and stick to finish");
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Mirror(Guid id){
                Time.captureFramerate=24;
                yield return Press(Key.Equals);
                for(int i=0;i<1700&&!Game.Duel&&!Game.Lost;i++){
                    var keys=Game.OnRoad ? new KeyboardState(Key.D,Key.F) :
                        i%5==0?new KeyboardState(Key.Enter):new KeyboardState();
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                Check(Game.Duel,"quarry duel");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture(true));
                bool warning=false,guard=false,opening=false;
                for(int i=0;i<225&&Game.Duel&&!Game.Lost;i++){
                    // Stop inside the first telegraph. Running through it would dodge both attacks.
                    var keys=Game.MirrorStrikes==0&&Game.MirrorThreat
                        ?new KeyboardState(Key.F):new KeyboardState(Key.D,Key.F);
                    if(Game.MirrorThreat&&Game.MirrorStrikes>=1&&Game.MirrorLead<.24f&&Game.Grounded&&!Game.Sliding)
                        keys.Set(Game.MirrorPattern==1?Key.S:Key.W,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(!warning&&Game.MirrorLead>.27f&&Game.MirrorLead<.45f){
                        warning=true;yield return Hold(.01f,"windup");
                    }
                    if(!guard&&Game.MirrorParried&&Game.MirrorRecovery>.3f){
                        guard=true;yield return Hold(.01f,"guard");
                    }
                    if(!opening&&!Game.MirrorParried&&Game.MirrorRecovery>.32f){
                        opening=true;yield return Hold(.01f,"opening");
                    }
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(warning&&guard&&opening&&!Game.Lost,"hit then dodge, block and punish");
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator CounterRun(Guid id){
                Time.captureFramerate=24;
                yield return Press(Key.Digit4);
                if(!Game.OnRoad)yield return Press(Key.Backspace);
                for(int n=0;n<60&&!Game.OnRoad;n++)yield return null;
                Check(Game.Id=="04.01"&&Game.OnRoad,"station counter");
                // Several couriers can dive now. Follow the first one to telegraph a landing.
                SliceGame.Foe runner=null;
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture(true));
                int warning=-1,flight=-1,land=-1,hit=-1,pressed=-1;
                float locked=0,height=0;
                for(int i=0;i<270&&!Game.Lost;i++){
                    var keys=new KeyboardState();
                    if(warning<0){
                        runner=Game.Enemies.FirstOrDefault(e=>e.PounceWindup);
                        if(runner!=null){warning=i;locked=runner.PounceX;}
                    }
                    if(warning<0&&Game.WorldX<1450)keys.Set(Key.D,true);
                    if(runner!=null&&runner.PounceFlight&&flight<0){flight=i;keys.Set(Key.W,true);}
                    if(runner!=null&&runner.PounceImpact>0&&land<0){
                        land=i;height=Game.Height;
                        Check(Math.Abs(locked-runner.World)<.1f,"courier lands on warning");
                    }
                    if(land>=0&&i>land+11&&Game.CanPounce&&pressed<0)pressed=i;
                    if(pressed>=0&&i-pressed<48)keys.Set(Key.X,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(warning>=0&&i==warning+4)yield return Hold(.01f,"lock");
                    if(flight>=0&&i==flight+3)yield return Hold(.01f,"evade");
                    if(hit<0&&Game.StrikeWave>0){
                        hit=i;yield return Hold(.12f,"impact");
                    }
                    if(hit>=0&&i==hit+4)yield return Hold(.01f,"scatter");
                    if(hit>=0&&i>hit+42)break;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Debug.Log($"G1WIN counter warning={warning} flight={flight} landing={land} height={height} X={pressed} impact={hit} victims={Game.StrikeCount}");
                Check(warning>=0&&flight>warning&&land>flight&&height>0&&hit>land&&Game.StrikeCount>=2,"dodge and group reply");
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator StrikeRun(Guid id,bool cart,bool arsenal=false){
                Time.captureFramerate=24;
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                if(cart){
                    yield return Click("bill");
                    yield return Click("bout5");
                    yield return Click("fight");
                }else{
                    yield return Click("settings");
                    yield return Click("audio");
                }
                var recording=player.StartCoroutine(Capture(true));
                if(arsenal){
                    var items=new System.Collections.Generic.HashSet<string>();
                    bool overlap=false,jumped=false,cycle=false;
                    int first=Game.ShotNumber;
                    for(int i=0;i<750&&Session.Screen==null;i++){
                        if(Session.RoundWon)break;
                        var keys=new KeyboardState();
                        bool jump=Game.Grounded&&Game.Hazards.Any(h=>h.kind==SliceGame.CartSkid&&h.x>=Game.WorldX&&h.x-Game.WorldX<180);
                        if(jump){keys.Set(Key.W,true);jumped=true;}
                        if(i==16||i==36||i==108||i>=215)keys.Set(Key.F,true);
                        if(i>0&&i%36==0&&i<=252)cycle=true;
                        if(cycle&&!jump){keys.Set(Key.Q,true);cycle=false;}
                        var foe=Game.Enemies[0];
                        var pos=player.sceneCamera.pixelRect.center+player.scale*new Vector2(foe.World-Game.CameraX-640,-23);
                        InputSystem.QueueStateEvent(mouse,new MouseState{position=pos}.WithButton(MouseButton.Left,i>2));
                        InputSystem.QueueStateEvent(keyboard,keys);
                        yield return null;
                        if(Game.Ram>.28f&&Game.ShotLeft>.14f)overlap=true;
                        if(!Game.Switching&&i%36>=12&&items.Add(Game.Flow.Selected))
                            yield return Hold(.01f,"ride-"+Game.Flow.Selected);
                    }
                    InputSystem.QueueStateEvent(mouse,new MouseState());
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    Debug.Log($"G1WIN arsenal items={items.Count} shots={Game.ShotNumber-first} overlap={overlap} jump={jumped} win={Session.RoundWon} time={Session.RoundMs}");
                    Check(items.Count==7&&Game.ShotNumber-first>=10&&overlap&&jumped&&Session.RoundWon,"cart arsenal");
                }else if(cart){
                    bool shot=false,open=false,hit=false;
                    for(int i=0;i<830&&Session.Screen==null;i++){
                        var keys=new KeyboardState();
                        bool jump=Game.Grounded&&Game.Hazards.Any(h=>h.kind==SliceGame.CartSkid&&h.x>=Game.WorldX&&h.x-Game.WorldX<180);
                        if(jump)keys.Set(Key.W,true);
                        if(i%2==0&&!jump)keys.Set(Key.F,true);
                        InputSystem.QueueStateEvent(keyboard,keys);
                        yield return null;
                        if(!shot&&Game.Hazards.Any(h=>h.kind==4&&h.x-Game.WorldX<205)){
                            shot=true;yield return Hold(.01f,"medusa");
                        }
                        if(!open&&Game.CartOpening>0){open=true;yield return Hold(.01f,"opening");}
                        if(Game.moveTime>0&&Game.MoveText=="ТАРАН В БОРТ")hit=true;
                    }
                    Debug.Log($"G1WIN cart shot={shot} open={open} counter={hit} won={Session.RoundWon} time={Session.RoundMs}");
                    Check(shot&&open&&hit&&Session.RoundWon,"cart counter");
                }else{
                    yield return Click("musicQuieter");yield return Click("musicQuieter");
                    yield return Click("effectsQuieter");
                    Check(Session.MusicVolume==80&&Session.EffectsVolume==90&&Session.VoiceVolume==100,"mix levels");
                    yield return Hold(1.2f,"mix");
                    yield return Press(Key.Escape);yield return Press(Key.Escape);
                    yield return Press(Key.Digit4);
                    if(!Game.OnRoad)yield return Press(Key.Backspace);
                    for(int i=0;i<60&&!Game.OnRoad;i++)yield return null;
                    int pressed=-1;
                    bool landed=false;
                    for(int i=0;i<230&&!Game.Lost;i++){
                        var keys=new KeyboardState();
                        if(pressed<0&&Game.CanPounce&&Game.Enemies.Any(e=>!e.Dormant&&e.World>=Game.WorldX&&e.World-Game.WorldX<350))
                            pressed=i;
                        if(pressed<0)keys.Set(Key.D,true);
                        else if(i-pressed<48)keys.Set(Key.X,true);
                        InputSystem.QueueStateEvent(keyboard,keys);
                        yield return null;
                        if(pressed>=0&&i==pressed+5)yield return Hold(.01f,"takeoff");
                        if(!landed&&Game.Stomps>0){
                            landed=true;yield return Hold(.16f,"strike");
                        }
                        if(pressed>=0&&i>pressed+52)break;
                    }
                    Debug.Log($"G1WIN pounce press={pressed} landed={landed} count={Game.Stomps}");
                    Check(landed&&Game.Stomps==1,"held X single jump");
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return Hold(.35f);
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Arsenal(Guid id){
                Time.captureFramerate=24;
                yield return Press(Key.Digit4);
                if(!Game.OnRoad)yield return Press(Key.Backspace);
                for(int i=0;i<60&&!Game.OnRoad;i++)yield return null;
                Check(Game.Id=="04.01"&&Game.OnRoad,"station route");
                var lob=Game.Enemies.First(e=>e.Lob);
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture(true));
                bool warning=false,flight=false,blast=false,snapped=false;
                int trigger=-1,after=0;
                for(int i=0;i<260&&!Game.Lost&&Game.Id=="04.01";i++){
                    var keys=new KeyboardState();
                    if(lob.OrbTime>0&&lob.Gravity>0&&trigger<0)trigger=i;
                    if(Game.WorldX<865||trigger>=0&&i-trigger>=14)keys.Set(Key.D,true);
                    if(trigger>=0&&i-trigger==14)keys.Set(Key.T,true);
                    bool fire=trigger>=0&&i-trigger>=18;
                    var aim=player.sceneCamera.pixelRect.center+player.scale*new Vector2(427,-192);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=aim}.WithButton(MouseButton.Left,fire));
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(!warning&&lob.Windup>.14f&&lob.Windup<.40f){
                        warning=true;yield return Hold(.01f,"arc");
                    }
                    if(!flight&&trigger>=0&&i-trigger==10){
                        flight=true;yield return Hold(.01f,"spore");
                    }
                    if(!blast&&Game.Fixtures.Any(p=>p.Kind==SliceGame.MaterialPrint.Drum&&p.Spent&&p.Age>.08f)){
                        blast=true;yield return Hold(.01f,"blast");
                    }
                    if(blast&&after>9&&Game.ShotNumber>2&&Game.ShotLeft>.17f&&!snapped){
                        snapped=true;yield return Hold(.01f,"fire");
                    }
                    if(blast&&++after>39)break;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.QueueStateEvent(mouse,new MouseState());
                int shots=Game.ShotNumber;
                for(int n=0;n<10;n++)yield return null;
                Debug.Log($"G1WIN shots={shots} released={Game.ShotNumber} arc={warning} flight={flight} blast={blast} crashes={Game.Crashes} frames={frame}");
                Check(shots>=4&&Game.ShotNumber==shots&&snapped,"held mouse and release");
                Check(warning&&flight&&blast&&Game.Crashes>=2&&!Game.Lost,"lob and chain");
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Square(Guid id,bool benchmark=false,bool deep=false,Coroutine continuous=null)
            {
                Time.captureFramerate=24;
                if(continuous==null){
                    yield return Click("chapters");
                    yield return Click("chapter2");
                    for(int beat=0;beat<12&&!Game.Training;beat++)yield return Press(Key.Enter);
                }
                for(int tick=0;tick<24*35&&!Game.Training;tick++)yield return null;
                Check(Game.Training&&Game.OnRoad,"square lesson");
                if(continuous!=null&&!profile244)yield return Hold(.08f,"lesson244");
                for(int tick=0;tick<24*40&&Game.Id=="02.02"&&!Game.Lost;tick++){
                    var keys=new KeyboardState(Key.D);
                    if(tick%2==0){
                        if(Game.LessonStep==1)keys.Set(Key.W,true);
                        if(Game.LessonStep==2)keys.Set(Key.LeftShift,true);
                        if(Game.LessonStep==3)keys.Set(Key.S,true);
                        if(Game.Life<=Game.MaxLife-SliceGame.WaterHealing&&Game.Drinks>0)keys.Set(Key.Digit1,true);
                    }
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                Check(Game.Id=="02.03"&&Game.OnRoad&&!Game.Lost,"square entered");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                Game.SuppressBlood=dryRun;Game.InkProbe=omitInk;
                bool fixedRoute=benchmark&&Environment.GetCommandLineArgs().Contains("-games1-fixed-combat");
                if(benchmark)Time.captureFramerate=fixedRoute?60:0;
                var recording=benchmark?null:continuous??player.StartCoroutine(Capture(deep));
                if(deep){
                    yield return null;
                    Check(player.music.clip&&player.music.clip.name=="g1_metal_furnace"&&player.music.isPlaying,"furnace live");
                }
                bool rush=false,heal=false,armSeen=false,poolSeen=false,lensSeen=false;
                double start=Time.realtimeSinceStartupAsDouble;
                int measuredFrames=0;
                var times=new System.Collections.Generic.List<float>();
                int upgrades=0;
                for(int tick=0;tick<(benchmark?36000:24*95)&&Game.Id=="02.03"&&!Game.Lost;tick++){
                    if(profile244&&tick==10)player.StartCoroutine(Window244("02.03"));
                    if(benchmark&&!fixedRoute){
                        times.Add(Time.unscaledDeltaTime);
                        measuredFrames++;
                    }
                    if(Game.Points>0&&Game.CanInspect){
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        InputSystem.QueueStateEvent(mouse,new MouseState());
                        yield return Press(Key.C);
                        for(int purchaseIndex=0;purchaseIndex<9&&Game.StatsOpen&&Game.Points>0;purchaseIndex++){
                            string purchase=Game.Defense<SliceGame.StatCap?"defense":Game.Vitality<SliceGame.StatCap?"vitality":"speed";
                            yield return Click(purchase);
                            upgrades++;
                        }
                        if(Game.StatsOpen)yield return Press(Key.Escape);
                    }
                    if(Game.Id!="02.03")break;
                    var foe=Game.Nearest;
                    var keys=new KeyboardState(Game.WorldX>=Game.Goal-90&&foe!=null&&foe.World<Game.WorldX?Key.A:Key.D);
                    if(tick%2==0&&Game.Grounded&&foe!=null&&Math.Abs(foe.World-Game.WorldX)<140)
                        keys.Set(Key.W,true);
                    if(tick%2==0&&Game.Life<=Game.MaxLife-SliceGame.WaterHealing&&Game.Drinks>0){
                        keys.Set(Key.Digit1,true);heal=true;
                    }
                    InputSystem.QueueStateEvent(keyboard,keys);
                    if(Game.CanHit&&foe!=null){
                        float x=foe.World-Game.CameraX,y=foe.Foot-99*foe.Scale+Game.CameraLift;
                        Vector2 point=player.stageCenter+player.scale*new Vector2(x-640,360-y);
                        InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left));
                    }else InputSystem.QueueStateEvent(mouse,new MouseState());
                    double frameStart=fixedRoute?Time.realtimeSinceStartupAsDouble:0;
                    yield return null;
                    if(fixedRoute){
                        // Ignore the simulated 1/60 step, upgrades and screenshots. Measure the actual draw interval.
                        times.Add((float)(Time.realtimeSinceStartupAsDouble-frameStart));
                        measuredFrames++;
                    }
                    if(!rush&&Game.RushActive){rush=true;if(!benchmark)yield return Hold(.01f,"square-rush");}
                    if(!lensSeen&&!benchmark&&Game.Blood.Lens.Count>=5&&Game.Blood.Drops.Any(p=>p.Jet&&p.Y>260)){
                        lensSeen=true;yield return Hold(.01f,"jets");
                    }
                    if(!armSeen&&Game.ArmLineLeft>0&&Game.ArmLineLeft<1.46f&&
                        Session.Draw().Any(m=>m.spokenText==SliceGame.LostArmLine)){
                        armSeen=true;
                        if(!benchmark)yield return Hold(.01f,"arm");
                    }
                    if(!poolSeen&&Game.Blood.Drops.Count(p=>p.Pool)>=4&&Game.ArmLineLeft<1.10f){
                        poolSeen=true;
                        if(!benchmark)yield return Hold(.01f,"ground");
                    }
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.QueueStateEvent(mouse,new MouseState());
                Check(!Game.Lost&&Game.Id=="02.04"&&rush&&heal&&upgrades>0,
                    $"square clear hp={Game.Life:F1} upgrades={upgrades}");
                Check(armSeen&&(dryRun?!poolSeen:poolSeen),"detached arm line and pool setting");
                if(!benchmark)Check(lensSeen,"air jets and screen spray");
                if(benchmark){
                    double duration=fixedRoute?times.Sum():Time.realtimeSinceStartupAsDouble-start;
                    times.Sort();
                    Debug.Log($"G1FPS 02.03 blood={!dryRun} omit={omitInk??"none"} fixed={fixedRoute} frames={measuredFrames} duration={duration:F2} mean={measuredFrames/duration:F1} p95ms={times[(int)(times.Count*.95)]*1000:F1} gpu={SystemInfo.graphicsDeviceName} quality={QualitySettings.names[QualitySettings.GetQualityLevel()]} vsync={QualitySettings.vSyncCount}");
                }else{
                    yield return Hold(.01f,"square-finish");
                    for(int i=0;i<24*30&&Game.Id!="02.07";i++)yield return null;
                    Check(Game.Id=="02.07","gazette");
                    yield return Hold(.35f,"map");
                    if(deep)yield return DeepRoute();
                    if(continuous==null)player.StopCoroutine(recording);
                    for(int i=0;i<24*65&&Game.Id!="03.01"&&!Game.Lost;i++){
                        if(Game.OnRoad){
                            var keys=new KeyboardState(Key.D,Key.LeftShift);
                            if(Game.StationPitOpen&&Game.Grounded&&Game.WorldX>=Game.PitLeft-119&&Game.WorldX<Game.PitLeft)
                                keys.Set(Key.W,true);
                            if(i%6==0&&Game.Life<=Game.MaxLife-SliceGame.WaterHealing&&Game.Drinks>0)keys.Set(Key.Digit1,true);
                            InputSystem.QueueStateEvent(keyboard,keys);
                        }else InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                        yield return null;
                    }
                    Check(Game.Id=="03.01","chapter 2 exit");
                    if(continuous!=null)player.StopCoroutine(recording);
                }
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Duo185(Guid id)
            {
                Time.captureFramerate=24;
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                yield return Click("chapters");yield return Click("chapter4");
                for(int n=0;n<16&&!Game.OnRoad;n++)yield return Press(Key.Enter);
                yield return Press(Key.Escape);yield return Click("save");
                yield return Click("home");
                string saved=Profile;
                Check(Session.Saved&&saved.Length>0,"saved before duo");
                bool rejected=false;
                try{player.WriteProfile("invalid",()=>throw new PlayerPrefsException("simulated storage error"));}
                catch(PlayerPrefsException){rejected=true;}
                Check(rejected&&Profile==saved,"failed write rollback");
                var recording=player.StartCoroutine(Capture(true));
                yield return Hold(.35f,"duo-menu");
                yield return Click("squareDuo");
                var w=Session.SharedRace;
                Check(w!=null&&w.Square,"shared square");
                yield return Press(Key.Escape);
                float elapsed=w.Elapsed;
                yield return Hold(.28f,"duo-pause");
                Check(w.Paused&&elapsed==w.Elapsed,"pause");
                // Probe both layouts through the real keyboard reader without moving the heroes.
                foreach(bool num in new[]{false,true}){
                    var chord=num?new KeyboardState(Key.Numpad4,Key.Numpad8,Key.Numpad0,Key.NumpadEnter)
                        :new KeyboardState(Key.LeftArrow,Key.UpArrow,Key.RightCtrl,Key.RightShift);
                    InputSystem.QueueStateEvent(keyboard,chord);
                    yield return null;
                    var a=player.SharedInput(false,null);
                    var b=player.SharedInput(true,null);
                    Check(a.Axis==0&&!a.Strike&&!a.Jump&&!a.Run&&b.Axis==-1&&b.Jump&&b.Run&&b.Strike,
                        num?"P2 numpad":"P2 arrows");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(num?Key.Numpad6:Key.RightArrow));
                    yield return null;
                    b=player.SharedInput(true,null);
                    Check(b.Axis==1&&!b.Jump&&!b.Run&&!b.Strike,"P2 right and release");
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                yield return Press(Key.Escape);
                bool up=false,back=false,high=false,wide=false;
                for(int tick=0;tick<24*90&&!w.Ended;tick++){
                    var keys=new KeyboardState();
                    void Control(SharedRaceWorld.Hero h,bool first){
                        bool num=w.Wave%2==0;
                        var e=w.Enemies.Where(t=>t.Wave==w.Wave&&t.Body.Health>0)
                            .OrderBy(t=>Math.Abs(t.Body.World-h.World)).FirstOrDefault();
                        float gap=e==null?9999:e.Body.World-h.World;
                        if(gap< -15)keys.Set(first?Key.A:num?Key.Numpad4:Key.LeftArrow,true);
                        else if(gap>178||h.Facing<0)keys.Set(first?Key.D:num?Key.Numpad6:Key.RightArrow,true);
                        if(e!=null&&(!e.Giant||(e.Upper?up:back)))keys.Set(first?Key.F:num?Key.Numpad0:Key.RightCtrl,true);
                        keys.Set(first?Key.LeftShift:num?Key.NumpadEnter:Key.RightShift,true);
                        if(h.Height<0&&tick%2==0)keys.Set(first?Key.W:num?Key.Numpad8:Key.UpArrow,true);
                        if(h.Flying){if(h.Vertical)up=true;else back=true;}
                    }
                    Control(w.Left,true);Control(w.Right,false);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(!high&&Math.Max(w.Left.Height,w.Right.Height)>1340){high=true;yield return Hold(.01f,"duo-high");}
                    if(!wide&&Math.Abs(w.Left.World-w.Right.World)>2150){wide=true;yield return Hold(.01f,"duo-wide");}
                    if(tick==66)yield return Hold(.01f,"duo-play");
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(w.Ended&&w.Defeated==w.Enemies.Count&&up&&back&&high&&wide,
                    $"duo finish wave={w.Wave} x={w.Left.World}/{w.Right.World} up={up} back={back} high={high} wide={wide}");
                yield return Hold(2,"duo-score");
                yield return Press(Key.F2);
                Check(!Session.SharedRace.Ended&&Session.SharedRace.Defeated==0,"rematch");
                yield return Press(Key.Tab);
                Check(Session.SharedRace==null&&Session.Screen=="home"&&saved==Profile,"slot unchanged");
                player.StopCoroutine(recording);
                yield return Click("continue");
                Check(Game.Id=="04.01"&&SnapshotMatches(),"story intact");
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            bool probeDrain, dryRun;
            string omitInk;
            IEnumerator Echo(Guid id,bool wagon){
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click(wagon?"chapter6":"chapter4");
                for(int n=0;n<40&&!Game.OnRoad;n++)yield return Press(Key.Enter);
                Check(Game.Id==(wagon?"06.01":"04.01")&&Game.OnRoad,"echo scene");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture(true));
                int screams=0,heard=-1;
                for(int n=0;n<600&&!Game.Lost;n++){
                    var foe=Game.Enemies.Where(e=>e.Health>0&&!e.NoReward&&!e.Dormant)
                        .OrderBy(e=>Math.Abs(e.World-Game.WorldX)).FirstOrDefault();
                    float dx=foe==null?9999:Math.Abs(foe.World-Game.WorldX);
                    var keys=new KeyboardState();
                    bool move=heard<0&&dx>370;
                    if(move)keys.Set(Key.D,true);
                    if(wagon&&Game.Flow.Selected!="maxim"&&n%9==0&&Game.CanSwitch)keys.Set(Key.Q,true);
                    if(heard<0&&n%5==0&&Game.Height<0)keys.Set(Key.W,true);
                    if(Game.Drinks>0&&Game.Life<=Game.MaxLife-SliceGame.WaterHealing&&n%6==0)keys.Set(Key.Digit1,true);
                    float x=foe==null?980:foe.World-Game.CameraX;
                    float y=foe==null?480:(foe.Top+foe.Foot)*.5f;
                    var point=player.stageCenter+player.scale*new Vector2(x-640,360-y-Game.CameraLift);
                    InputSystem.QueueStateEvent(mouse,new MouseState{position=point}.WithButton(MouseButton.Left,heard<0&&dx<=720));
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(Session.Audio?.Contains("g1_fx_wilhelm")==true){
                        Check(Game.Defeated>=1,"scream on enemy death");
                        screams++;heard=n;
                        Debug.Log($"G1SCREAM {Game.Id} frame={frame} rate=24 kills={Game.Defeated} crashes={Game.Crashes}");
                        Check(player.effects.isPlaying&&player.clips["g1_fx_wilhelm"].length>1,"Wilhelm clip and output");
                        yield return Hold(.02f,"echo-"+Game.Chapter);
                    }
                    if(heard>=0&&n-heard>55)break;
                }
                Check(screams==1,$"Wilhelm once count={screams} crashes={Game.Crashes} weapon={Game.Flow.Selected}");
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }
            IEnumerator DrainRoute(){
                for(int n=0;n<240&&Game.WorldX<Game.PitLeft-146;n++)yield return Press(Key.D,2);
                for(int n=0;n<480&&!Game.StationPitOpen&&!Game.Lost;n++){
                    float x=Game.PitLeft+105-Game.CameraX;
                    var aim=player.stageCenter+player.scale*new Vector2(x-640,360-612-Game.CameraLift);
                    InputSystem.QueueStateEvent(mouse,Game.CanHit?new MouseState{position=aim}.WithButton(MouseButton.Left):new MouseState());
                    yield return null;
                }
                InputSystem.QueueStateEvent(mouse,new MouseState());
                Check(Game.StationPitOpen,$"floor opened damage={Game.EarlyPitDamage} weapon={Game.Flow.Selected}");
                yield return Hold(.12f,"breach");
                for(int n=0;n<120&&!Game.InVault;n++)yield return Press(Key.D,2);
                Check(Game.InDrain,"automatic drainage entry");
                for(int n=0;n<160&&Game.WorldX<1935;n++){
                    var keys=new KeyboardState(Key.D);
                    if(n==27||n==35||n==65||n==73)keys.Set(Key.W,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(n==24)yield return Hold(.01f,"drain");
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                for(int n=0;n<60&&!Game.AtPump;n++)yield return null;
                Check(Game.AtPump,"pump ready");
                yield return Hold(.22f,"pump");
                yield return Press(Key.E);
                Check(Game.InVault&&!Game.InDrain,"connected galleries");
                for(int n=0;n<96&&Game.WorldX>1515;n++)yield return Press(Key.A,2);
            }

            IEnumerator DeepRoute()
            {
                for(int i=0;i<24*40&&!Game.AtHatch&&!Game.Lost;i++){
                    var keys=new KeyboardState();
                    if(Game.Id=="02.08"&&Game.OnRoad){
                        keys.Set(Key.D,true);
                        if(i%2==0&&Game.Life<=Game.MaxLife-SliceGame.WaterHealing&&Game.Drinks>0)keys.Set(Key.Digit1,true);
                    }
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                Check(Game.AtHatch,$"hatch x={Game.WorldX} hp={Game.Life}");
                Check(player.music.clip&&player.music.clip.name=="g1_metal_fault"&&player.music.isPlaying,"fault live");
                if(probeDrain)yield return DrainRoute();
                else yield return Press(Key.E);
                Check(Game.InVault,"entered collector");
                bool high=false,landed=false,wind=false;
                int jump=-1;
                float top=0;
                for(int i=0;i<24*32&&Game.InVault&&!Game.Lost;i++){
                    var keys=new KeyboardState();
                    if(!wind&&Game.Giant.Wind>.28f){
                        wind=true;
                        Check(player.music.clip&&player.music.clip.name=="g1_metal_giant"&&player.music.isPlaying,"titan score");
                        yield return Hold(.01f,"miner");
                    }
                    if(Game.UpperFlight){
                        if(top<1400&&Game.ThrowDistance>=1400)yield return Hold(.01f,"shaft");
                        top=Math.Max(top,Game.ThrowDistance);
                        high=true;
                    }else if(high)landed=true;
                    if((Game.WorldX<1520f||landed)&&Game.WorldX<3540)keys.Set(Key.D,true);
                    if(Game.WorldX>=3540){
                        jump++;
                        if(jump%24==0||jump%24==8)keys.Set(Key.W,true);
                    }
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                Check(landed&&top>1438&&!Game.InVault,$"return from collector top={top} x={Game.WorldX} hp={Game.Life}");
                bool seen=false;
                for(int i=0;i<24*10&&!Game.Lost;i++){
                    var keys=new KeyboardState();
                    if(Game.WorldX<12798&&!Game.Flying)keys.Set(Key.D,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    if(!seen&&Game.Giant!=null&&Game.Giant.Wind>.22f){
                        seen=true;
                        yield return Hold(.01f,"bruiser");
                    }
                    if(Game.Flying)break;
                }
                Debug.Log($"G1WIN 184 collector exit peak={top} x={Game.WorldX} hp={Game.Life} fist={Game.Slams} music={Session.Music}");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(Game.Flying&&!Game.UpperFlight,"horizontal throw");
                for(int i=0;i<60&&Game.Flying;i++)yield return null;
                Check(!Game.Flying&&Game.WorldX<10450,"landed on square");
                Check(player.clips.ContainsKey("g1_fx_crush")&&player.clips["g1_fx_crush"]&&
                      player.clips.ContainsKey("g1_fx_fist")&&player.clips["g1_fx_fist"],"impact clips loaded");
            }

            // Use the live renderer with no camera readback or JPEG writer.
            // One controlled impact in an isolated run keeps the blast location fixed.
            IEnumerator Timing204()
            {
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click("chapter4");
                for(int n=0;n<40&&!Game.OnRoad;n++)yield return Press(Key.Enter);
                Check(Game.OnRoad&&Game.Id=="04.01","station ready for timing");
                yield return Press(Key.B);
                Check(Game.StoreOpen,"open shop for timing");
                Time.captureFramerate=0;
                for(int i=0;i<30;i++)yield return null;
                yield return Sample("shop",3f);
                Check(Game.StoreOpen,"shop stayed visible");
                yield return Click("workshop");
                Check(Game.WorkshopOpen,"open workshop for timing");
                for(int i=0;i<15;i++)yield return null;
                yield return Sample("workshop",2f);
                yield return Click("workshop");
                yield return Press(Key.Escape);
                Check(!Game.StoreOpen&&!Game.InventoryOpen,"back to station");
                for(int i=0;i<6;i++)yield return null;
                var deck=Game.ActiveCanopies.FirstOrDefault(d=>d.Solid&&d.Center-Game.CameraX>310&&d.Center-Game.CameraX<1090);
                Check(deck!=null,"visible station support");
                int before=Game.Collapses;
                bool pit=false;
                Game.DamageEarlySupports(deck.Center,612-deck.Height,6,1,SliceGame.EarlyDeckLimit,null,ref pit);
                Check(!deck.Solid&&!pit&&Game.Collapses>before,"impact collapsed the support");
                yield return Sample("collapse",SliceGame.DeckBlastLife);
                Check(Game.Id=="04.01"&&!Game.Lost,"survived timing");
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            bool profile244;
            IEnumerator Window244(string scene){
                // Read the normal player clock while the very same input loop is running.
                int old=Time.captureFramerate,oldTarget=Application.targetFrameRate;
                Time.captureFramerate=0;
                Application.targetFrameRate=120;
                try{
                    yield return null;
                    var samples=new System.Collections.Generic.List<double>(256);
                    for(int i=1;i<=3;i++){
                        samples.Clear();
                        long peak=0;
                        double start=Time.realtimeSinceStartupAsDouble,last=start;
                        while(last-start<.65){
                            yield return null;
                            if(Game.Id!=scene||Game.Lost||Session.Screen!=null){
                                Debug.LogWarning("G1PERF interrupted "+scene);
                                yield break;
                            }
                            var now=Time.realtimeSinceStartupAsDouble;
                            samples.Add(1000*(now-last));
                            peak=Math.Max(peak,UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong());
                            last=now;
                        }
                        samples.Sort();
                        int n=samples.Count;
                        Debug.Log(FormattableString.Invariant($"G1PERF scene={scene} index={i} frames={n} seconds={last-start:F3} p95ms={samples[(int)Math.Ceiling(.95*n)-1]:F2} allocatedMiB={peak/1048576d:F1} clock={Time.captureFramerate} target={Application.targetFrameRate}"));
                    }
                }finally{Application.targetFrameRate=oldTarget;Time.captureFramerate=old;}
            }

            IEnumerator Arsenal346(Guid id)
            {
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click("chapter10");
                Check(Game.PrepareChapterAudit306(10),"Murino");
                Game.EndDialogue();
                Check(Game.Input("quick:conductor"),"launcher unlocked");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var rec=player.StartCoroutine(Capture(true));
                bool flight=false,blast=false,reload=false;
                for(int i=0;i<119;i++){
                    var state=new KeyboardState();
                    if(i>=11)state.Set(Key.F,true);
                    if(i>46&&i<77)state.Set(Key.D,true);
                    InputSystem.QueueStateEvent(keyboard,state);
                    yield return null;
                    flight|=Game.WrapAir>0;blast|=Game.WrapBurst>0;reload|=Game.Reloading;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                if(Game.CanSlide){
                    Game.Input("slide");
                    for(int i=0;i<14;i++)yield return null;
                }
                Check(Game.PrepareFlight346(true),"pit entry");
                bool below=false;
                for(int i=0;i<122;i++){
                    var keys=new KeyboardState();
                    if(i>=19&&Game.WorldX<Game.PitRight+100&&i<50)keys.Set(Key.D,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    if(i>=46&&Game.Grounded&&Game.Height<0)Game.Input("jump");
                    yield return null;
                    below|=Game.CameraLift< -55;
                }
                Check(Game.PrepareFlight346(false),"luggage entry");
                bool flying=false;
                for(int i=0;i<91;i++){
                    yield return null;
                    flying|=Game.InspectorHeight>90;
                }
                player.StopCoroutine(rec);
                Check(below&&flying,"underground and flying boss");
                Debug.Log($"G1WIN launcher shots={Game.WrapCount} flight={flight} blast={blast} reload={reload}");
                Check(flight&&blast&&Game.WrapCount>=3,"shaurmator combat");
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Manual326(Guid id)
            {
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click("chapter2");
                Check(Game.PrepareChapterAudit306(2),"square entry");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture());
                for(int i=0;i<96&&!Game.NoticeVisible;i++)yield return null;
                Check(Game.NoticeVisible,"strike unlocked");
                yield return Hold(.38f,"card");
                yield return Press(Key.M);
                Check(Session.Screen=="journal","open journal");
                yield return Click("journalGuide");
                yield return Hold(.42f,"manual");
                Check(Session.Draw().Any(m=>m.text=="Наскок"),"manual entry");
                yield return Click("closeJournal");
                Check(Session.Screen==null,"close journal");
                for(int i=0;i<80;i++){
                    var state=new KeyboardState();
                    if(i<15)state.Set(Key.D,true);
                    if(i==15)state.Set(Key.X,true);
                    if(i>34)state.Set(Key.F,true);
                    InputSystem.QueueStateEvent(keyboard,state);
                    yield return null;
                    if(i==20)yield return Hold(.01f,"strike");
                }
                Check(Game.WorldX>SliceGame.Kettle&&!Game.Lost,"play through hint");
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator ChapterAudit306(Guid id)
            {
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click("chapter2");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                for(int chapter=1;chapter<=12;chapter++){
                    Check(Game.PrepareChapterAudit306(chapter),"native chapter "+chapter);
                    if(Game.EarlyInstruction)Game.Input("closeControls");
                    for(int i=0;i<8;i++)yield return null;
                    yield return new WaitForEndOfFrame();
                    Journey214Capture(folder,chapter,Game.Id);
                    var path=Path.Combine(folder,$"{chapter:D2}-{Game.Id}.png");
                    Check(File.Exists(path)&&new FileInfo(path).Length>4096,"visible chapter "+chapter);
                    var details=Path.Combine(folder,"details366");
                    Directory.CreateDirectory(details);
                    Game.EndDialogue();
                    for(int n=0;n<65;n++){
                        var keys=new KeyboardState();
                        if(n<43)keys.Set(Key.D,true);
                        if(n>=17)keys.Set(Key.F,true);
                        if(n==24)keys.Set(Key.Space,true);
                        InputSystem.QueueStateEvent(keyboard,keys);
                        yield return null;
                        if(n==16||n==39||n==62){
                            yield return new WaitForEndOfFrame();
                            Journey214Capture(details,chapter,Game.Id+"-"+n);
                        }
                    }
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Quarry306(Guid id)
            {
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click("chapter2");
                Check(Game.PrepareChapterAudit306(12),"open quarry");
                Check(Game.MaxLife==1000&&Game.Enemies[0].MaxHealth==1000,"two health bars");
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture());
                bool lower=false,upper=false,pursuit=false,falling=false;
                int settle=0;
                for(int i=0;i<24*14&&!Game.Lost;i++){
                    var enemy=Game.Enemies[0];
                    var keys=new KeyboardState();
                    if(Game.WorldX<SliceGame.MirrorStart+365)keys.Set(Key.D,true);
                    else if(Game.Grounded){
                        if(Game.Height<228&&!pursuit)keys.Set(Key.W,true);
                        else if(Game.MirrorThreat&&Game.MirrorLead<.2f)keys.Set(Game.MirrorPattern==1?Key.S:Key.W,true);
                    }
                    if(falling&&pursuit)keys.Set(Key.F,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                    lower|=Game.Grounded&&Game.Height==112;
                    upper|=Game.Grounded&&Game.Height==228;
                    if(!pursuit&&upper&&enemy.Rise>=228){
                        pursuit=true;
                        yield return Hold(.01f,"tiers");
                    }
                    if(!falling&&Game.QuarryLedgeLost>0){
                        falling=true;
                        yield return Hold(.15f,"collapse");
                    }
                    if(falling&&pursuit&&++settle>=45)break;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(lower&&upper&&pursuit&&falling&&!Game.Lost,
                    $"quarry tiers {lower}/{upper}, pursuer {pursuit}, collapse {falling}");
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Performance284()
            {
                yield return Click("chapters");
                yield return Click("chapter9");
                foreach(var (scene,start) in new[]{("09.03",4660),("10.03",SliceGame.MurinoEast),("12.06",SliceGame.MirrorStart)}){
                    Check(Game.PreparePerformance284(scene,start),"performance setup "+scene);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.F));
                    yield return Window244(scene);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                    Check(Game.Id==scene&&Game.OnRoad&&!Game.Lost,"performance sample "+scene);
                }
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Sample(string window,float seconds)
            {
                var intervals=new System.Collections.Generic.List<double>(2048);
                double start=Time.realtimeSinceStartupAsDouble,last=start;
                do {
                    yield return null;
                    double now=Time.realtimeSinceStartupAsDouble;
                    intervals.Add((now-last)*1000);
                    last=now;
                }while(last-start<seconds);
                intervals.Sort();
                int n=intervals.Count;
                Debug.Log($"G1FPS 04.01 window={window} frames={n} duration={last-start:F3} mean={n/(last-start):F1} p95ms={intervals[(int)Math.Ceiling(n*.95)-1]:F1}");
            }

            IEnumerator Review190(Guid id,bool late)
            {
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click(late?"chapter8":"chapter4");
                for(int n=0;n<40&&!Game.OnRoad;n++)yield return Press(Key.Enter);
                Check(Game.OnRoad,"direct chapter start");
                var rec=player.StartCoroutine(Capture(late));
                yield return Hold(.8f,"rack");
                int shots=Game.ShotNumber;
                yield return Click("quick:pistol");
                yield return Hold(.55f,"pistol");
                Check(Game.Flow.Selected=="pistol"&&Game.ShotNumber==shots,"direct pistol no shot");
                yield return Click("quick:mosin");
                yield return Hold(.65f,"rifle");
                Check(Game.Flow.Selected=="mosin"&&Game.ShotNumber==shots,"direct rifle no shot");
                yield return Press(Key.I);
                Check(Game.InventoryOpen&&!Game.StoreOpen,"bag right");
                Check(Game.WheelGear(1)==null,"no wheel through inventory");
                yield return Hold(.8f,"bag");
                Vector2 Point(float x,float y)=>player.stageCenter+player.scale*new Vector2(x-640,360-y);
                int start=Game.Pack.Cell(0);
                float fromX=SliceGame.GridX+55*(start%10)+24,fromY=SliceGame.GridY+48*(start/10)+20;
                for(int i=0;i<=24;i++){
                    var state=new MouseState{position=Point(Mathf.Lerp(fromX,1145,i/24f),Mathf.Lerp(fromY,547,i/24f))};
                    InputSystem.QueueStateEvent(mouse,state.WithButton(MouseButton.Left));
                    yield return null;
                    if(i==19)yield return Hold(.32f,"drag");
                }
                InputSystem.QueueStateEvent(mouse,new MouseState{position=Point(1145,547)});
                yield return null;yield return null;
                Check(Game.Pack.Cell(0)==38&&Game.Flow.Selected=="mosin","drop without switching");
                yield return Hold(.85f,"moved");
                for(int i=0;i<=15;i++){
                    var state=new MouseState{position=Point(Mathf.Lerp(1145,1160,i/15f),Mathf.Lerp(547,148,i/15f))};
                    InputSystem.QueueStateEvent(mouse,state.WithButton(MouseButton.Left));
                    yield return null;
                }
                InputSystem.QueueStateEvent(mouse,new MouseState{position=Point(1160,148)});
                yield return null;yield return null;
                Check(Game.ReserveGear==0&&Game.Flow.Selected=="mosin"&&Game.Pack.Cell(0)==38,"drag into reserve only");
                yield return Hold(.6f,"reserve");
                yield return Press(Key.I);
                yield return Click("quick:swap");
                yield return Hold(.35f,"swap");
                Check(Game.Flow.Selected=="obrez"&&Game.ShotNumber==shots,"swap to spare");
                yield return Click("quick:swap");
                yield return Hold(.35f);
                Check(Game.Flow.Selected=="mosin"&&Game.ShotNumber==shots,"swap back");
                yield return Press(Key.I);
                int first=Game.Pack.Cell(1);
                var pinPoint=Point(706+55*(first%10),404+48*(first/10));
                InputSystem.QueueStateEvent(mouse,new MouseState{position=pinPoint}.WithButton(MouseButton.Right));
                yield return null;
                InputSystem.QueueStateEvent(mouse,new MouseState{position=Point(1145,547)});
                yield return Hold(.8f,"compare");
                Check(Game.PackPin==1&&Game.PackHover==0&&Game.Flow.Selected=="mosin","compare two without equip");
                yield return Click("pack:0");
                Check(Game.Flow.Selected=="obrez","equip in bag");
                yield return Hold(.5f);
                yield return Press(Key.B);
                Check(Game.StoreOpen,"shop left");
                yield return Hold(1.2f,"trade");
                int coins=Game.Coins;
                yield return Click("workshop");
                Check(Game.WorkshopOpen&&Game.StoreOpen,"workshop and pack");
                yield return Hold(.9f,"workshop");
                yield return Click("workshop");
                Check(!Game.WorkshopOpen&&Game.Coins==coins,"leave workshop without buying");
                yield return Click("kitPage");
                Check(Game.KitPage,"equipment shelf");
                yield return Hold(1.6f,"gear234");
                if(late&&Game.Coins>=12){
                    yield return Click("orderKit:14");
                    Check(Game.Flares==1&&Game.Coins==coins-12,"buy a flare");
                    yield return Hold(1.15f,"packed234");
                }
                yield return Click("kitPage");
                if(!late){
                    yield return Click("buyWater");
                    Check(Game.Drinks==1,"buy water once");
                    yield return Hold(.65f,"belt");
                    yield return Click("sellWater");
                    Check(Game.Drinks==0,"sell water once");
                }
                yield return Press(Key.Escape);
                Check(!Game.PanelOpen,"return to play");
                yield return Click("quick:pistol");
                yield return Hold(.24f);
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
                yield return Hold(.38f,"pistol-run");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D,Key.Space));
                yield return Hold(.25f,"pistol-jump");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A));
                yield return Hold(.5f,"pistol-left");
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                for(int n=0;n<40&&!Game.Grounded;n++)yield return null;
                if(!late){
                    yield return Press(Key.S);
                    yield return Hold(.06f,"slide");
                    yield return Hold(.4f);
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                if(late){
                    foreach(string item in new[]{"obrez","maxim"}){
                        yield return Click("quick:"+item);
                        yield return Hold(.2f);
                        Check(Game.Flow.Selected==item,"select "+item);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
                        yield return Hold(.4f,item);
                        InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    }
                }
                yield return Hold(.25f);
                InputSystem.QueueStateEvent(mouse,new MouseState{position=Point(620,330),scroll=new Vector2(0,-120)});
                yield return Hold(.24f);
                Check(Game.Flow.Selected==(late?"special":"mosin"),"wheel selects next available weapon");
                player.StopCoroutine(rec);
            }

            IEnumerator Review189(Guid id,bool shop)
            {
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click("chapter3");
                for(int n=0;n<12&&!Game.OnRoad;n++)yield return Press(Key.Enter);
                Check(Game.OnRoad&&Game.Id=="03.01","chapter entrance");
                if(shop){
                    var rec=player.StartCoroutine(Capture());
                    yield return Hold(.4f,"road");
                    yield return Press(Key.B);
                    Check(Game.StoreOpen,"open kiosk");
                    yield return Hold(1.1f,"shop");
                    int before=Game.Drinks;
                    yield return Click("buyWater");
                    Check(Game.Drinks==before+1&&Game.StoreOpen,"purchase");
                    yield return Click("sellWater");
                    Check(Game.Drinks==before&&Game.StoreOpen,"sale");
                    yield return Hold(.55f);
                    yield return Press(Key.Escape);
                    yield return Press(Key.C);
                    Check(Game.StatsOpen,"stats");
                    yield return Hold(1.1f,"stats");
                    player.StopCoroutine(rec);
                    yield break;
                }
                yield return ThirdChapter();
            }

            IEnumerator ThirdChapter(){
                // Reach the actual scripted stop using the same keyboard path as manual play.
                for(int i=0;i<24*115&&!Game.Lost&&Game.Id!="03.05";i++){
                    var state=new KeyboardState();
                    if(Game.OnRoad){
                        state.Set(Key.D,true);state.Set(Key.LeftShift,true);
                        if(i%5==0)state.Set(Key.F,true);
                        if(i%31==0)state.Set(Key.Space,true);
                        if(Game.Life<55&&Game.Drinks>0&&i%11==0)state.Set(Key.Digit1,true);
                    }else if(i%6==0){
                        if(Game.Id=="03.04")state.Set(Game.Flow.Selected=="mosin"?Key.F:Key.Q,true);
                        else state.Set(Key.Enter,true);
                    }
                    InputSystem.QueueStateEvent(keyboard,state);
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(Game.Id=="03.05","supply event");
                var recording=player.StartCoroutine(Capture());
                yield return Hold(.7f,"supplies");
                yield return Click("two");
                Check(Game.Id=="03.06"&&Game.Ammo==6,"collect supplies");
                yield return Hold(1.2f,"bottle");
                yield return Press(Key.Enter);
                yield return Press(Key.Enter);
                for(int i=0;i<480&&Game.Id=="03.07"&&!Game.Lost;i++){
                    var state=new KeyboardState(Key.D,Key.LeftShift);
                    if(i%6==0)state.Set(Key.F,true);
                    InputSystem.QueueStateEvent(keyboard,state);
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(Game.Id=="03.08"&&Game.Medkits>0,"moonshine");
                yield return Hold(.9f,"cured");
                yield return Press(Key.Enter);
                yield return Hold(.9f);
                yield return Press(Key.Enter);
                Check(Game.Id=="03.10","button ready");
                yield return Hold(.8f,"button");
                yield return Click("turbo");
                yield return Hold(.8f,"morph");
                yield return Press(Key.Enter);
                Check(Game.Mushroom&&Game.Id=="03.12","first fungus");
                // Briefly stand still so the first ranks have time to telegraph and strike.
                for(int i=0;i<24&&Game.WorldX<10324;i++){
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
                    yield return null;
                }
                for(int i=0;i<39&&!Game.RushFighters.Any(e=>e.Spent);i++){
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    yield return null;
                }
                Check(Game.RushFighters.Any(e=>e.Spent)&&Game.Id=="03.12","first assault");
                Check(player.music.clip&&player.music.clip.name=="g1_metal_pressure"&&player.music.isPlaying,"assault score");
                yield return Hold(.05f,"assault");
                if(profile244)player.StartCoroutine(Window244("03.12"));
                for(int i=0;i<(profile244?1200:150)&&Game.Id=="03.12";i++){
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.D));
                    yield return null;
                    if(i==13&&!profile244)yield return Hold(.05f,"crowd");
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                yield return null;
                Check(Game.Scattered==30&&!Game.Mushroom&&Game.Id=="03.13","thirty contacts");
                yield return Hold(1.2f,"return");
                yield return Press(Key.Enter);
                yield return Press(Key.T);
                Check(Game.RoadRam&&Game.Mutant,"shared mushroom");
                yield return Hold(.55f,"fungus");
                player.StopCoroutine(recording);
            }

            // Same player and input devices from the choice to the wagon. No chapter
            // jumps, state injection, save edits or manual profile access.
            IEnumerator Journey204(Guid id){
                yield return Opening181(id,true);
                Check(Game.Id=="03.01","continuity after the square");
                for(int n=0;n<18&&!Game.OnRoad;n++)yield return Press(Key.Enter);
                yield return ThirdChapter();
                string lastScene="";
                bool won=false,entered=false,lipJump=false;
                bool stationPrint=false,metroPrint=false;
                for(int i=0;i<24*360&&!Game.Lost;i++){
                    var g=Game;
                    if(i%360==0)Debug.Log($"G1JOURNEY step={g.Id} x={g.WorldX} y={g.Height} life={g.Life} panel={g.PanelOpen}");
                    if(g.OnRoad&&g.Height<0){
                        var escape=new KeyboardState(Key.D);
                        if(g.Grounded&&i%3==1){
                            escape.Set(Key.W,true);escape.Set(Key.F,true);
                            lipJump=true;
                        }
                        InputSystem.QueueStateEvent(keyboard,escape);
                        InputSystem.QueueStateEvent(mouse,new MouseState());
                        yield return null;
                        continue;
                    }
                    if(lipJump){Debug.Log($"G1JOURNEY pit jump at {g.Id} x={g.WorldX}");lipJump=false;}
                    if(lastScene!=g.Id){
                        lastScene=g.Id;
                        Debug.Log($"G1JOURNEY {g.Id} hp={g.Life:F1} water={g.Drinks} coins={g.Coins} attempts={g.Attempt}");
                    }
                    if(g.Id=="04.07")won=true;
                    if(snapshotsOnly&&((!stationPrint&&g.Arena&&g.Chapter==4)||
                        (!metroPrint&&g.OnRoad&&g.Chapter==5&&g.Time>.7f))){
                        bool station=g.Chapter==4;
                        if(station)stationPrint=true;else metroPrint=true;
                        yield return new WaitForEndOfFrame();
                        Journey214Capture(folder,g.Chapter,station?"station":"metro");
                    }
                    if(g.Chapter==6)entered=true;
                    if(entered&&g.Id!="06.01")break;
                    var keys=new KeyboardState();
                    var pointer=new MouseState();
                    if(g.OnRoad||g.Arena){
                        if(g.CanInspect&&g.Points>0&&!g.PanelOpen&&i%27==1){
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                            InputSystem.QueueStateEvent(mouse,new MouseState());
                            yield return Press(Key.C);
                            for(int p=0;g.StatsOpen&&g.Points>0&&p<9;p++)
                                yield return Click(g.Defense<SliceGame.StatCap?"defense":g.Vitality<SliceGame.StatCap?"vitality":"speed");
                            if(g.StatsOpen)yield return Press(Key.Escape);
                            continue;
                        }
                        keys.Set(Key.D,true);
                        if(g.Arena){
                            if(g.Grounded&&g.OilFlight>0&&g.OilFlight<.34f)keys.Set(Key.W,true);
                            if(g.CanTransform&&i%2==0)keys.Set(Key.T,true);
                            else if(!g.Shield&&i%2==0)keys.Set(Key.F,true);
                        }else if(g.EngineAlive){
                            if(g.EngineJumpCue&&g.Grounded)keys.Set(Key.W,true);
                            float x=g.EngineWorld-g.CameraX;
                            if(x>0&&x<1280&&i%2==0)pointer=new MouseState{position=player.stageCenter+
                                player.scale*new Vector2(x-640,360-542)}.WithButton(MouseButton.Left);
                        }else{
                            if(g.Id=="05.02"&&!g.Bounced&&i%2==0)keys.Set(Key.T,true);
                            else if(g.Chapter==6&&g.Flow.Selected!="maxim"&&g.CanSwitch&&i%8==0)keys.Set(Key.Q,true);
                            else if(g.Chapter==6||i%4==0)keys.Set(Key.F,true);
                            if(g.Grounded&&g.Nearest!=null&&Math.Abs(g.Nearest.World-g.WorldX)<160&&i%2==0)keys.Set(Key.W,true);
                            if(!g.Mushroom&&i%23==1)keys.Set(Key.LeftShift,true);
                        }
                        if(g.BagAvailable&&g.Life<g.MaxLife-20&&i%6==1){
                            if(g.Drinks>0)keys.Set(Key.Digit1,true);
                            else if(g.Medkits>0)keys.Set(Key.Digit2,true);
                        }
                    }else if(i%8==0)keys.Set(Key.Enter,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    InputSystem.QueueStateEvent(mouse,pointer);
                    yield return null;
                }
                Check(won&&entered&&!Game.Lost&&Game.Id!="06.01","continuous I through VI");
            }

            IEnumerator Opening181(Guid id,bool continuous=false)
            {
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                yield return Click("chapters");
                yield return Click("chapter1");
                if(continuous){
                    Time.captureFramerate=24;
                    for(int n=0;n<24*40&&Game.Id!="01.03";n++)yield return null;
                }else{
                    var center=new MouseState{position=player.sceneCamera.pixelRect.center};
                    InputSystem.QueueStateEvent(mouse,center);
                    yield return null;
                    InputSystem.QueueStateEvent(mouse,center.WithButton(MouseButton.Left));
                    yield return null;
                    InputSystem.QueueStateEvent(mouse,center.WithButton(MouseButton.Left,false));
                    yield return null;
                    Check(Game.Id=="01.02"&&Game.Beat==0,"cinematic click advances exactly once");
                    for(int n=0;n<16&&Game.Id!="01.03";n++)yield return Press(Key.Enter);
                }
                Check(Game.Id=="01.03","pills");
                Time.captureFramerate=24;
                var recording=player.StartCoroutine(Capture(!continuous));
                yield return Hold(.55f,"pills");
                yield return Click("wake");
                if(continuous){
                    for(int n=0;n<24*14&&!Game.EarlyInstruction;n++)yield return null;
                    Check(Game.EarlyInstruction,"instruction visible");
                    yield return Click("closeControls");
                    Check(!Game.EarlyInstruction,"instruction dismissed");
                }
                bool jumped=false,left=false,car=false,picked=false,answer=false,door=false,falling=false,walking=false;
                for(int i=0;i<24*92&&Game.Chapter==1&&!Game.Lost;i++){
                    var keys=new KeyboardState();
                    if(Game.OnRoad){
                        keys.Set(Key.D,true);
                        keys.Set(Key.LeftShift,true);
                        if(!door&&Game.Id=="01.08"&&Game.WorldX>6500&&Game.Grounded){
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                            for(int side=1;side>=-1;side-=2){
                                Vector2 aim=player.stageCenter+player.scale*new Vector2(Game.X+side*245-640,35);
                                InputSystem.QueueStateEvent(mouse,new MouseState{position=aim});
                                yield return null;
                                yield return Hold(.18f,side==1?"door":"door-left");
                                Check(Game.Tracking&&Game.Facing==side,"armed idle at the door");
                            }
                            InputSystem.QueueStateEvent(mouse,new MouseState());
                            door=true;
                        }
                        if(Game.WorldX>570&&!jumped){keys.Set(Key.Space,true);jumped=true;}
                        if(jumped&&!left&&Game.Height>60){
                            yield return Hold(.04f,"jump-right");
                            InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.A));
                            yield return Hold(.08f,"jump-left");
                            left=true;
                        }
                        if(Game.Id=="01.06"&&Game.WorldX>3500&&!picked){
                            keys.Set(Key.Space,true);picked=true;
                        }
                    }else if(!answer&&Game.Id=="01.08"&&Game.Beat==1&&Game.Time>.45f){
                        yield return Hold(.05f,"answer");answer=true;
                    }else if(Game.Id=="01.06"&&Game.Beat==1&&!falling&&Game.Time>.85f){
                        yield return Hold(.05f,"falling");falling=true;
                    }else if(Game.Id=="01.06"&&Game.Beat==2&&!walking&&Game.Time>.6f){
                        yield return Hold(.05f,"approach");walking=true;
                    }else if(!car&&Game.Id=="01.06"&&Game.Beat==0&&Game.Time>1){
                        yield return Hold(.08f,"driver");car=true;
                    }
                    InputSystem.QueueStateEvent(keyboard,keys);
                    yield return null;
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                Check(jumped&&left&&car&&picked&&answer&&door&&Game.Id=="02.01","first chapter automatic and two jumps");
                if(continuous){yield return Square(id,false,true,recording);yield break;}
                player.StopCoroutine(recording);
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            IEnumerator Wide()
            {
                Check(!Session.Saved && Profile=="","fresh wide");
                yield return Click("chapters");
                yield return Click("mode");
                yield return Click("chapter1");
                for(int beat=0;beat<12&&Game.Id!="01.03";beat++)yield return Press(Key.Enter);
                Check(Session.InPractice&&Game.Id=="01.03","wide intro choice");
                yield return Click("sleep");
                Check(Session.SleepRoute&&Session.Screen==null,"sleep ending");
                yield return Press(Key.Enter);
                Check(Session.Screen=="chapterResult"&&Profile=="","sleep report without save");
            }

            IEnumerator ExtendedRoute(Guid id,bool white)
            {
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click(white?"chapter8":"chapter6");
                string target=white?"08.03":"06.01";
                float oldEnd=white?SliceGame.Beta152HollandExit:SliceGame.Beta152WagonExit;
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                Coroutine recording=null;
                bool reached=false,visible=false,finished=false;
                for(int i=0;i<24*180&&!Game.Lost;i++){
                    var g=Game;
                    if(reached&&g.Id!=target){finished=true;break;}
                    var keys=new KeyboardState();
                    if(g.OnRoad){
                        keys.Set(Key.D,true);
                        if(g.Height<0&&g.Grounded||!white&&g.CanJump&&i%13==0&&
                            g.ActiveCanopies.Any(c=>c.Center>g.WorldX&&c.Center-g.WorldX<180&&c.Height<310))keys.Set(Key.W,true);
                        if(g.WhiteMarch&&g.Flow.Selected!="gas"&&i%8==0&&g.CanSwitch)keys.Set(Key.E,true);
                        else if(!white&&g.Flow.Selected!="maxim"&&i%8==0&&g.CanSwitch)keys.Set(Key.Q,true);
                        else if(g.Enemies.Any(e=>e.Health>0&&Math.Abs(e.World-g.WorldX)<850))keys.Set(Key.F,true);
                        if(g.Drinks>0&&g.BagAvailable&&g.Life<=g.MaxLife-SliceGame.WaterHealing&&i%6==1)
                            keys.Set(Key.Digit1,true);
                    }
                    else if(i%12==0)keys.Set(Key.Enter,true);
                    InputSystem.QueueStateEvent(keyboard,keys);
                    if(g.Id==target&&g.OnRoad&&g.WorldX>oldEnd-450&&recording==null){
                        recording=player.StartCoroutine(Capture(true));
                    }
                    yield return null;
                    if(recording!=null&&g.Id==target&&g.WorldX>oldEnd+150){
                        reached=true;
                        if(!visible&&g.ActiveCanopies.Any(c=>c.Home>oldEnd&&Math.Abs(c.Center-g.WorldX)<500)&&
                            (!white||Session.Draw().Any(m=>m.art=="whitewalk"))){
                            visible=true;
                            yield return Hold(.01f,white?"white-walk":"extended-wagon");
                        }
                    }
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                if(recording!=null)player.StopCoroutine(recording);
                Check(reached&&visible&&finished&&!Game.Lost,$"extended route {target} reached={reached} visible={visible} finished={finished} hp={Game.Life}");
                PlayerPrefs.DeleteKey(player.saveKey);
            }

            public IEnumerator Run(string phase, Guid id)
            {
                Application.runInBackground = true;
                InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
                keyboard = InputSystem.AddDevice<Keyboard>();
                mouse = InputSystem.AddDevice<Mouse>();
                pad = InputSystem.AddDevice<Gamepad>();
                InputSystem.onAfterUpdate += Current;
                yield return new WaitForSecondsRealtime(.6f);
                Check(Session.Screen == "home", "menu");
                Debug.Log($"G1WIN size {player.sceneCamera.pixelWidth}x{player.sceneCamera.pixelHeight}");
                if(phase=="pack190"||phase=="arms190")yield return Review190(id,phase=="arms190");
                else if(phase=="fungus189"||phase=="shop189")yield return Review189(id,phase=="shop189");
                else if (phase=="duo185")yield return Duo185(id);
                else if(phase=="echo4"||phase=="echo6")yield return Echo(id,phase=="echo6");
                else if(phase=="floor"||phase=="jets"||phase=="lens"){omitInk=phase;yield return Square(id,true);}
                else if(phase=="timing204")yield return Timing204();
                else if(phase=="perf284")yield return Performance284();
                else if(phase=="arsenal346")yield return Arsenal346(id);
                else if(phase=="manual326")yield return Manual326(id);
                else if(phase=="chapters306")yield return ChapterAudit306(id);
                else if(phase=="quarry306")yield return Quarry306(id);
                else if(phase=="dry188"){dryRun=true;yield return Square(id,true);}
                else if(phase=="drain187"){probeDrain=true;yield return Square(id,false,true);}
                else if(phase=="journey214"){
                    profile244=Environment.GetCommandLineArgs().Contains("-games1-profile244");
                    lessonVideo=!profile244&&Environment.GetCommandLineArgs().Contains("-games1-lesson244");
                    snapshotsOnly=Environment.GetCommandLineArgs().Contains("-games1-snapshots-only");
                    yield return Journey204(id);
                    yield return Journey214(id);
                }
                else if(phase=="journey204")yield return Journey204(id);
                else if(phase=="title255"){
                    titleVideo=snapshotsOnly=true;
                    yield return Opening181(id,true);
                    Check(lessonFrames==TitleFrames,"opening clip complete");
                }
                else if(phase=="route186")yield return Opening181(id,true);
                else if(phase=="counter76")yield return CounterRun(id);
                else if(phase=="rush73"||phase=="cart73"||phase=="cart82")yield return StrikeRun(id,phase!="rush73",phase=="cart82");
                else if(phase=="mirror")yield return Mirror(id);
                else if(phase=="controls")yield return Controls(id);
                else if(phase=="arsenal")yield return Arsenal(id);
                else if(phase=="square"||phase=="pace182"||phase=="deep184")yield return Square(id,phase=="pace182",phase=="deep184");
                else if(phase=="wagon152"||phase=="white152")yield return ExtendedRoute(id,phase=="white152");
                else if(phase=="series")yield return Series();
                else if(phase=="feast")yield return Feast(id);
                else if(phase=="dialogue")yield return Dialogue(id);
                else if(phase=="street")yield return Street(id);
                else if(phase=="drill")yield return Drill(id);
                else if(phase=="opening181")yield return Opening181(id);
                else if(phase=="wide")yield return Wide();
                else if(phase=="save")yield return Save();
                else yield return Resume(id);
                liveMix?.Dispose();
                InputSystem.onAfterUpdate -= Current;
                Debug.Log("G1WIN PASS");
                Application.Quit(0);
            }
        }
    }
}
#endif
