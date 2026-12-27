"""Compare source manifests from two computers; never assert runtime acceptance."""
import argparse
import json
from pathlib import Path
import re


def compare(expected, observed):
    errors = []
    for label, manifest in [('expected', expected), ('observed', observed)]:
        if manifest.get('clean_worktree') is not True:
            errors.append(f'{label}: worktree is not clean')
        if manifest.get('static_inventory_pass') is not True:
            errors.append(f'{label}: static inventory did not pass')
        if not re.fullmatch(r'[0-9a-f]{40}', str(manifest.get('source_tree', ''))):
            errors.append(f'{label}: source tree missing or invalid; regenerate using current preflight')
        if manifest.get('release_ready') is not False:
            errors.append(f'{label}: source preflight must not assert release readiness')
        campaign = manifest.get('campaign', {})
        if campaign.get('valid_ids') is not True or campaign.get('count') != 103:
            errors.append(f'{label}: invalid campaign IDs')
        resources = manifest.get('resources', {})
        hashes = resources.get('sha256', {})
        if (not hashes or resources.get('count') != len(hashes)
                or resources.get('missing_meta') != [] or resources.get('missing_audio') != []
                or any(not re.fullmatch(r'[0-9a-f]{64}', str(value)) for value in hashes.values())):
            errors.append(f'{label}: resource inventory incomplete')
    for key in ('source_tree', 'project_settings', 'campaign'):
        if expected.get(key) != observed.get(key):
            errors.append(f'{key}: different')
    left = expected.get('resources', {}).get('sha256', {})
    right = observed.get('resources', {}).get('sha256', {})
    missing = sorted(left.keys() - right.keys())
    added = sorted(right.keys() - left.keys())
    changed = sorted(name for name in left.keys() & right.keys() if left[name] != right[name])
    if missing or added or changed:
        errors.append('resource hashes: different')
    return {'same_source': not errors, 'release_ready': False, 'errors': errors,
            'missing_resources': missing, 'added_resources': added, 'changed_resources': changed,
            'expected_revision': expected.get('revision'), 'observed_revision': observed.get('revision')}


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('expected', type=Path)
    parser.add_argument('observed', type=Path)
    args = parser.parse_args()
    result = compare(json.loads(args.expected.read_text(encoding='utf-8-sig')),
                     json.loads(args.observed.read_text(encoding='utf-8-sig')))
    print(json.dumps(result, indent=2, ensure_ascii=False))
    return 0 if result['same_source'] else 1


if __name__ == '__main__':
    raise SystemExit(main())
