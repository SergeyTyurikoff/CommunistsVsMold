"""Protect the resource names shared by audio validation and the release manifest."""
from pathlib import Path
import tempfile
import unittest

from check_audio import audio_files, expected_names


class AudioInventoryTests(unittest.TestCase):
    def test_impact_cues_are_vorbis_even_if_a_wave_file_exists(self):
        with tempfile.TemporaryDirectory() as d:
            root = Path(d)
            (root / "Cues.cs").write_text('"g1_fx_crush" "g1_fx_fist" "g1_fx_clock"')
            required = expected_names(root)
            for cue in ("g1_fx_crush", "g1_fx_fist"):
                self.assertIn(cue + ".ogg", required)
                self.assertNotIn(cue + ".wav", required)
            self.assertIn("g1_fx_clock.wav", required)
            (root / "g1_fx_fist.wav").touch()
            self.assertIn("g1_fx_fist.ogg", required - audio_files(root).keys())
            (root / "g1_fx_fist.ogg").touch()
            self.assertNotIn("g1_fx_fist.ogg", required - audio_files(root).keys())
