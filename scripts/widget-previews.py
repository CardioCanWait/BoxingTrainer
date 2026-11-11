#!/usr/bin/env python3
"""Keeps the committed widget preview images and their fingerprints in step with the widgets' source code.

The Android widget picker (Android 14 and older) and the in-app gallery show committed PNGs that are drawn by the real widget code from sample data.
`tests/Fixtures/Widgets/preview-fingerprints.json` lists, per widget and platform (Android at the top level, Apple under "ios"), the source files that
define how it looks and a hash of them taken when its image was last regenerated. WidgetPreviewFingerprintTests compares that hash with the sources, so a change to a widget's look fails the
tests until the images are regenerated.

Commands:
  fingerprint   Recompute every sourceHash from the sources and write the manifest. Run it after the images were regenerated.
  check         Print the widgets whose sources changed since their image was generated (exit 1 when there are any).

The hash must equal the one computed by the tests: SHA-256 over, for each source in order, its repository-relative path, a line feed,
its bytes with CRLF turned into LF, and a line feed; then, when the entry lists `strings`, for each key its file, the key and its English value, each followed by a line feed.
"""
import hashlib
import json
import pathlib
import sys
import xml.etree.ElementTree as ElementTree

ROOT = pathlib.Path(__file__).resolve().parent.parent
MANIFEST = ROOT / "tests" / "Fixtures" / "Widgets" / "preview-fingerprints.json"


def english_strings(file, keys):
    """The English value of each key from an Android strings.xml or an Apple Localizable.xcstrings, in the order of `keys`."""
    path = ROOT / file
    if path.suffix == ".xcstrings":
        strings = json.loads(path.read_text(encoding="utf-8"))["strings"]
        return [strings[key]["localizations"]["en"]["stringUnit"]["value"] for key in keys]
    values = {element.get("name"): "".join(element.itertext()) for element in ElementTree.parse(path).getroot().iter("string")}
    return [values[key] for key in keys]


def source_hash(sources, strings=None):
    digest = hashlib.sha256()
    for source in sources:
        digest.update(source.encode("utf-8") + b"\n")
        digest.update((ROOT / source).read_bytes().replace(b"\r\n", b"\n") + b"\n")
    if strings:
        # Only the strings drawn into the image count: each key and its English value, so rewording a shown string forces a regeneration.
        for key, value in zip(strings["keys"], english_strings(strings["file"], strings["keys"])):
            digest.update(f"{strings['file']}\n{key}\n{value}\n".encode("utf-8"))
    return digest.hexdigest()


def main(argv):
    if len(argv) != 2 or argv[1] not in ("fingerprint", "check"):
        print(__doc__)
        return 2

    manifest = json.loads(MANIFEST.read_text(encoding="utf-8"))
    stale = []
    count = 0
    for widget in manifest["widgets"]:
        for platform, entry in (("android", widget), ("ios", widget.get("ios"))):
            if entry is None:
                continue
            count += 1
            current = source_hash(entry["sources"], entry.get("strings"))
            if argv[1] == "fingerprint":
                entry["sourceHash"] = current
            elif entry["sourceHash"] != current:
                stale.append(f"{widget['kind']} ({platform})")

    if argv[1] == "fingerprint":
        MANIFEST.write_text(json.dumps(manifest, indent=2) + "\n", encoding="utf-8")
        print(f"Fingerprinted {count} widget previews.")
        return 0

    if stale:
        print("Preview images are stale for: " + ", ".join(stale))
        return 1
    print("All widget previews are up to date.")
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
