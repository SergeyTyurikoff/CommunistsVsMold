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
    // Exercise the shipped player twice. No window messages, desktop input or changes to the main save.
    public sealed partial class SlicePlayer
    {
        partial void ConfigureWindowsCheck()
        {
            var args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-games1-check");
            if (i < 0) return;
            if (i + 2 >= args.Length || !Guid.TryParseExact(args[i + 1], "N", out var id)
                || (args[i + 2] != "save" && args[i + 2] != "resume" && args[i + 2] != "wide" && args[i + 2] != "drill" && args[i + 2] != "street" && args[i + 2] != "dialogue" && args[i + 2] != "series" && args[i + 2] != "arsenal" && args[i + 2] != "mirror" && args[i + 2] != "counter76" && args[i + 2] != "rush73" && args[i + 2] != "cart82" && args[i + 2] != "cart73" && args[i + 2] != "feast" && args[i + 2] != "controls" && args[i + 2] != "square" && args[i + 2] != "wagon152" && args[i + 2] != "white152"))
            {
                Application.Quit(2);
                throw new ArgumentException("Expected -games1-check <guid:N> save|resume|feast|wide|drill|street|dialogue|series|arsenal|mirror|controls|counter76|rush73|cart73|cart82|square|wagon152|white152");
            }
            isolatedCheck=true;
            saveKey += ".check." + id.ToString("N");
            StartCoroutine(new WindowsCheck(this).Run(args[i + 2], id));
        }

        sealed class WindowsCheck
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
                        File.WriteAllBytes(Path.Combine(folder, $"{frame++:D5}.jpg"), pixels.EncodeToJPG(94));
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
                yield return new WaitForEndOfFrame();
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
                Check(Game.Training&&Game.OnRoad,"lesson");
                Debug.Log($"G1WIN lesson start {frame}");
                yield return Hold(.8f,"lessonStart");
                yield return Press(Key.W);
                yield return Hold(.93f,"lessonJump");
                yield return Press(Key.L,17);
                yield return Press(Key.LeftShift);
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
                var runner=Game.Enemies.Single(e=>e.PounceEnabled);
                folder=Path.Combine(Application.temporaryCachePath,"Games1-"+id.ToString("N"));
                Directory.CreateDirectory(folder);
                Debug.Log("G1WIN captures="+folder);
                var recording=player.StartCoroutine(Capture(true));
                int warning=-1,flight=-1,land=-1,hit=-1,pressed=-1;
                float locked=0,height=0;
                for(int i=0;i<270&&!Game.Lost;i++){
                    var keys=new KeyboardState();
                    if(runner.PounceWindup&&warning<0){warning=i;locked=runner.PounceX;}
                    if(warning<0&&Game.WorldX<1450)keys.Set(Key.D,true);
                    if(runner.PounceFlight&&flight<0){flight=i;keys.Set(Key.W,true);}
                    if(runner.PounceImpact>0&&land<0){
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

            IEnumerator Square(Guid id)
            {
                Time.captureFramerate=24;
                yield return Click("chapters");
                yield return Click("chapter2");
                for(int beat=0;beat<12&&!Game.Training;beat++)yield return Press(Key.Enter);
                Check(Game.Training&&Game.OnRoad,"square lesson");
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
                var recording=player.StartCoroutine(Capture(true));
                bool rush=false,heal=false;
                int upgrades=0;
                for(int tick=0;tick<24*95&&Game.Id=="02.03"&&!Game.Lost;tick++){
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
                    yield return null;
                    if(!rush&&Game.RushActive){rush=true;yield return Hold(.01f,"square-rush");}
                }
                InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                InputSystem.QueueStateEvent(mouse,new MouseState());
                yield return Hold(.01f,"square-finish");
                player.StopCoroutine(recording);
                liveMix?.Dispose();
                Check(!Game.Lost&&Game.Id=="02.04"&&rush&&heal&&upgrades>0,
                    $"square clear hp={Game.Life:F1} upgrades={upgrades}");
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
                if(phase=="counter76")yield return CounterRun(id);
                else if(phase=="rush73"||phase=="cart73"||phase=="cart82")yield return StrikeRun(id,phase!="rush73",phase=="cart82");
                else if(phase=="mirror")yield return Mirror(id);
                else if(phase=="controls")yield return Controls(id);
                else if(phase=="arsenal")yield return Arsenal(id);
                else if(phase=="square")yield return Square(id);
                else if(phase=="wagon152"||phase=="white152")yield return ExtendedRoute(id,phase=="white152");
                else if(phase=="series")yield return Series();
                else if(phase=="feast")yield return Feast(id);
                else if(phase=="dialogue")yield return Dialogue(id);
                else if(phase=="street")yield return Street(id);
                else if(phase=="drill")yield return Drill(id);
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
