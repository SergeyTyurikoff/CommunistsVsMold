"""Static source/wiring/geometry checks, not C#/Unity execution."""
import re
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/'CommunistsVsMold/Assets/Games1'
WORLD=(SRC/'SharedRace.cs').read_text()
PLAYER=(SRC/'SlicePlayer.cs').read_text()
INPUT=(SRC/'SharedRacePlayer.cs').read_text()
CURSOR=(SRC/'MenuCursor.cs').read_text()

class SharedRaceSourceChecks(unittest.TestCase):
    def test_one_session_and_roster(self):
        self.assertIn('SharedRace=new SharedRaceWorld(square);',WORLD)
        self.assertNotIn('new SliceGame(data)', WORLD)
        self.assertNotIn('new CompetitiveMatch', WORLD)
        self.assertEqual(WORLD.count('new List<Enemy>()'),1)
        self.assertIn('internal readonly Hero Left=new Hero(1,220), Right=new Hero(2,340);',WORLD)
        self.assertIn('Body=new SliceGame.Foe(x,style)',WORLD)
        self.assertIn('if(SharedRace!=null){Resize();UpdateSharedRace();return;}',PLAYER)
        self.assertIn('foreach(var mark in SliceStage.SharedRaceFrame(SharedRace))Draw(mark,stage)',PLAYER)
        self.assertIn('w.Step(Time.unscaledDeltaTime,SharedInput(false,competitionPad1),SharedInput(true,competitionPad2))',INPUT)
    def test_damage_and_difficulty(self):
        self.assertIn('Body.Health=Body.MaxHealth=BaseHp+(BaseHp+1)/2+1;',WORLD)
        self.assertIn('Contact=BaseContact+BaseContact/2;',WORLD)
        self.assertIn('hero.Life-enemy.Contact',WORLD)
        self.assertIn('var l=Target(Left,left);var r=Target(Right,right);',WORLD)
        self.assertIn('if(l!=null&&ReferenceEquals(l,r))Resolve(l,true,true);',WORLD)
        self.assertIn('Left.Damage+=l;Right.Damage+=r;',WORLD)
        self.assertIn('target.Body.Health-=amount;',WORLD)
        self.assertIn('if(target.Body.Health>0)return;\n            Defeated++;',WORLD)
        self.assertIn('if(target==null||target.Body.Health<=0)return;',WORLD)
        self.assertIn('player=Closest(e,i)',WORLD)
        self.assertIn('hero.Deaths++;hero.Respawn=RespawnSeconds;',WORLD)
    def test_geometry_and_roster(self):
        ends=[1740,3000,4500,6200]
        self.assertIn('GateEnds={1740,3000,4500,Length}',WORLD)
        roster=re.findall(r'new\[\]\{([\d,]+)\}',WORLD)
        self.assertEqual(len(roster),4)
        counts=0;start=0
        for line,end in zip(roster,ends):
            points=list(map(int,line.split(',')))
            self.assertEqual(points, sorted(set(points)))
            self.assertTrue(all(start+45<=x<=end-45 for x in points))
            counts+=len(points);start=end
        self.assertEqual(counts,21)
        self.assertIn('float limit=Square?Math.Max(Leash,Math.Abs(oldL-oldR)):Leash;',WORLD)
        self.assertIn('Math.Abs(delta)<=limit',WORLD)
        self.assertIn('Length+FinishMargin-1280',WORLD)
        self.assertIn('Enemies.TrueForAll(e=>e.Wave!=wave||e.Body.Health<=0)',WORLD)
        # Camera is the midpoint with clamped bounds; verify it keeps both
        # heroes within the visible width at legal positions and separation.
        for a,b in [(80,800),(800,80),(1800,2520),(4000,4720),(5480,6200),(6200,6200)]:
            camera=max(0,min(6200+180-1280,(a+b)*.5-640))
            self.assertTrue(0<=a-camera<=1280 and 0<=b-camera<=1280)
        for art in ('wagon','action','run','enemywalk','enemycast'):
            self.assertTrue((SRC/'Resources/Games1Art'/f'{art}.png').is_file(),art)
    def test_save_cursor_and_mode_boundaries(self):
        awake=PLAYER.split('void Awake(){',1)[1].split('void Update(){',1)[0]
        self.assertLess(awake.index('SharedRaceWorld.TryLaunch'),awake.index('PlayerPrefs.GetString(saveKey)'))
        branch=awake.split('if(sharedLaunch){\n                competitionData=',1)[1].split('}else if(competitiveLaunch)',1)[0]
        self.assertNotIn('PlayerPrefs',branch)
        self.assertNotIn('ConfigureWindowsCheck',branch)
        self.assertIn('session=GameSession.StartSharedRace(data)',branch)
        self.assertIn('if(SharedRace!=null)return;\n            if(competition!=null)return;',PLAYER)
        self.assertIn('Application.isFocused && !isolatedCheck',CURSOR)
        self.assertNotIn('session.',CURSOR)
        self.assertNotIn('game.',CURSOR)
        self.assertIn('if(SharedRace!=null){unfocused=!focus;if(!focus){SharedRace.Paused=true;if(music)music.Pause();}return;}',PLAYER)
        self.assertIn('if(manual||split)return false;',WORLD)
        self.assertNotIn('PlayerPrefs',WORLD)
    def test_native_test_registered(self):
        check=(ROOT/'Games1/Checks/SharedRaceChecks.cs').read_text()
        self.assertIn('SharedRaceChecks.Run(data)',(ROOT/'Games1/Checks/SliceGameChecks.cs').read_text())
        self.assertIn('args[0]=="--shared-race"',(ROOT/'Games1/Checks/RealCampaign.cs').read_text())
        self.assertIn('$(GameRoot)/SharedRace.cs;', (ROOT/'Games1/Checks/Check.csproj').read_text())
        for term in ('shared credit','independent death','common camera bound','time limit terminates','actual attacker gets points'):
            self.assertIn(term,check)

if __name__=='__main__':unittest.main()
