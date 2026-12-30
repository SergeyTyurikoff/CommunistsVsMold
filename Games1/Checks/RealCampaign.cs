using Kommunisty.Games1;
using System;
using System.IO;
using System.Text.Json;
using System.Linq;
class RealCampaign {
    static void Check(bool ok,string msg){if(!ok)throw new Exception(msg);}
    static string State(CampaignFlow f) => string.Join("/", f.CurrentScene.id,f.Form,f.Blackout,f.InChariot,f.ThirstActive,f.ItemsConfiscated,f.TabletInHand,string.Join(",",f.Items),string.Join(",",f.Skills));
    // Automated regressions are allowed to fail; never invoke Windows' unhandled-exception dialog.
    static int Main(string[] args) {
        try {
            return RunChecks(args);
        } catch(Exception error) {
            Console.Error.WriteLine("CHECK FAILED: " + error);
            return 1;
        }
    }
    static int RunChecks(string[] args) {
        if(CampaignFlowChecks.Main()!=0) return 1;
        var data=JsonSerializer.Deserialize<CampaignData>(File.ReadAllText(Path.Combine(AppContext.BaseDirectory,"campaign.json")),new JsonSerializerOptions{IncludeFields=true});
#if LONG_LEVELS
        if(args.Length==0||args.Length==1&&args[0]=="--366"){
            SliceGame.Beta366(data);
            if(args.Length!=0){SliceGame.Opening180Checks(data);return 0;}
        }
        if(args.Length==0||args.Length==1&&args[0]=="--346"){
            SliceGame.Beta346(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--326"){
            SliceGame.Release326(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--chapters306"){
            SliceGame.ChapterAudit306(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--284"){
            SliceGame.Release284(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--274"){
            SliceGame.Release274(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--264"){
            SliceGame.Release264(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--255"){
            SliceGame.First255(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--254"){
            SliceGame.Release254(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--244"){
            SliceGame.Terrain237(data);
            SliceGame.Release244(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--234"){
            SliceGame.Kit234(data);
            SliceGame.Wave234(data);
            SliceGame.Boss234(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--224"){
            SliceGame.Wallet215(data);
            SliceGame.Assault216(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--214"){
            SliceGame.Revision214(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--pack190"){
            SliceGame.EquipmentChecks190(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--audio188"){
            RushChecks.ScreamChecks(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--deep184"){
            SliceGame.DeepChecks(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--square185"){
            SquareChecks.Run(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==1&&args[0]=="--shared-race"){SharedRaceChecks.Run(data);return 0;}
        if(args.Length==0||args.Length==1&&args[0]=="--ink182"){
            SliceGame.InkChecks(data);
            if(args.Length!=0)return 0;
        }
        if(args.Length==1&&args[0]=="--momentum"){SliceGame.MomentumChecks(data);return 0;}
        if(args.Length==1&&args[0]=="--opening180"){SliceGame.Opening180Checks(data);return 0;}
        if(args.Length==3&&args[0]=="--route"){
            RouteChecks.RunRoute(data,int.Parse(args[1]),args[2]);return 0;
        }
        if(args.Length==0||args.Length==1&&args[0]=="--pressure"){
            SliceGame.PressureChecks(data);
            if(args.Length!=0)return 0;
        }
        if((args.Length==5||args.Length==6)&&args[0]=="--journey"){
            PaceChecks.Run(data,int.Parse(args[1]),int.Parse(args[2]),args[3],int.Parse(args[4]),args.Length==6?args[5]:"defense");return 0;
        }
        if((args.Length==4||args.Length==5)&&args[0]=="--pace"){
            PaceChecks.Run(data,int.Parse(args[1]),int.Parse(args[2]),args[3],0,args.Length==5?args[4]:"defense");return 0;
        }
#endif
        SliceFlowChecks.Run(data);
        SliceGameChecks.Run(data,args);
        var f=new CampaignFlow(data);
        Check(data.scenes.Length==103,"count");
        Check(f.JumpToScene("01.03") && f.ChooseIntro(false) && f.IsFinished && !f.Advance(),"sleep");
        f.Restart();
        var copy=new CampaignFlow(data);
        int n=0;
        do {
            ++n;
            var s=f.CurrentScene;
            Check(!string.IsNullOrWhiteSpace(s.text) && !s.text.Contains("(заполнить)") && s.assets.Length>0,s.id);
            Check(copy.JumpToScene(s.id) && State(f)==State(copy),"replay "+s.id);
            if(s.id=="06.01")Check(f.Items.Contains("maxim"),"Maxim");
            if(s.id=="06.06" || s.id=="07.01" || s.id=="07.02")Check(f.TabletInHand,"tablet retained");
            if(s.id=="07.03")Check(!f.TabletInHand,"tablet consumed");
            if(s.id=="07.08")Check(f.Items.Contains("maxim")&&!f.Items.Contains("conductor")&&!f.Items.Contains("tablet"),"return");
            if(s.id=="10.12")Check(f.Form==CampaignForm.Normal,"face");
            if(f.IsFinished)break;
            Check(f.NeedsIntroChoice?f.ChooseIntro(true):f.Advance(),"advance");
        }while(n<110);
        Check(n==102 && f.Blackout && !f.Advance() && !f.JumpToScene("12.09"),"end");
        Console.WriteLine("Real JSON passed. 103 entries, 102 wake checkpoints, sleep ending, reset, Maxim, launcher, face return, blackout.");
        return 0;
    }
}
