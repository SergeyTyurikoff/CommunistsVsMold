using System;
using System.Text.Json;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using Microsoft.JSInterop;
using Kommunisty.Games1;
public class Program {
 static SliceGame game;
 static readonly JsonSerializerOptions Opt = new JsonSerializerOptions { IncludeFields=true,DefaultIgnoreCondition=System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingDefault };
 public static async System.Threading.Tasks.Task Main(string[] args) {
    await WebAssemblyHostBuilder.CreateDefault(args).Build().RunAsync();
 }
 [JSInvokable] public static void StartGame(string content) => game=new SliceGame(JsonSerializer.Deserialize<CampaignData>(content,Opt));
 [JSInvokable] public static string Frame(double seconds,int axis,string key,float x,float y) {
    if(key=="aim")game.AimFire(x,y);
    else if(!string.IsNullOrEmpty(key))game.Input(key);
    game.Tick((float)seconds,axis);
    return JsonSerializer.Serialize(new{ id=game.Id,done=game.Flow.Done, x=game.WorldX, beat=game.Beat, active=game.Active, panel=game.PanelOpen, canAim=!game.PanelOpen&&(game.OnRoad||game.Arena||game.Id=="03.04"||game.Id=="02.09"), draw=SliceStage.Compose(game)},Opt);
 }
}
