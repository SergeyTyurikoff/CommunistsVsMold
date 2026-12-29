"""Static source/threshold checks. The C# route is separate native QA."""
import unittest
from pathlib import Path
ROOT=Path(__file__).resolve().parents[2]
SRC=ROOT/'CommunistsVsMold/Assets/Games1'
def read(n):return (SRC/n).read_text()
WORLD=read('WorldBreak.cs')
GAME=read('SliceGame.cs')
STAGE=read('SliceStage.cs')
PROFILE=read('Profiles.cs')
OPEN=read('Opening.cs')
PLAYER=read('SlicePlayer.cs')
class Opening180Tests(unittest.TestCase):
    def test_scoped_bindings(self):
        self.assertIn('Chapter<=2&&!RivalActive&&!Exhibition',GAME)
        self.assertIn('FireKey=>Bindings[5]',PROFILE)
        self.assertIn('StrikeKey=>Bindings[16]',PROFILE)
        self.assertIn('UpgradeKeys(Field(6))',PROFILE)
        self.assertIn('k==4&&Game!=null&&Game.EarlyControls',PROFILE)
        self.assertIn('HeldLetter(session.FireKey)',PLAYER)
        self.assertIn('HeldLetter(session.Bindings[4])',PLAYER)
        self.assertIn('SprintHeld&&axis!=0&&Math.Abs(next-WorldX)>.01f',GAME)
        self.assertIn('"closeControls"',OPEN)
        self.assertIn('key=="closeControls"&&EarlyInstruction',GAME)
    def test_air_uses_selected_item(self):
        self.assertIn('if(!g.Grounded&&!g.Sliding)',STAGE)
        self.assertIn('if(g.Flow.Selected.Length>0)PointerPose(g);',STAGE)
        self.assertIn('else Art("run",x,612,236,1024,0,1536,512,f);',STAGE)
        self.assertIn('if(g.MovingBackwards)frame=7-frame;',STAGE)
        self.assertIn('"obrez" when EarlyControls=>480',read('Encounters.cs'))
        self.assertIn('"pistol" when EarlyControls||Arena=>Mastered?.26f:.34f',read('Encounters.cs'))
    def test_destruction_exact_thresholds_and_sample_scope(self):
        self.assertIn('EarlyDeckLimit=12,EarlyPitLimit=24',WORLD)
        self.assertIn('Flow.Selected=="obrez"?4:Flow.Selected=="pistol"?3:4',WORLD)
        self.assertIn('if(shot?!shotDecks.Add(deck):Time-deck.EarlyImpactAt<.45f)continue;',WORLD)
        self.assertIn('var hitDecks=new HashSet<Canopy>();',WORLD)
        self.assertIn('includeSupports:false',WORLD)
        # Numerical independent model; this does NOT execute C#.
        for shot_damage,n in [(4,3),(3,4)]:
            for threshold,hits in [(12,n),(24,n*2)]:
                damage=0
                for i in range(hits):
                    seen=set()
                    for sample in range(8):
                        if 'deck' not in seen:
                            seen.add('deck');damage+=shot_damage
                    self.assertEqual(damage>=threshold,i==hits-1)
        self.assertIn('EarlyPitCollected=true;Reward(8);TryAddWater()',WORLD)
        self.assertIn('DamageEarlySupports(world,y,radius,direction,EarlyControls||Arena?4:EarlyPitLimit',WORLD)
    def test_sale_and_timing(self):
        self.assertIn('key=="secret"&&StoreOpen)return BagInput("store")',GAME)
        self.assertIn('count <= 0 || !CanReceiveSale(refund)',read('Supplies.cs'))
        self.assertIn('level>0&&key==(level==1?rare.SellAction:rare.SalvageAction(level))',read('Market.cs'))
        self.assertIn('int refund=rare.SalvageRefund(level);',read('Market.cs'))
        self.assertIn('if (!CanReceiveSale(refund))',read('Market.cs'))
        self.assertIn('run.forge &= ~(15 << rare.ForgeShift);',read('Market.cs'))
        self.assertIn('RareMask &= ~rare.Bit;',read('Market.cs'))
        self.assertIn('Coins += refund;',read('Market.cs'))
        self.assertIn('HasRare(rare.Bit) ? 1 + ForgeRankAt',read('Bazaar.cs'))
        self.assertIn('800+330*(1-p)*(1-p)',OPEN)
        self.assertIn('Art("opening181",x,y,260,412,12,1536,552)',OPEN)
        self.assertIn('Чиво??',OPEN)
        self.assertIn('bool picked=time>=1.40f;',OPEN)
        self.assertIn('WatchmanPrint(x,y,size)',read('StreetLife.cs'))
        self.assertIn('"01.11"=>5f',GAME)
        self.assertIn('Beat==1&&Time<5f',GAME)
        self.assertIn('g.Time>=i*1.05f',STAGE)
        self.assertIn('g.Id=="01.11"&&g.Beat==0)return null',read('Dispatch.cs'))
    def test_native_test_registered(self):
        self.assertIn('Opening180Checks(data)',(ROOT/'Games1/Checks/SliceGameChecks.cs').read_text())
        self.assertIn('--opening180',(ROOT/'Games1/Checks/RealCampaign.cs').read_text())
        native=(ROOT/'Games1/Checks/Opening180Checks.cs').read_text()
        self.assertIn('for(int i=0;i<8;i++)game.DamageEarlySupports',native)
        self.assertIn('weapon=="obrez"?3:4',native)
if __name__=='__main__':unittest.main()
