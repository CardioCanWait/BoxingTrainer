#!/usr/bin/env python3
"""Record a coach voice pack: every wording of every phrase in voice-generation/<locale>/tones/<tone>.json.

Usage, from the repository root:  python3 scripts/generate-voice-pack.py voice-generation/en-us/graham [--dry-run]

Each tone file holds the instruction sent to the model and the wordings; the voice folder's voice.json only says who
speaks (character, provider, model, voice id). The request is "[instruction] wording". Only recordings that are missing,
or whose wording, instruction, model or voice changed, are generated (this costs OpenRouter credits); recordings no
longer listed are removed. Raw speech is kept under <voice>/generation-source; trimmed app files go to the MAUI raw
assets and, once every recording exists, the pack's index (audio-manifest.json) with each file's measured length and
SHA-256 is written. Loudness is deliberately left as recorded, so quiet lines stay quieter than commands. Needs ffmpeg,
ffprobe and the openrouter-tts skill (key from the macOS Keychain).
"""

from __future__ import annotations

import argparse
import hashlib
import json
import re
import subprocess
import sys
import tempfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent.parent
TTS = Path.home() / ".agents" / "skills" / "openrouter-tts" / "scripts" / "openrouter_tts.py"
SILENCE = "silencedetect=noise=-50dB:d=0.02"
LEAD_SECONDS, TAIL_SECONDS = 0.01, 0.03
BLIP_SECONDS = 0.06
BITRATE, EXPLANATION_BITRATE = "96k", "48k"
# The warm-up talk (PureWarmUpExplanation in the app): long sentences that stay as clear at half the bitrate, which keeps
# the package small. A packaged file is only encoded when it is missing, so delete it after changing its bitrate.
EXPLANATIONS = frozenset(f"transition.explain-{part}" for part in (
    "calls", "where", "moving", "head", "numbers", "sides", "left-handed", "focus", "technique", "pace"))
TONES = ("normal", "energetic", "relaxing")
# Everything that shapes the generated speech: a change in any of them records the line again.
REQUEST_FIELDS = ("request_input", "model", "voice", "locale", "responseFormat")


def load_tones(locale_folder: Path) -> list[dict]:
    tones_folder = locale_folder / "tones"
    tones = [json.loads((tones_folder / f"{tone}.json").read_text()) for tone in TONES]
    for tone in tones:
        instruction_sets = tone.get("instruction_sets", {})
        phrase_instruction_sets = tone.get("phrase_instruction_sets", {})
        instructions = {}
        for name, filename in instruction_sets.items():
            path = (tones_folder / filename).resolve()
            if path.parent != tones_folder.resolve():
                raise ValueError(f"Instruction set must be a file in {tones_folder}: {filename}")
            instructions[name] = path.read_text().strip()
        tone["_phrase_instructions"] = {
            phrase: instructions[instruction_set]
            for phrase, instruction_set in phrase_instruction_sets.items()
        }
    return tones


def plan(tones: list[dict]) -> list[dict]:
    """One recording per tone, phrase and wording, with the exact model input."""
    rows = []
    for tone in tones:
        for key, wordings in tone["phrases"].items():
            category, name = key.split(".")
            instruction = tone["_phrase_instructions"].get(key, tone["instruction"])
            for take, text in enumerate(wordings, 1):
                rows.append({"key": key, "tone": tone["tone"], "take": take, "text": text,
                             "request_input": f"[{instruction}] {text}", "file": f"{tone['tone']}/{category}/{name}/{take}.mp3"})
    return rows


def prune(folder: Path, wanted: set[str]) -> None:
    """Removes the recordings under a folder that are no longer planned."""
    for path in sorted(folder.rglob("*.mp3")):
        if path.relative_to(folder).as_posix() not in wanted:
            path.unlink()
    for path in sorted((p for p in folder.rglob("*") if p.is_dir()), reverse=True):
        if not any(path.iterdir()):
            path.rmdir()


def save(manifest_path: Path, recorded: dict) -> None:
    manifest_path.write_text(json.dumps({"version": 2, "recordings": dict(sorted(recorded.items()))}, indent=2) + "\n")


def drop_unlisted(rows: list[dict], recorded: dict, manifest_path: Path, folders: list[Path]) -> dict:
    """Removes what is no longer planned, from the folders and from the generation manifest, even when nothing is left to generate."""
    files = {row["file"] for row in rows}
    for folder in folders:
        prune(folder, files)
    kept = {file: entry for file, entry in recorded.items() if file in files}
    if len(kept) != len(recorded):
        save(manifest_path, kept)
    return kept


