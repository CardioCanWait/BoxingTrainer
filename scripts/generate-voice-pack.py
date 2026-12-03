#!/usr/bin/env python3
"""Record a coach voice pack: every phrase of voice-generation/<locale>/phrases.json in every tone it is needed in.

Usage, from the repository root:  python3 scripts/generate-voice-pack.py voice-generation/en-us/graham [--dry-run]

The voice folder's voice.json names the character, provider, model, voice id and the direction of each tone. Only
recordings that are missing, or whose text, direction, model or voice changed, are generated (this costs OpenRouter
credits). Raw speech is kept under <voice>/generation-source; trimmed app files go to the MAUI raw assets and, once
every recording exists, the pack's audio-manifest.json is written. Loudness is deliberately left as recorded, so calm
lines stay quieter than commands. Needs ffmpeg, ffprobe and the openrouter-tts skill (key from the macOS Keychain).
"""

from __future__ import annotations

import argparse
import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
TTS = Path.home() / ".agents" / "skills" / "openrouter-tts" / "scripts" / "openrouter_tts.py"
SILENCE = "silencedetect=noise=-50dB:d=0.02"
LEAD_SECONDS, TAIL_SECONDS = 0.03, 0.08
# Everything that shapes the generated speech: a change in any of them records the line again.
REQUEST_FIELDS = ("request_input", "model", "voice", "locale", "responseFormat")


def plan(phrases: dict, voice: dict) -> list[dict]:
    """One recording per phrase and tone, with the exact model input."""
    rows = []
    for phrase in phrases["phrases"]:
        category, name = phrase["key"].split(".")
        for tone in phrase["tones"]:
            direction = voice["directions"][phrase.get("directions", {}).get(tone, tone)]
            # An exclamation mark pushes the model to raise its voice, which a calm line must not.
            text = phrase["text"].replace("!", ".") if tone == "calm" else phrase["text"]
            rows.append({"key": phrase["key"], "tone": tone, "text": text,
                         "request_input": f"[{direction}] {text}", "file": f"{tone}/{category}/{name}.mp3"})
    return rows


def outdated(rows: list[dict], recorded: dict, voice: dict, source: Path) -> list[dict]:
    """The rows that have to be generated again."""
    def current(row: dict) -> bool:
        entry = recorded.get(row["file"])
        return (entry is not None and (source / row["file"]).is_file()
                and [entry.get(name) for name in REQUEST_FIELDS] == [row["request_input"], *(voice[name] for name in REQUEST_FIELDS[1:])])

    return [row for row in rows if not current(row)]


def generate(row: dict, voice: dict, source: Path) -> dict:
    with tempfile.TemporaryDirectory() as staging:
        output = Path(staging) / "speech.mp3"
        subprocess.run([sys.executable, str(TTS), "single", "--model", voice["model"], "--voice", voice["voice"],
                        "--locale", voice["locale"], "--response-format", voice["responseFormat"],
                        "--id", f"{row['tone']}/{row['key']}", "--text", row["text"], "--request-input", row["request_input"],
                        "--output", str(output)], check=True, capture_output=True, text=True)
        metadata = json.loads(Path(f"{output}.metadata.json").read_text())
        target = source / row["file"]
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(output.read_bytes())
    return {"key": row["key"], "tone": row["tone"], "text": row["text"], "request_input": row["request_input"],
            **{name: voice[name] for name in REQUEST_FIELDS[1:]}, "generation_id": metadata.get("generation_id"),
            "completed_at": metadata.get("completed_at")}


def measure(path: Path) -> tuple[float, float, float]:
    """Duration, leading silence and trailing silence of an audio file, in seconds."""
    log = subprocess.run(["ffmpeg", "-hide_banner", "-nostats", "-i", str(path), "-af", SILENCE, "-f", "null", "-"],
                         check=True, capture_output=True, text=True).stderr
    duration = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", str(path)],
                                    check=True, capture_output=True, text=True).stdout)
    starts = [max(0.0, float(v)) for v in re.findall(r"silence_start: (-?[\d.]+)", log)]
    ends = [float(v) for v in re.findall(r"silence_end: ([\d.]+)", log)]
    silences = list(zip(starts, ends + [duration] * (len(starts) - len(ends))))
    leading = silences[0][1] if silences and silences[0][0] <= 0.001 else 0.0
    trailing = duration - silences[-1][0] if silences and silences[-1][1] >= duration - 0.05 else 0.0
    return duration, leading, trailing


def trim(source: Path, target: Path) -> None:
    duration, leading, trailing = measure(source)
    start = max(0.0, leading - LEAD_SECONDS)
    end = min(duration, duration - trailing + TAIL_SECONDS)
    if end - start < 0.15:
        raise SystemExit(f"{source} holds no audible speech; delete it and run again.")
    target.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(source), "-af", f"atrim={start:.3f}:{end:.3f},asetpts=PTS-STARTPTS",
                    "-ar", "44100", "-ac", "1", "-b:a", "96k", str(target)], check=True)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("voice_folder", type=Path, help="for example voice-generation/en-us/graham")
    parser.add_argument("--dry-run", action="store_true", help="only list what would be generated")
    args = parser.parse_args()

    folder = args.voice_folder.resolve()
    voice = json.loads((folder / "voice.json").read_text())
    if not voice["recordNewPhrases"]:
        raise SystemExit(f"{voice['character']} is closed for new recordings: {voice.get('note', '')}")
    rows = plan(json.loads((folder.parent / "phrases.json").read_text()), voice)
    source = folder / "generation-source"
    manifest_path = folder / "generation-manifest.json"
    recorded = json.loads(manifest_path.read_text())["recordings"] if manifest_path.exists() else {}
    wanted = outdated(rows, recorded, voice, source)
    print(f"{voice['character']} ({voice['provider']}): {len(rows)} recordings, {len(wanted)} to generate.")
    if args.dry_run:
        for row in wanted:
            print(f"  {row['file']}\t{row['text']}")
        return

    assets = ROOT / "src" / "Ccw.Sports.BoxingTrainer.Maui" / "Resources" / "Raw" / "voices" / voice["assetFolder"]
    for number, row in enumerate(wanted, 1):
        print(f"[{number}/{len(wanted)}] {row['file']}", flush=True)
        # The packaged file goes first: once the take is on record, only a missing asset makes it be trimmed again.
        (assets / row["file"]).unlink(missing_ok=True)
        recorded[row["file"]] = generate(row, voice, source)
        manifest_path.write_text(json.dumps({"version": 2, "recordings": dict(sorted(recorded.items()))}, indent=2) + "\n")

    fragments = []
    for row in rows:
        target = assets / row["file"]
        if not target.is_file():
            trim(source / row["file"], target)
        duration, leading, trailing = measure(target)
        fragments.append({"key": row["key"], "tone": row["tone"], "durationMs": round(duration * 1000),
                          "leadingSilenceMs": round(leading * 1000), "trailingSilenceMs": round(trailing * 1000)})

    pack = ROOT / "src" / "VoicePacks" / voice["assetFolder"] / "audio-manifest.json"
    pack.parent.mkdir(parents=True, exist_ok=True)
    header = {key: voice[key] for key in ("voiceId", "assetFolder", "locale", "speaker", "character", "provider", "model", "voice", "responseFormat")}
    pack.write_text(json.dumps({**header, "fragments": sorted(fragments, key=lambda f: (f["key"], f["tone"]))}, indent=2) + "\n")
    print(f"Wrote {pack.relative_to(ROOT)} with {len(fragments)} recordings.")


if __name__ == "__main__":
    main()
