"""Compare manifests without game assets, .NET, Unity or network."""
import copy
import sys
import unittest
sys.dont_write_bytecode = True
from compare_preflight import compare


def manifest():
    return {'revision': 'a'*40, 'source_tree': 'b'*40, 'clean_worktree': True,
            'static_inventory_pass': True, 'release_ready': False,
            'project_settings': {'unity': '6000.4.4f1'},
            'campaign': {'valid_ids': True, 'count': 103, 'sha256': 'c'*64},
            'resources': {'count': 1, 'missing_meta': [], 'missing_audio': [], 'sha256': {'sample': 'd'*64}}}


class ComparePreflightTests(unittest.TestCase):
    def test_same_content_different_commit_metadata(self):
        a, b = manifest(), manifest()
        b['revision'] = 'e'*40
        result = compare(a, b)
        self.assertTrue(result['same_source'])
        self.assertFalse(result['release_ready'])

    def test_changed_source_with_same_resource_hashes(self):
        a, b = manifest(), manifest()
        b['source_tree'] = 'f'*40
        self.assertFalse(compare(a, b)['same_source'])

    def test_changed_removed_and_added_resources(self):
        a, b = manifest(), manifest()
        a['resources'].update(count=2, sha256={'sample': 'd'*64, 'old': 'c'*64})
        b['resources'].update(count=2, sha256={'sample': 'e'*64, 'new': 'c'*64})
        result = compare(a, b)
        self.assertFalse(result['same_source'])
        self.assertEqual(result['changed_resources'], ['sample'])
        self.assertEqual(result['missing_resources'], ['old'])
        self.assertEqual(result['added_resources'], ['new'])

    def test_dirty_failed_old_and_untrusted_claim(self):
        a = manifest()
        for key, value in [('clean_worktree', False), ('static_inventory_pass', False),
                           ('source_tree', None), ('release_ready', True)]:
            with self.subTest(key=key):
                b = copy.deepcopy(a)
                b[key] = value
                self.assertFalse(compare(a, b)['same_source'])

    def test_campaign_metadata_and_resource_completeness(self):
        a = manifest()
        for group, key, value in [('campaign', 'count', 102), ('project_settings', 'unity', 'wrong'),
                                   ('resources', 'missing_meta', ['sample']), ('resources', 'missing_audio', ['sound']),
                                   ('resources', 'count', 0), ('resources', 'sha256', {'sample': 'bad'})]:
            with self.subTest(group=group, key=key):
                b = copy.deepcopy(a)
                b[group][key] = value
                self.assertFalse(compare(a, b)['same_source'])


if __name__ == '__main__':
    unittest.main()