def outdated(rows: list[dict], recorded: dict, voice: dict, source: Path) -> list[dict]:
    """The rows that have to be generated again."""
    voice_folder = source.parent
    resolved_voice_folder = voice_folder.resolve()

    def split_path(relative_path: str, description: str) -> Path:
        path = (voice_folder / relative_path).resolve()
        if not path.is_relative_to(resolved_voice_folder):
            raise ValueError(f"Split recording {description} escapes voice folder: {relative_path}")
        return path

    def split_source_is_current(row: dict, entry: dict) -> bool:
        split_source = entry.get("splitSource")
        def invalid(reason: str) -> ValueError:
            return ValueError(f"{row['file']} has unverified split provenance ({reason}); restore its recorded source or explicitly approve a new recording.")

        if not isinstance(split_source, dict):
            raise invalid("missing split-source details")
        if entry.get("text") != row["text"] or entry.get("key") != row["key"]:
            raise invalid("phrase wording or key changed")
        if split_source.get("configuredRequestInput") != row["request_input"]:
            raise invalid("configured phrase instructions changed")

        source_file = split_path(split_source.get("sourceFile", ""), "take")
        source_metadata_path = Path(f"{source_file}.metadata.json")
        split_manifest_path = split_path(split_source.get("splitManifest", ""), "manifest")
        recorded_audio = source / row["file"]
        if not source_file.is_file() or not source_metadata_path.is_file() or not split_manifest_path.is_file() or not recorded_audio.is_file():
            raise invalid("source take, metadata, split manifest, or retained split is missing")

        try:
            source_metadata = json.loads(source_metadata_path.read_text())
            split_manifest = json.loads(split_manifest_path.read_text())
        except (json.JSONDecodeError, OSError) as exception:
            raise invalid(f"source metadata or split manifest cannot be read ({exception})") from exception
        generation_id = split_source.get("sourceGenerationId")
        source_instructions = source_metadata.get("instructions")
        if (source_metadata.get("generation_id") != generation_id
                or split_manifest.get("sourceGenerationId") != generation_id
                or source_metadata.get("text") != split_manifest.get("spokenText")
                or not isinstance(source_instructions, str)
                or source_instructions != split_manifest.get("sourceInstructions")
                or entry.get("request_input") != source_metadata.get("request_input")
                or [source_metadata.get(name) for name in ("model", "voice", "locale")]
                != [voice[name] for name in ("model", "voice", "locale")]
                or source_metadata.get("response_format") != voice["responseFormat"]
                or [entry.get(name) for name in REQUEST_FIELDS[1:]]
                != [voice[name] for name in REQUEST_FIELDS[1:]]):
            raise invalid("source metadata no longer identifies the approved take")

        source_hash = hashlib.sha256(source_file.read_bytes()).hexdigest()
        if split_manifest.get("sourceSha256") != source_hash:
            raise invalid("continuous take hash differs from its split manifest")
        instructions_hash = hashlib.sha256(source_instructions.encode()).hexdigest()
        if split_manifest.get("sourceInstructionsSha256") != instructions_hash:
            raise invalid("source instructions hash differs from its split manifest")

        split_file = split_source.get("splitFile")
        if not isinstance(split_file, str) or not split_file:
            raise invalid("split clip reference is missing")
        split_audio = split_manifest_path.parent / split_file
        if not split_audio.resolve().is_relative_to(resolved_voice_folder):
            raise invalid(f"split clip path escapes voice folder: {split_file}")
        for clip in split_manifest.get("clips", []):
            if (clip.get("cueKey") != row["key"] or clip.get("file") != split_file
                    or clip.get("spokenText") != row["text"]):
                continue
            if not split_audio.is_file():
                raise invalid(f"split clip is missing: {split_file}")
            split_audio_bytes = split_audio.read_bytes()
            if (clip.get("sha256") != hashlib.sha256(split_audio_bytes).hexdigest()
                    or split_audio_bytes != recorded_audio.read_bytes()):
                raise invalid(f"split clip hash does not match the retained source: {split_file}")
            return True
        raise invalid(f"split manifest has no matching cue: {split_file}")

    def current(row: dict) -> bool:
        entry = recorded.get(row["file"])
        if entry is None:
            return False
        if "splitSource" in entry:
            return split_source_is_current(row, entry)
        if not (source / row["file"]).is_file():
            return False
        return [entry.get(name) for name in REQUEST_FIELDS] == [row["request_input"], *(voice[name] for name in REQUEST_FIELDS[1:])]

    return [row for row in rows if not current(row)]


