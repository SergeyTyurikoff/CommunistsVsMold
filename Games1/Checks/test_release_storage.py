import os
from pathlib import Path
import tempfile
import time
import unittest
from unittest.mock import patch
from zipfile import BadZipFile
import release_storage as store


class StorageTests(unittest.TestCase):
    def setUp(self):
        tmp = tempfile.TemporaryDirectory()
        self.addCleanup(tmp.cleanup)
        self.root = Path(tmp.name).resolve()
        self.cap = self.root / 'Captures'
        self.launch = self.root / 'Play.cmd'
        self.launch.write_bytes(b'constant profile')
        ctx = patch.multiple(store, CAP=self.cap, LAUNCH=self.launch)
        ctx.start()
        self.addCleanup(ctx.stop)

    def build(self, v, revision=''):
        p = self.cap / f'Release{v}' / f'Win{v}{revision}'
        for rel in store.PLAYER:
            f = p / rel
            f.parent.mkdir(exist_ok=True, parents=True)
            f.write_bytes(f'{rel}{v}'.encode())
        store.package(p)
        return p

    def test_two_versions_numeric_and_active_player(self):
        old = self.build(188, 'r2')
        new = self.build(188, 'r10')
        last = self.build(190)
        store.prune({old / 'Games1.exe'})
        self.assertTrue(old.exists())
        store.prune(set())
        self.assertFalse(old.exists())
        self.assertFalse(store.archive(old).exists())
        for p in (new, last):
            self.assertTrue(store.verify(p, store.archive(p)))
        self.assertEqual((last/'Play-190.cmd').read_bytes(), self.launch.read_bytes())

    def test_bad_zip_prevents_deletion(self):
        old = self.build(186)
        self.build(188)
        store.archive(self.build(190)).write_bytes(b'truncated')
        with self.assertRaises(BadZipFile):
            store.prune(set())
        self.assertTrue(store.verify(old, store.archive(old)))

    def test_unknown_files_and_drafts_survive(self):
        old = self.build(186)
        extra = old / 'notes.txt'
        extra.write_text('keep')
        self.build(188)
        self.build(190)
        draft = self.cap / 'Release190' / 'Win190r1'
        draft.mkdir()
        with self.assertRaises(ValueError):
            store.prune(set())
        self.assertTrue(draft.exists() and extra.exists() and store.archive(old).exists())

    def test_reject_outside_and_wrong_version(self):
        for p in (self.root / 'Release180' / 'Win180', self.cap / 'Release180' / 'Win179'):
            p.mkdir(parents=True)
            with self.assertRaises(ValueError):
                store.package(p)
            self.assertEqual(list(p.iterdir()), [])

    def test_capture_scope(self):
        tmp = self.root / 'Temp'
        old = tmp / ('Games1-' + 'a'*32)
        new = tmp / ('Games1-' + 'b'*32)
        other = tmp / 'Other'
        frames = self.cap / 'Games1' / '20261213-121200' / 'frames'
        for folder in (old, new, other, frames):
            folder.mkdir(parents=True)
            for name in ('00000.jpg','mix-48000-2.f32','photo.jpg','poster.png','movie.mp4'):
                f = folder / name
                f.write_bytes(b'media')
                os.utime(f, (1000000000,)*2)
            os.utime(folder, (1000000000,)*2)
        (new / '00001.jpg').write_bytes(b'new')
        store.clean_raw(tmp, time.time()-86400)
        for folder in (old, frames):
            self.assertEqual(sorted(f.name for f in folder.iterdir()), ['movie.mp4','photo.jpg','poster.png'])
        for folder in (new, other):
            self.assertTrue((folder / '00000.jpg').exists())


if __name__ == '__main__':
    unittest.main()
