"""The OS pointer stays visible. Cutscene clicks respect interactive targets."""
import unittest
from pathlib import Path

SRC = Path(__file__).resolve().parents[2] / "CommunistsVsMold/Assets/Games1"


class PointerChecks(unittest.TestCase):
    def test_native(self):
        cursor = (SRC / "MenuCursor.cs").read_text(encoding="utf-8-sig")
        self.assertNotIn("Cursor.visible=false", cursor.replace(" ", ""))
        self.assertNotIn("OnGUI", cursor)
        self.assertNotIn("Cursor.SetCursor", cursor)

    def test_click_priority(self):
        player = (SRC / "SlicePlayer.cs").read_text(encoding="utf-8-sig")
        hit = player.split("string Hit(Vector2 local)")[1].split("T Layer<T>")[0]
        self.assertLess(hit.index("return m.action"), hit.index('game.Cinematic)return "next"'))
        self.assertIn("session.Screen==null&&!game.PanelOpen", hit)
        self.assertIn('return session.CanAim?"aim":null', hit)


if __name__ == "__main__":
    unittest.main()