def generate(row: dict, voice: dict, source: Path) -> dict:
    with tempfile.TemporaryDirectory() as staging:
        output = Path(staging) / "speech.mp3"
        subprocess.run([sys.executable, str(TTS), "single", "--model", voice["model"], "--voice", voice["voice"],
                        "--locale", voice["locale"], "--response-format", voice["responseFormat"],
                        "--id", f"{row['tone']}/{row['key']}/{row['take']}", "--text", row["text"], "--request-input", row["request_input"],
                        "--output", str(output)], check=True, capture_output=True, text=True)
        metadata = json.loads(Path(f"{output}.metadata.json").read_text())
        target = source / row["file"]
        target.parent.mkdir(parents=True, exist_ok=True)
        target.write_bytes(output.read_bytes())
    return {"key": row["key"], "tone": row["tone"], "take": row["take"], "text": row["text"], "request_input": row["request_input"],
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
    # A click or breath shorter than BLIP_SECONDS between two silences is not speech: count the silence through it.
    merged = []
    for begin, end in silences:
        if merged and begin - merged[-1][1] < BLIP_SECONDS:
            merged[-1] = (merged[-1][0], end)
        else:
            merged.append((begin, end))
    silences = merged
    leading = silences[0][1] if silences and silences[0][0] <= 0.001 else 0.0
    trailing = duration - silences[-1][0] if silences and silences[-1][1] >= duration - 0.05 else 0.0
    return duration, leading, trailing


def trim(source: Path, target: Path, bitrate: str) -> None:
    duration, leading, trailing = measure(source)
    start = max(0.0, leading - LEAD_SECONDS)
    end = min(duration, duration - trailing + TAIL_SECONDS)
    if end - start < 0.15:
        raise SystemExit(f"{source} holds no audible speech; delete it and run again.")
    target.parent.mkdir(parents=True, exist_ok=True)
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-i", str(source), "-af", f"atrim={start:.3f}:{end:.3f},asetpts=PTS-STARTPTS",
                    "-ar", "44100", "-ac", "1", "-b:a", bitrate, str(target)], check=True)


def main() -> None:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[0])
    parser.add_argument("voice_folder", type=Path, help="for example voice-generation/en-us/graham")
    parser.add_argument("--dry-run", action="store_true", help="only list what would be generated")
    args = parser.parse_args()

    folder = args.voice_folder.resolve()
    voice = json.loads((folder / "voice.json").read_text())
    if not voice["recordNewPhrases"]:
        raise SystemExit(f"{voice['character']} is closed for new recordings: {voice.get('note', '')}")
    rows = plan(load_tones(folder.parent))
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
    recorded = drop_unlisted(rows, recorded, manifest_path, [source, assets])
    for number, row in enumerate(wanted, 1):
        print(f"[{number}/{len(wanted)}] {row['file']}", flush=True)
        # The packaged file goes first: once the take is on record, only a missing asset makes it be trimmed again.
        (assets / row["file"]).unlink(missing_ok=True)
        recorded[row["file"]] = generate(row, voice, source)
        save(manifest_path, recorded)

    fragments = []
    for row in rows:
        target = assets / row["file"]
        if not target.is_file():
            trim(source / row["file"], target, EXPLANATION_BITRATE if row["key"] in EXPLANATIONS else BITRATE)
        duration, leading, trailing = measure(target)
        fragments.append({"key": row["key"], "tone": row["tone"], "take": row["take"], "durationMs": round(duration * 1000),
                          "leadingSilenceMs": round(leading * 1000), "trailingSilenceMs": round(trailing * 1000),
                          "sha256": hashlib.sha256(target.read_bytes()).hexdigest()})

    pack = ROOT / "src" / "VoicePacks" / voice["assetFolder"] / "audio-manifest.json"
    pack.parent.mkdir(parents=True, exist_ok=True)
    header = {key: voice[key] for key in ("voiceId", "assetFolder", "locale", "speaker", "character", "provider", "model", "voice", "responseFormat", "isDefault")}
    pack.write_text(json.dumps({**header, "fragments": sorted(fragments, key=lambda f: (f["key"], f["tone"], f["take"]))}, indent=2) + "\n")
    print(f"Wrote {pack.relative_to(ROOT)} with {len(fragments)} recordings.")


if __name__ == "__main__":
    main()
