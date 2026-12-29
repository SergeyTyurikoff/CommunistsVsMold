"""Static source contract only; C# ProfileChecks and Unity player require runtime QA."""
from pathlib import Path
import unittest

ROOT=Path(__file__).resolve().parents[2]
GAME=ROOT/'CommunistsVsMold/Assets/Games1'
PLAYER=(GAME/'SlicePlayer.cs').read_text(encoding='utf-8-sig')
PARSER=(GAME/'Profiles.cs').read_text(encoding='utf-8-sig').split('internal static class ManualTestProfile',1)[1].split('public sealed partial class GameSession',1)[0]
AWAKE=PLAYER.split('void Awake(){',1)[1].split('void Update(){',1)[0]


class ManualProfileSourceTests(unittest.TestCase):
    def test_parser_before_all_initialization(self):
        start=AWAKE.index('ManualTestProfile.TryResolve(')
        for later in ('ConfigureArtExperiment();','LoadLayout();','PlayerPrefs.GetString(saveKey)','ConfigureWindowsCheck();','session=new GameSession('):
            self.assertLess(start,AWAKE.index(later))
        reject=AWAKE[:AWAKE.index('if(manualSuffix!=null)')]
        self.assertIn('enabled=false;Application.Quit(2);return;',reject)
    def test_manual_not_automatic(self):
        branch=AWAKE.split('if(manualSuffix!=null){',1)[1].split('ConfigureArtExperiment();',1)[0]
        self.assertIn('saveKey+=manualSuffix;',branch)
        self.assertIn('Time.captureFramerate=0;',branch)
        self.assertIn('#if UNITY_STANDALONE_WIN && !UNITY_EDITOR',branch)
        self.assertNotIn('ConfigureWindowsCheck',branch)
        self.assertNotIn('isolatedCheck=true',branch)
        self.assertIn('if(manualSuffix==null)ConfigureWindowsCheck();',AWAKE)
        self.assertNotIn('Capture(',branch)
    def test_parser_fail_closed_contract(self):
        for guard in ('arg!=Flag||index>=0','Array.IndexOf(args,"-games1-check")>=0','index+1>=args.Length',
                      'args[index+1].Length!=32','!Guid.TryParseExact','id==Guid.Empty','if(index<0)return true;',
                      'suffix=".manual."+id.ToString("N")'):
            self.assertIn(guard,PARSER)
    def test_save_uses_selected_key(self):
        self.assertIn('const string LiveKey="games1.story.v1";',PLAYER)
        self.assertIn('string saveKey=LiveKey;',PLAYER)
        self.assertEqual(PLAYER.count('if(!isolatedCheck&&saveKey==LiveKey)'),2)
        self.assertIn('GameSession.RecoverProfile(profile,BackupPath)',PLAYER)
        self.assertIn('GameSession.MirrorProfile(BackupPath,unsaved)',PLAYER)
        # A failed save restores the previous value in the same slot.
        self.assertIn('string profile=PlayerPrefs.GetString(saveKey);', PLAYER)
        self.assertIn('WriteProfile(unsaved,PlayerPrefs.Save);', PLAYER)
        self.assertIn('string previous=PlayerPrefs.HasKey(saveKey)?PlayerPrefs.GetString(saveKey):null;', PLAYER)
        self.assertIn('PlayerPrefs.SetString(saveKey,candidate);', PLAYER)
        self.assertIn('if(previous==null)PlayerPrefs.DeleteKey(saveKey);', PLAYER)
        self.assertIn('else PlayerPrefs.SetString(saveKey,previous);', PLAYER)
        self.assertIn('if(!isolatedCheck)packLayout=PlayerPrefs.GetString(saveKey+".pack","");', PLAYER)
        self.assertIn('PlayerPrefs.SetString(saveKey+".pack",packLayout)', PLAYER)
        self.assertEqual(PLAYER.count('PlayerPrefs.GetString('), 3)
        self.assertEqual(PLAYER.count('PlayerPrefs.SetString('), 3)
        self.assertIn('if(unsaved==null||!force&&Time.unscaledTime<retryAt)return;',PLAYER)
        self.assertNotIn('PlayerPrefs.DeleteAll()',PLAYER)


if __name__=='__main__': unittest.main()
