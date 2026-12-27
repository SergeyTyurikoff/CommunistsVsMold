import sys
import unittest
sys.dont_write_bytecode=True
from verify_art_experiment import expected_override, estimate


class ArtImportTests(unittest.TestCase):
    def test_only_standalone_override(self):
        before=b'    overridden: 0\n    buildTarget: Standalone\n    textureFormat: -1\n    textureCompression: 1\n    overridden: 0\n  - serializedVersion: 4\n    buildTarget: Android\n    overridden: 0\n'
        want=before.replace(b'textureCompression: 1\n    overridden: 0',b'textureCompression: 1\n    overridden: 1')
        self.assertEqual(expected_override(before),want)
        with self.assertRaises(ValueError): expected_override(want)
    def test_payload_padding(self):
        self.assertEqual(estimate(1672,941),{'rgba32_bytes':6293408,'bc1_payload_bytes':789184})
        self.assertEqual(estimate(5,5)['bc1_payload_bytes'],32)
        with self.assertRaises(ValueError): estimate(0,5)


if __name__=='__main__': unittest.main()
