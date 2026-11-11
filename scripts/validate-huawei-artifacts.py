#!/usr/bin/env python3
"""Fail Huawei Android builds when restored packages or the merged manifest introduce GMS/Firebase."""
import argparse
import json
from pathlib import Path
import sys
import xml.etree.ElementTree as ET


def validate(assets_path, manifest_path):
    assets = json.loads(Path(assets_path).read_text(encoding='utf-8'))
    targets = {name: packages for name, packages in assets['targets'].items() if name.lower().startswith('net') and '-android' in name.lower()}
    if not targets:
        raise ValueError('No Android restore target found in ' + str(assets_path))
    violations = set()
    for packages in targets.values():
        for identity, package in packages.items():
            name = identity.split('/')[0]
            if package.get('type') == 'package' and (name.lower().startswith('xamarin.googleplayservices.') or 'firebase' in name.lower()):
                violations.add('restore package: ' + identity)
    manifest = ET.parse(manifest_path)
    if manifest.getroot().tag != 'manifest':
        raise ValueError('Expected a merged Android manifest: ' + str(manifest_path))
    for element in manifest.iter():
        for value in element.attrib.values():
            if any(prefix in value.lower() for prefix in ('com.google.android.gms', 'com.google.firebase', 'com.google.android.c2dm', 'google_play_services_version')):
                violations.add('merged manifest: ' + value)
    if violations:
        raise ValueError('\n'.join(sorted(violations)))


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--assets', required=True)
    parser.add_argument('--manifest', required=True)
    args = parser.parse_args()
    try:
        validate(args.assets, args.manifest)
    except (OSError, ValueError, KeyError, TypeError, ET.ParseError) as error:
        print('Huawei GMS-free validation failed: ' + str(error), file=sys.stderr)
        return 1
    print('Huawei Android restore graph and merged manifest contain no GMS/Firebase dependencies.')
    return 0


if __name__ == '__main__':
    sys.exit(main())
