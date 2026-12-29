#if LONG_LEVELS
using System;

namespace Kommunisty.Games1
{
    internal static class MenuChecks
    {
        internal static void Run(CampaignData data)
        {
            var fresh = new GameSession(data);
            Key(fresh, "next");
            Check(fresh.Screen == null && fresh.Game.Chapter == 1, "Home defaults to New Game");

            var chapterList = OpenChapters(data);
            Key(chapterList, "next");
            Check(chapterList.Screen == null && chapterList.Game.Chapter == 1, "Chapters defaults to I");

            var session = OpenChapters(data);
            Key(session, "down");
            Key(session, "next");
            Check(session.Screen == null && session.Game.Chapter == 2, "Down and Enter start chapter II");
            string save = session.TakeSave();
            Check(session.Saved && !string.IsNullOrEmpty(save), "Starting chapter II saves a checkpoint");
            CheckSavedHome(data, save, session.Game.Id);
            CheckPause(session);
            CheckSleepMenu(data);
            CheckManualSave(data);
        }

        static void CheckSleepMenu(CampaignData data){
            var s=new GameSession(data);Key(s,"next");
            for(int i=0;i<20&&s.Game.Id!="01.03";i++)Key(s,"next");
            Check(s.Game.Id=="01.03","Chapter I reaches the choice");
            string saved=s.TakeSave();Check(s.SavedScene=="01.03","Choice checkpoint saved");
            Key(s,"sleep");Check(s.SleepEnding,"Sleep is a joke ending");
            Check(s.Draw().Exists(m=>m.action=="home"&&m.text=="Покинуть этот мир"),"Ending exposes the real menu action");
            s.Advance(0,0,null,"home",0,0,true);
            Check(s.Screen=="home"&&s.SavedScene=="01.03","Return opens Home and preserves choice checkpoint");
            Check(string.IsNullOrEmpty(s.TakeSave()),"Joke ending does not overwrite the save");
            Key(s,"next");Check(s.Screen==null&&s.Game.Id=="01.03","Continue resumes choice");
        }
        static void CheckManualSave(CampaignData data){
            var s=new GameSession(data);Key(s,"next");s.TakeSave();
            Key(s,"close");Check(s.Screen=="pause","Can pause at intro");
            s.Advance(0,0,null,"save",0,0,true);
            string pending=s.TakeSave();Check(!string.IsNullOrEmpty(pending)&&s.Screen=="pause","Manual save requests a profile write without changing gameplay");
            var restored=new GameSession(data,pending);Check(restored.Saved&&restored.SavedScene==s.SavedScene,"Manual save restores in a new session");
            Key(s,"close");Check(s.Screen==null,"Manual save does not trap the UI");
        }

        static GameSession OpenChapters(CampaignData data)
        {
            var session = new GameSession(data);
            Check(session.Screen == "home" && !session.Saved, "New session opens Home without a save");
            Key(session, "down");
            Key(session, "next");
            Check(session.Screen == "chapters", "Down and Enter open Chapters from Home");
            return session;
        }

        static void CheckSavedHome(CampaignData data, string save, string scene)
        {
            var session = new GameSession(data, save);
            Check(session.Screen == "home" && session.Saved, "Home recognizes the existing save");
            Key(session, "left");
            Key(session, "next");
            Check(session.Screen == "confirm" && session.Saved, "New Game asks before replacing a save");
            Key(session, "next");
            Check(session.Screen == "home" && session.Saved, "Confirmation defaults to Cancel");
            Check(string.IsNullOrEmpty(session.TakeSave()), "Cancel emits no replacement save");
            Key(session, "next");
            Check(session.Screen == null && session.Game.Id == scene, "Home defaults to Continue with a save");
        }

        static void CheckPause(GameSession session)
        {
            var game = session.Game;
            for (int i = 0; i < 32 && !game.OnRoad; i++){
                // The new goal card has a real reading window; zero-time
                // synthetic Enter pulses must not bypass that transition.
                if(game.Id=="02.01"&&game.Beat==3)
                    session.Advance(.25f,0,"next",null,0,0,false);
                else Key(session, "next");
            }
            Check(game.OnRoad && !game.Lost && session.CanAim, "Chapter II reaches a playable road");
            session.Advance(.125f, 1, null, null, 0, 0, false);
            session.TakeSave();
            var pause = session.Draw().Find(mark => mark.action == "pause");
            Check(pause != null, "Gameplay exposes Pause");

            string scene = game.Id;
            int beat = game.Beat;
            float time = game.Time, position = game.WorldX, height = game.Height;
            float life = game.Life, shot = game.ShotLeft;
            Key(session, "close");
            Check(session.Screen == "pause" && !session.CanAim, "Escape pauses and disables aiming");
            CheckPauseActions(session);

            foreach (string input in new[] { "jump", "fire", "retry", "restart", "aim", "pause" })
            {
                AdvancePaused(input, null);
                AdvancePaused(null, input);
            }

            Key(session, "down");
            Key(session, "next");
            Check(session.Screen == "settings", "Down and Enter open Settings from Pause");
            Key(session, "close");
            Check(session.Screen == "pause", "Escape returns from Settings to Pause");
            Key(session, "close");
            Check(session.Screen == null, "Escape resumes the game");
            CheckFrozen();

            // Wait out the chapter II road's thirst so the background actually exposes Retry.
            for (int i = 0; i < 480 && !game.Lost; i++)
                session.Advance(.25f, 0, null, null, 0, 0, false);
            Check(game.Lost && session.Draw().Exists(mark => mark.action == "retry"), "Defeat exposes Retry");
            Key(session, "close");
            Check(session.Screen == "pause", "Escape pauses the defeat screen");
            CheckPauseActions(session);

            void AdvancePaused(string key, string click)
            {
                session.Advance(.25f, 1, key, click, pause.x + pause.w / 2, pause.y + pause.h / 2, true);
                Check(session.Screen == "pause", "Gameplay input stays inside Pause: " + (key ?? click));
                CheckFrozen();
            }

            void CheckFrozen()
            {
                Check(ReferenceEquals(session.Game, game) && game.Id == scene && game.Beat == beat &&
                      game.Time == time && game.WorldX == position && game.Height == height &&
                      game.Life == life && game.ShotLeft == shot, "Pause preserves gameplay state and time");
                Check(session.Saved && string.IsNullOrEmpty(session.TakeSave()), "Pause emits no save changes");
            }
        }

        static void CheckPauseActions(GameSession session)
        {
            foreach (var mark in session.Draw())
                Check(mark.action is null or "" or "resume" or "settings" or "chapters" or "home" or "journal" or "save" or "close",
                    "Pause exposes a background action: " + mark.action);
        }

        static void Key(GameSession session, string key)
            => session.Advance(0, 0, key, null, 0, 0, false);

        static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException("MenuChecks: " + message);
        }
    }
}
#endif
