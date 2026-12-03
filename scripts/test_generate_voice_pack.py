"""Tests of the voice pack planning in generate-voice-pack.py. Run: python3 -m unittest scripts/test_generate_voice_pack.py"""

import importlib.util
import json
import tempfile
import unittest
from pathlib import Path

SCRIPTS = Path(__file__).resolve().parent
SPEC = importlib.util.spec_from_file_location("generate_voice_pack", SCRIPTS / "generate-voice-pack.py")
voice_pack = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(voice_pack)

VOICE = {"model": "m", "voice": "v", "locale": "en-US", "responseFormat": "mp3", "directions": {"calm": "soft", "motivating": "steady", "push": "urge", "command": "shout"}}


class PlanTests(unittest.TestCase):
    def test_one_recording_per_tone_with_its_direction(self):
        rows = voice_pack.plan({"phrases": [{"key": "duration.20-seconds", "text": "Twenty seconds!", "tones": ["command", "calm"]}]}, VOICE)

        self.assertEqual(["[shout] Twenty seconds!", "[soft] Twenty seconds."], [row["request_input"] for row in rows])
        self.assertEqual(["command/duration/20-seconds.mp3", "calm/duration/20-seconds.mp3"], [row["file"] for row in rows])

    def test_phrase_can_use_another_direction_for_a_tone(self):
        rows = voice_pack.plan({"phrases": [{"key": "transition.finisher", "text": "Finisher!", "tones": ["motivating"],
                                             "directions": {"motivating": "push"}}]}, VOICE)

        self.assertEqual("[urge] Finisher!", rows[0]["request_input"])

    def test_only_missing_or_changed_recordings_are_generated(self):
        rows = voice_pack.plan({"phrases": [{"key": "technique.jab", "text": "Jab", "tones": ["command", "calm"]}]}, VOICE)
        with tempfile.TemporaryDirectory() as folder:
            source = Path(folder)
            (source / "command/technique").mkdir(parents=True)
            (source / "command/technique/jab.mp3").write_bytes(b"x")
            recorded = {rows[0]["file"]: {"request_input": rows[0]["request_input"], "model": "m", "voice": "v", "locale": "en-US", "responseFormat": "mp3"}}

            self.assertEqual([rows[1]], voice_pack.outdated(rows, recorded, VOICE, source))
            for field in ("voice", "model", "locale", "responseFormat"):
                self.assertEqual(rows, voice_pack.outdated(rows, recorded, {**VOICE, field: "other"}, source), field)

    def test_repository_voice_files_plan_every_recording(self):
        root = SCRIPTS.parent / "voice-generation" / "en-us"
        phrases = json.loads((root / "phrases.json").read_text())
        for path in root.glob("*/voice.json"):
            voice = json.loads(path.read_text())
            for field in ("character", "provider", "model", "voice", "source", "directions", "recordNewPhrases"):
                self.assertIn(field, voice, path)
            if voice["recordNewPhrases"]:
                self.assertEqual(set(phrases["toneRequirements"]), set(voice["directions"]), "a direction per required tone")
                rows = voice_pack.plan(phrases, voice)
                self.assertEqual(len(rows), len({row["file"] for row in rows}))


if __name__ == "__main__":
    unittest.main()
