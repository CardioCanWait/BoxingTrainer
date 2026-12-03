"""Tests of the voice pack planning in generate-voice-pack.py. Run: python3 -B -m unittest scripts/test_generate_voice_pack.py"""

import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

SCRIPTS = Path(__file__).resolve().parent
SPEC = importlib.util.spec_from_file_location("generate_voice_pack", SCRIPTS / "generate-voice-pack.py")
voice_pack = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(voice_pack)

VOICE = {"model": "m", "voice": "v", "locale": "en-US", "responseFormat": "mp3"}
TONES = [{"tone": "normal", "instruction": "calm coach", "phrases": {"transition.rest-start": ["Rest.", "Recover now."]}},
         {"tone": "energetic", "instruction": "firm coach", "phrases": {"technique.jab": ["Jab"]}}]


class PlanTests(unittest.TestCase):
    def test_request_is_the_tone_instruction_and_the_wording(self):
        rows = voice_pack.plan(TONES)

        self.assertEqual(["[calm coach] Rest.", "[calm coach] Recover now.", "[firm coach] Jab"], [row["request_input"] for row in rows])
        self.assertEqual(["normal/transition/rest-start/1.mp3", "normal/transition/rest-start/2.mp3", "energetic/technique/jab/1.mp3"],
                         [row["file"] for row in rows])

    def test_only_missing_or_changed_recordings_are_generated(self):
        rows = voice_pack.plan(TONES)[:2]
        with tempfile.TemporaryDirectory() as folder:
            source = Path(folder)
            (source / rows[0]["file"]).parent.mkdir(parents=True)
            (source / rows[0]["file"]).write_bytes(b"x")
            recorded = {rows[0]["file"]: {"request_input": rows[0]["request_input"], **VOICE}}

            self.assertEqual([rows[1]], voice_pack.outdated(rows, recorded, VOICE, source))
            for field in ("voice", "model", "locale", "responseFormat"):
                self.assertEqual(rows, voice_pack.outdated(rows, recorded, {**VOICE, field: "other"}, source), field)

    def test_recordings_no_longer_listed_are_removed(self):
        with tempfile.TemporaryDirectory() as folder:
            source = Path(folder)
            for file in ("normal/transition/rest-start/1.mp3", "calm/technique/jab.mp3"):
                (source / file).parent.mkdir(parents=True, exist_ok=True)
                (source / file).write_bytes(b"x")

            voice_pack.prune(source, {"normal/transition/rest-start/1.mp3"})

            self.assertEqual(["normal/transition/rest-start/1.mp3"], [p.relative_to(source).as_posix() for p in source.rglob("*.mp3")])
            self.assertFalse((source / "calm").exists())

    def test_dropping_a_wording_updates_the_generation_manifest_when_nothing_is_generated(self):
        with tempfile.TemporaryDirectory() as folder:
            source = Path(folder) / "source"
            source.mkdir()
            manifest = Path(folder) / "generation-manifest.json"
            rows = voice_pack.plan(TONES)[:1]

            kept = voice_pack.drop_unlisted(rows, {rows[0]["file"]: {}, "normal/transition/rest-start/9.mp3": {}}, manifest, [source])

            self.assertEqual([rows[0]["file"]], list(kept))
            self.assertEqual([rows[0]["file"]], list(json.loads(manifest.read_text())["recordings"]))


if __name__ == "__main__":
    unittest.main()
