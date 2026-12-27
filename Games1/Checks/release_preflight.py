"""Read-only source manifest for a private Games1 release candidate, not runtime QA."""
import argparse
import collections
import hashlib
import json
from pathlib import Path
import re
import subprocess
import sys

# A read-only preflight must not dirty the checkout with an imported .pyc.
sys.dont_write_bytecode = True
from check_audio import audio_files, expected_names


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def inspect(root):
    unity = root / 'CommunistsVsMold'
    games = unity / 'Assets/Games1'
    resources = games / 'Resources'
    campaign = resources / 'Games1Campaign.json'
    scenes = json.loads(campaign.read_text(encoding='utf-8-sig'))['scenes']
    ids = [row['id'] for row in scenes]
    valid_ids = (len(ids) == len(set(ids)) == 103 and ids == sorted(ids)
                 and all(re.fullmatch(r'\d{2}\.\d{2}', item) for item in ids)
                 and {'01.04', '12.08'}.issubset(ids)
                 and not {'01.12', '12.09'}.intersection(ids)
                 and {item[:2] for item in ids} == {f'{i:02}' for i in range(1, 13)})
    audio = audio_files(resources)
    files = sorted(p for p in resources.rglob('*') if p.is_file() and p.suffix != '.meta')
    missing_meta = [p.relative_to(resources).as_posix() for p in files
                    if not Path(str(p) + '.meta').is_file()]
    missing_audio = sorted(expected_names(games) - audio.keys())
    settings = (unity / 'ProjectSettings/ProjectSettings.asset').read_text(encoding='utf-8-sig')
    def field(name):
        match = re.search(r'^\s*' + re.escape(name) + r':\s*(\S[^\r\n]*)$', settings, re.M)
        return match.group(1).strip() if match else None
    git = lambda *args: subprocess.check_output(['git', '-C', str(root), *args], text=True).strip()
    metadata = {'unity': (unity/'ProjectSettings/ProjectVersion.txt').read_text().splitlines()[0].split(': ',1)[1],
                'bundle_version': field('bundleVersion'), 'android_version_code': field('AndroidBundleVersionCode'),
                'android_min_sdk': field('AndroidMinSdkVersion'), 'android_target_sdk_setting': field('AndroidTargetSdkVersion')}
    return {
        'revision': git('rev-parse', 'HEAD'), 'source_tree': git('rev-parse', 'HEAD^{tree}'),
        'clean_worktree': not git('status', '--porcelain'),
        'project_settings': metadata,
        'campaign': {'valid_ids': valid_ids, 'count': len(ids), 'by_chapter': dict(collections.Counter(i[:2] for i in ids)),
                     'sha256': digest(campaign)},
        'resources': {'count': len(files), 'audio_count': len(audio), 'missing_meta': missing_meta,
                      'missing_audio': missing_audio, 'sha256': {p.relative_to(resources).as_posix():digest(p) for p in files}},
        'static_inventory_pass': valid_ids and not missing_meta and not missing_audio and all(metadata.values()),
        'release_ready': False,
        'scope': 'Source inventory only. Audio decoding is a separate check_audio.py run.',
        'release_gates_not_verified_by_this_tool': ['C# campaign and fast Medusa bark', 'Unity Windows build and input',
            'Android signed APK and physical device', 'save migration', 'author acceptance', 'rights clearance']
    }


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('repository', type=Path)
    args = parser.parse_args()
    result = inspect(args.repository.resolve())
    print(json.dumps(result, indent=2, ensure_ascii=False))
    return 0 if result['static_inventory_pass'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
