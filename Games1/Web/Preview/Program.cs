using System;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using Kommunisty.Games1;
public class Program {
 static GameSession session;
 static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields=true,DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault };
 public static async System.Threading.Tasks.Task Main(string[] args) {
    await WebAssemblyHostBuilder.CreateDefault(args).Build().RunAsync();
 }
 [JSInvokable] public static void StartGame(string content,string stored) =>
    session=new GameSession(JsonSerializer.Deserialize<CampaignData>(content,Opt),stored);
 [JSInvokable] public static string Frame(double seconds,int axis,string key,string click,float x,float y,bool pointer,int buttons,float lx,float ly,float rx,float ry,bool moved,bool runHeld,bool fireHeld,bool mouseHeld) {
    if(moved)session.MouseMoved();
    session.Frame((float)seconds,axis,key,click,x,y,pointer,buttons,lx,ly,rx,ry,runHeld,fireHeld,mouseHeld);
    var game=session.Game;
    var frame=session.Draw();
    return JsonSerializer.Serialize(new{ id=game.Id,music=session.Music,gain=session.ScoreGain,archive=session.VoiceFor(frame),paused=session.AudioPaused,sound=session.Audio,
        levels=session.Audio==null?null:Array.ConvertAll(session.Audio.Split(','),name=>new[]{session.EffectGain(name,false),session.EffectGain(name,true)}),volume=session.Volume,mix=new[]{session.MusicVolume,session.VoiceVolume,session.EffectsVolume},strikeKey=session.StrikeKey,menu=session.Screen,
        keys=session.Bindings,binding=session.Binding,commands=GameSession.Commands,save=session.TakeSave(), done=game.Flow.Done, feastEnded=game.Id==SliceFlow.Shawarma&&(game.Lost||game.ShawarmaWon), x=game.WorldX, beat=game.Beat, active=game.Active,
        panel=game.PanelOpen, canAim=session.CanAim, draw=frame},Opt);
 }
}
