"""Static source contract; native compilation and the C# gameplay checks remain required."""
from pathlib import Path
import unittest
ROOT=Path(__file__).resolve().parents[2]
GAME=ROOT/'CommunistsVsMold/Assets/Games1'
PLAYER=(GAME/'SlicePlayer.cs').read_text(encoding='utf-8-sig')
MATCH=(GAME/'ChapterRun.cs').read_text(encoding='utf-8-sig').split('internal sealed class CompetitiveMatch',1)[1].split('public sealed partial class SliceStage',1)[0]
AWAKE=PLAYER.split('void Awake(){',1)[1].split('void Update(){',1)[0]


class CompetitiveSourceTests(unittest.TestCase):
    def test_isolated_launch_and_save(self):
        self.assertIn('if(!CompetitiveMatch.TryLaunch(',AWAKE)
        self.assertLess(AWAKE.index('TryLaunch('),AWAKE.index('PlayerPrefs.GetString(saveKey)'))
        branch=AWAKE.split('if(competitiveLaunch){\n                competitionData=',1)[1].split('}else{',1)[0]
        self.assertNotIn('PlayerPrefs',branch)
        self.assertNotIn('ConfigureWindowsCheck',branch)
        self.assertIn('competition=new CompetitiveMatch(data)',branch)
        self.assertIn('if(competition!=null)return;\n            if(unsaved==null',PLAYER)
        self.assertIn('if(competition!=null){Resize();UpdateCompetition();return;}',PLAYER)
    def test_two_independent_worlds_ticked_and_drawn(self):
        self.assertIn('Left=new Side(data);Right=new Side(data);',MATCH)
        self.assertIn('Session=new GameSession(data);',MATCH)
        self.assertIn('Advance(Left,left,tick);Advance(Right,right,tick);',MATCH)
        self.assertIn('if(side.FinishedAt.HasValue)return;',MATCH)
        self.assertIn('s.TakeSave();',MATCH)
        self.assertNotIn('PlayerPrefs',MATCH)
        self.assertIn('World(competitionLeft,competition.Left);World(competitionRight,competition.Right);',PLAYER)
        self.assertIn('if(competition!=null){DrawCompetition();return;}',PLAYER)
    def test_separate_controls_and_shared_pause(self):
        for item in ('right?Key.LeftArrow:Key.A','right?Key.RightArrow:Key.D','right?Key.RightCtrl:Key.F',
                     'competitionPad1=Gamepad.all[0]','competitionPad2=Gamepad.all[1]',
                     'CompetitionInput(false,competition.Left,competitionPad1)',
                     'CompetitionInput(true,competition.Right,competitionPad2)',
                     'competition.Paused=!competition.Paused;'):
            self.assertIn(item,PLAYER)
        self.assertIn('if(Paused||Ended',MATCH)
    def test_result_order_and_timeout(self):
        self.assertIn('Elapsed>=Limit||Left.FinishedAt.HasValue&&Right.FinishedAt.HasValue',MATCH)
        self.assertIn('side.FinishedAt=Elapsed;side.Points=1000;',MATCH)
        self.assertIn('a.FinishedAt.Value.CompareTo(b.FinishedAt.Value)',MATCH)
        self.assertIn('b.Points.CompareTo(a.Points)',MATCH)
        self.assertIn('b.Session.RunKills.CompareTo(a.Session.RunKills)',MATCH)
        self.assertIn('a.Session.RunDeaths.CompareTo(b.Session.RunDeaths)',MATCH)
        self.assertIn('ИТОГ:',PLAYER)
        self.assertIn('Игрок 1',PLAYER)
        self.assertIn('Игрок 2',PLAYER)


if __name__=='__main__': unittest.main()
