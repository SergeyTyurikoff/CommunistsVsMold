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
 [JSInvokable] public static string Frame(double seconds,int axis,string key,string click,float x,float y,bool pointer) {
    session.Advance((float)seconds,axis,key,click,x,y,pointer);
    var game=session.Game;
    return JsonSerializer.Serialize(new{ id=game.Id,sound=session.Audio,volume=session.Volume,menu=session.Screen,
        save=session.TakeSave(), done=game.Flow.Done, x=game.WorldX, beat=game.Beat, active=game.Active,
        panel=game.PanelOpen, canAim=session.CanAim, draw=session.Draw()},Opt);
 }
}
