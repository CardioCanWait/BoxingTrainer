#!/usr/bin/env python3
"""Generate one speech file per phrase request through OpenRouter's TTS API."""

from __future__ import annotations

import argparse
import http.client
import json
import os
import re
import subprocess
import sys
import tempfile
import urllib.error
import urllib.request
from datetime import datetime, timezone
from pathlib import Path, PurePosixPath
from typing import Any


API_URL = "https://openrouter.ai/api/v1/audio/speech"
MODELS_URL = "https://openrouter.ai/api/v1/models?output_modalities=speech"
KEYCHAIN_SERVICE = "openrouter-tts"
KEYCHAIN_ACCOUNT = "openrouter-api-key"
FORMATS = {"mp3": (".mp3", "audio/mpeg"), "pcm": (".pcm", "audio/pcm")}


class RequestError(Exception):
    """Represents a user-correctable CLI, Keychain, or API request failure."""


def read_keychain_key() -> str:
    """Read the OpenRouter key only from its generic-password Keychain item."""
    security = "/usr/bin/security"
    try:
        result = subprocess.run(
            [security, "find-generic-password", "-a", KEYCHAIN_ACCOUNT, "-s", KEYCHAIN_SERVICE, "-w"],
            check=False,
            capture_output=True,
            text=True,
        )
    except OSError as exc:
        raise RequestError("macOS Keychain access requires /usr/bin/security.") from exc

    if result.returncode != 0 or not result.stdout.strip():
        raise RequestError(
            "No OpenRouter API key was found in macOS Keychain. Run "
            "'python3 scripts/openrouter_tts.py key set' to store it there."
        )
    return result.stdout.strip()


def store_keychain_key() -> None:
    """Prompt macOS security to store a key without passing it as an argument."""
    if not sys.stdin.isatty():
        raise RequestError("Key setup needs an interactive terminal so the key is not echoed or piped.")
    print("macOS Keychain will prompt for the OpenRouter API key.", file=sys.stderr)
    try:
        result = subprocess.run(
            [
                "/usr/bin/security",
                "add-generic-password",
                "-U",
                "-a",
                KEYCHAIN_ACCOUNT,
                "-s",
                KEYCHAIN_SERVICE,
                "-w",
            ],
            check=False,
        )
    except OSError as exc:
        raise RequestError("macOS Keychain access requires /usr/bin/security.") from exc
    if result.returncode != 0:
        raise RequestError("macOS Keychain did not save the OpenRouter API key.")
    read_keychain_key()
    print(f"Stored the OpenRouter API key in Keychain service '{KEYCHAIN_SERVICE}'.")


def safe_relative_output(output: str, output_root: Path, response_format: str) -> Path:
    """Resolve a batch output path beneath the output root and check its extension."""
    if "\x00" in output or "\\" in output:
        raise RequestError(f"Output must be a POSIX relative path without NUL or backslash characters: {output!r}")
    relative = PurePosixPath(output)
    if relative.is_absolute() or not relative.parts or any(part in ("", ".", "..") for part in relative.parts):
        raise RequestError(f"Output must be a safe relative path: {output!r}")
    path = output_root.joinpath(*relative.parts)
    resolved_root = output_root.resolve()
    resolved_path = path.resolve()
    try:
        resolved_path.relative_to(resolved_root)
    except ValueError as exc:
        raise RequestError(f"Output escapes the output directory: {output!r}") from exc
    expected_suffix = FORMATS[response_format][0]
    if relative.suffix.lower() != expected_suffix or resolved_path.suffix.lower() != expected_suffix:
        raise RequestError(f"Output {output!r} must use the .{response_format} extension.")
    return path


def parse_provider_options(value: str | None) -> dict[str, Any] | None:
    """Parse the JSON object mapped to OpenRouter's provider.options field."""
    if value is None:
        return None
    try:
        parsed = json.loads(value)
    except json.JSONDecodeError as exc:
        raise RequestError(f"Provider options are not valid JSON: {exc.msg}.") from exc
    if not isinstance(parsed, dict):
        raise RequestError("Provider options must be a JSON object keyed by provider slug.")
    return parsed


def read_requests(path: Path, output_root: Path, response_format: str) -> list[dict[str, Any]]:
    """Read generic JSONL phrase requests and validate identifiers and destinations."""
    requests: list[dict[str, Any]] = []
    seen_ids: set[str] = set()
    seen_outputs: set[Path] = set()
    allowed_fields = {"id", "text", "request_input", "output", "instructions"}
    try:
        lines = path.read_text(encoding="utf-8").splitlines()
    except OSError as exc:
        raise RequestError(f"Could not read phrase requests from {path}: {exc}") from exc

    for line_number, line in enumerate(lines, start=1):
        if not line.strip():
            continue
        try:
            item = json.loads(line)
        except json.JSONDecodeError as exc:
            raise RequestError(f"Invalid JSON on line {line_number}: {exc.msg}.") from exc
        if not isinstance(item, dict):
            raise RequestError(f"Line {line_number} must contain a JSON object.")
        unexpected = set(item) - allowed_fields
        if unexpected:
            names = ", ".join(sorted(unexpected))
            raise RequestError(f"Line {line_number} has unsupported field(s): {names}.")
        item_id = item.get("id")
        text = item.get("text")
        if not isinstance(item_id, str) or not item_id.strip():
            raise RequestError(f"Line {line_number} needs a non-empty string 'id'.")
        if item_id in seen_ids:
            raise RequestError(f"Duplicate phrase id on line {line_number}: {item_id!r}.")
        if not isinstance(text, str) or not text.strip():
            raise RequestError(f"Line {line_number} needs a non-empty string 'text'.")
        request_input = item.get("request_input")
        if request_input is not None and (not isinstance(request_input, str) or not request_input.strip()):
            raise RequestError(f"Line {line_number} field 'request_input' must be a non-empty string.")
        instructions = item.get("instructions")
        if instructions is not None and not isinstance(instructions, str):
            raise RequestError(f"Line {line_number} field 'instructions' must be a string.")

        output_name = item.get("output")
        if output_name is None:
            safe_id = re.sub(r"[^A-Za-z0-9._-]+", "_", item_id).strip("._-")
            if not safe_id:
                raise RequestError(f"Phrase id {item_id!r} cannot form a safe output name.")
            output_name = safe_id + FORMATS[response_format][0]
        if not isinstance(output_name, str) or not output_name:
            raise RequestError(f"Line {line_number} field 'output' must be a relative path string.")
        output_path = safe_relative_output(output_name, output_root, response_format)
        canonical = output_path.resolve()
        if canonical in seen_outputs:
            raise RequestError(f"Multiple phrase requests target the same output: {output_name!r}.")

        seen_ids.add(item_id)
        seen_outputs.add(canonical)
        requests.append({
            "id": item_id,
            "text": text,
            "request_input": request_input if request_input is not None else text,
            "output": output_path,
            "instructions": instructions,
        })

    if not requests:
        raise RequestError(f"No phrase requests found in {path}.")
    return requests


def build_payload(args: argparse.Namespace, text: str, instructions: str | None) -> dict[str, Any]:
    """Build OpenRouter's common speech request with model-scoped options."""
    payload: dict[str, Any] = {
        "model": args.model,
        "input": text,
        "response_format": args.response_format,
    }
    if args.voice:
        payload["voice"] = args.voice
    if instructions:
        payload["instructions"] = instructions
    if args.speed is not None:
        payload["speed"] = args.speed
    if args.provider_options is not None:
        payload["provider"] = {"options": args.provider_options}
    return payload


def request_audio(payload: dict[str, Any], timeout: float, api_key: str) -> tuple[bytes, str, str | None]:
    """Send one TTS request and return audio bytes, content type, and generation id."""
    request = urllib.request.Request(
        API_URL,
        data=json.dumps(payload, ensure_ascii=False).encode("utf-8"),
        headers={"Authorization": f"Bearer {api_key}", "Content-Type": "application/json"},
        method="POST",
    )
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            content_type = response.headers.get("Content-Type", "").split(";", 1)[0].strip()
            audio = response.read()
            generation_id = response.headers.get("X-Generation-Id")
    except urllib.error.HTTPError as exc:
        detail = exc.read(2000).decode("utf-8", errors="replace")
        raise RequestError(f"OpenRouter returned HTTP {exc.code}: {detail or exc.reason}") from exc
    except urllib.error.URLError as exc:
        raise RequestError(f"Could not reach OpenRouter: {exc.reason}") from exc
    except TimeoutError as exc:
        raise RequestError(f"OpenRouter speech request timed out after {timeout:g} seconds.") from exc
    except http.client.HTTPException as exc:
        raise RequestError(f"OpenRouter returned an incomplete or invalid HTTP response: {exc}") from exc
    except OSError as exc:
        raise RequestError(f"OpenRouter network I/O failed: {exc}") from exc

    expected_content_type = FORMATS[payload["response_format"]][1]
    if content_type.lower() != expected_content_type:
        detail = audio[:2000].decode("utf-8", errors="replace")
        raise RequestError(
            f"OpenRouter returned content type {content_type or 'unknown type'}; "
            f"expected {expected_content_type}. {detail}"
        )
    if not audio:
        raise RequestError("OpenRouter returned an empty audio response.")
    return audio, content_type, generation_id


def list_speech_models(timeout: float, api_key: str) -> None:
    """List current OpenRouter speech models and their supported voice metadata."""
    request = urllib.request.Request(MODELS_URL, headers={"Authorization": f"Bearer {api_key}"})
    try:
        with urllib.request.urlopen(request, timeout=timeout) as response:
            data = json.loads(response.read().decode("utf-8"))
    except urllib.error.HTTPError as exc:
        detail = exc.read(2000).decode("utf-8", errors="replace")
        raise RequestError(f"OpenRouter returned HTTP {exc.code}: {detail or exc.reason}") from exc
    except urllib.error.URLError as exc:
        raise RequestError(f"Could not reach OpenRouter: {exc.reason}") from exc
    except TimeoutError as exc:
        raise RequestError(f"OpenRouter model listing timed out after {timeout:g} seconds.") from exc
    except http.client.HTTPException as exc:
        raise RequestError(f"OpenRouter returned an incomplete or invalid model-list response: {exc}") from exc
    except OSError as exc:
        raise RequestError(f"OpenRouter network I/O failed: {exc}") from exc
    except (UnicodeDecodeError, json.JSONDecodeError) as exc:
        raise RequestError("OpenRouter returned an unreadable speech model list.") from exc

    if not isinstance(data, dict) or not isinstance(data.get("data"), list):
        raise RequestError("OpenRouter returned a model list with an unexpected structure.")
    for model in data["data"]:
        if not isinstance(model, dict):
            raise RequestError("OpenRouter returned an invalid speech model entry.")
        voices = model.get("supported_voices") or []
        voice_text = ", ".join(str(voice) for voice in voices) if voices else "model-specific or omitted"
        print(f"{model.get('id', '(unknown)')}\t{model.get('name', '')}\tvoices: {voice_text}")


def atomic_write(path: Path, data: bytes) -> None:
    """Write one file atomically so interrupted generations are never mistaken for complete."""
    path.parent.mkdir(parents=True, exist_ok=True)
    descriptor, temporary_name = tempfile.mkstemp(prefix=f".{path.name}.", suffix=".tmp", dir=path.parent)
    try:
        with os.fdopen(descriptor, "wb") as output_file:
            output_file.write(data)
            output_file.flush()
            os.fsync(output_file.fileno())
        os.replace(temporary_name, path)
    except Exception:
        try:
            os.unlink(temporary_name)
        except OSError:
            pass
        raise


def atomic_write_json(path: Path, value: Any) -> None:
    """Persist readable UTF-8 JSON via an atomic replacement."""
    serialized = json.dumps(value, ensure_ascii=False, indent=2) + "\n"
    atomic_write(path, serialized.encode("utf-8"))


def utc_now() -> str:
    return datetime.now(timezone.utc).isoformat(timespec="seconds")


def output_metadata_path(audio_path: Path) -> Path:
    return audio_path.with_name(audio_path.name + ".metadata.json")


def run_single(args: argparse.Namespace) -> None:
    if "\x00" in args.output:
        raise RequestError("Output path must not contain NUL characters.")
    output = Path(args.output).expanduser()
    if output.suffix.lower() != FORMATS[args.response_format][0]:
        raise RequestError(f"Output path must use the .{args.response_format} extension.")
    if output.exists():
        raise RequestError(f"Output already exists; choose a new path: {output}")
    instructions = args.instructions
    payload = build_payload(args, args.text, instructions)
    if args.request_input is not None:
        payload["input"] = args.request_input
    api_key = read_keychain_key()
    audio, content_type, generation_id = request_audio(payload, args.timeout, api_key)
    atomic_write(output, audio)
    atomic_write_json(
        output_metadata_path(output),
        {
            "id": args.id,
            "text": args.text,
            "request_input": args.request_input or args.text,
            "model": args.model,
            "voice": args.voice,
            "locale": args.locale,
            "response_format": args.response_format,
            "instructions": instructions,
            "speed": args.speed,
            "provider_options": args.provider_options,
            "content_type": content_type,
            "generation_id": generation_id,
            "output": str(output),
            "bytes": len(audio),
            "completed_at": utc_now(),
        },
    )
    print(f"Saved {output} ({len(audio)} bytes; generation {generation_id or 'id unavailable'}).")


def batch_settings(args: argparse.Namespace) -> dict[str, Any]:
    return {
        "model": args.model,
        "voice": args.voice,
        "locale": args.locale,
        "response_format": args.response_format,
        "instructions": args.instructions,
        "speed": args.speed,
        "provider_options": args.provider_options,
    }


def save_batch_manifest(path: Path, settings: dict[str, Any], requests: list[dict[str, Any]], entries: dict[str, dict[str, Any]]) -> None:
    """Atomically save progress in phrase-request order for reliable resumption."""
    ordered_items = [entries[item["id"]] for item in requests if item["id"] in entries]
    atomic_write_json(path, {"version": 1, "settings": settings, "items": ordered_items})


def read_resume_entries(path: Path, settings: dict[str, Any]) -> dict[str, dict[str, Any]]:
    """Load and validate manifest structure before resuming any paid requests."""
    try:
        manifest = json.loads(path.read_text(encoding="utf-8"))
    except (OSError, json.JSONDecodeError) as exc:
        raise RequestError(f"Could not read resume manifest {path}: {exc}") from exc
    if not isinstance(manifest, dict) or type(manifest.get("version")) is not int or manifest["version"] != 1:
        raise RequestError(f"Resume manifest {path} must be a version 1 JSON object.")
    if not isinstance(manifest.get("settings"), dict) or manifest["settings"] != settings:
        raise RequestError("Resume settings differ from the existing manifest; use a new output directory or manifest.")
    items = manifest.get("items")
    if not isinstance(items, list):
        raise RequestError(f"Resume manifest {path} must contain an items array.")

    entries: dict[str, dict[str, Any]] = {}
    for index, item in enumerate(items, start=1):
        if not isinstance(item, dict):
            raise RequestError(f"Resume manifest item {index} must be a JSON object.")
        item_id = item.get("id")
        if not isinstance(item_id, str) or not item_id.strip():
            raise RequestError(f"Resume manifest item {index} needs a non-empty string id.")
        if item_id in entries:
            raise RequestError(f"Resume manifest has duplicate id {item_id!r}.")
        if not isinstance(item.get("text"), str) or not isinstance(item.get("output"), str):
            raise RequestError(f"Resume manifest item {item_id!r} needs string text and output fields.")
        status = item.get("status")
        if not isinstance(status, str) or status not in {"pending", "complete"}:
            raise RequestError(f"Resume manifest item {item_id!r} has an unsupported status.")
        request_input = item.get("request_input", item["text"])
        instructions = item.get("instructions")
        if not isinstance(request_input, str) or (instructions is not None and not isinstance(instructions, str)):
            raise RequestError(f"Resume manifest item {item_id!r} has invalid model input or instructions.")
        entries[item_id] = item
    return entries


def run_batch(args: argparse.Namespace) -> None:
    output_root = Path(args.output_dir).expanduser().resolve()
    requests = read_requests(Path(args.input).expanduser(), output_root, args.response_format)
    manifest_path = Path(args.manifest).expanduser().resolve() if args.manifest else output_root / "manifest.json"
    settings = batch_settings(args)
    entries: dict[str, dict[str, Any]] = {}

    if args.resume and manifest_path.exists():
        entries = read_resume_entries(manifest_path, settings)
    elif manifest_path.exists():
        raise RequestError(f"Manifest already exists; use --resume or choose a new manifest: {manifest_path}")

    destinations = {item["id"]: item["output"].relative_to(output_root).as_posix() for item in requests}
    removed_ids = set(entries) - set(destinations)
    if removed_ids:
        names = ", ".join(sorted(removed_ids))
        raise RequestError(f"Resume input removed previously generated phrase id(s): {names}. Use a new output directory or manifest.")
    for item_id, old in entries.items():
        if old["output"] != destinations[item_id]:
            raise RequestError(f"Resume output path changed for phrase {item_id!r}.")

    actions: dict[str, str] = {}
    for phrase in requests:
        output_path: Path = phrase["output"]
        prior = entries.get(phrase["id"])
        if prior and prior.get("text") != phrase["text"]:
            raise RequestError(f"Resume text changed for phrase {phrase['id']!r}.")
        if prior and prior.get("request_input", prior.get("text")) != phrase["request_input"]:
            raise RequestError(f"Resume model input changed for phrase {phrase['id']!r}.")
        instructions = phrase["instructions"] if phrase["instructions"] is not None else args.instructions
        if prior and prior.get("instructions") != instructions:
            raise RequestError(f"Resume delivery instructions changed for phrase {phrase['id']!r}.")
        output_present = output_path.exists() or output_path.is_symlink()
        if output_present and not output_path.is_file():
            raise RequestError(f"Output exists but is not a regular file: {output_path}")
        if prior and prior.get("status") == "complete" and output_path.is_file() and output_path.stat().st_size > 0:
            actions[phrase["id"]] = "skip"
        elif prior and prior.get("status") in {"pending", "complete"}:
            actions[phrase["id"]] = "generate"
        elif output_present:
            raise RequestError(f"Output exists without a completed manifest entry: {output_path}")
        else:
            actions[phrase["id"]] = "generate"

    pending_requests = [phrase for phrase in requests if actions[phrase["id"]] == "generate"]
    api_key = read_keychain_key() if pending_requests else ""
    output_root.mkdir(parents=True, exist_ok=True)

    for index, phrase in enumerate(requests, start=1):
        output_path: Path = phrase["output"]
        if actions[phrase["id"]] == "skip":
            print(f"[{index}/{len(requests)}] Skipping completed {phrase['id']}.")
            continue
        if output_path.exists() or output_path.is_symlink():
            output_path.unlink()
        instructions = phrase["instructions"] if phrase["instructions"] is not None else args.instructions

        entries[phrase["id"]] = {
            "id": phrase["id"],
            "text": phrase["text"],
            "request_input": phrase["request_input"],
            "instructions": instructions,
            "output": output_path.relative_to(output_root).as_posix(),
            "status": "pending",
        }
        save_batch_manifest(manifest_path, settings, requests, entries)
        payload = build_payload(args, phrase["request_input"], instructions)
        print(f"[{index}/{len(requests)}] Generating {phrase['id']}…", file=sys.stderr)
        audio, content_type, generation_id = request_audio(payload, args.timeout, api_key)
        atomic_write(output_path, audio)
        entries[phrase["id"]] = {
            "id": phrase["id"],
            "text": phrase["text"],
            "request_input": phrase["request_input"],
            "instructions": instructions,
            "output": output_path.relative_to(output_root).as_posix(),
            "content_type": content_type,
            "generation_id": generation_id,
            "bytes": len(audio),
            "status": "complete",
            "completed_at": utc_now(),
        }
        save_batch_manifest(manifest_path, settings, requests, entries)

    print(f"Batch complete: {len(requests)} phrases; manifest {manifest_path}.")


def create_parser() -> argparse.ArgumentParser:
    parser = argparse.ArgumentParser(description="Generate audio phrase files with OpenRouter text-to-speech models.")
    commands = parser.add_subparsers(dest="command", required=True)

    key = commands.add_parser("key", help="Manage the OpenRouter key in macOS Keychain.")
    key_actions = key.add_subparsers(dest="key_action", required=True)
    key_actions.add_parser("set", help="Securely prompt macOS Keychain to store the API key.")

    models = commands.add_parser("models", help="List current OpenRouter speech models and voice metadata.")
    models.add_argument("--timeout", type=float, default=60, help="Request timeout in seconds (default: 60).")

    for name in ("single", "batch"):
        command = commands.add_parser(name, help="Generate one phrase or a JSONL batch.")
        command.add_argument("--model", required=True, help="OpenRouter text-to-speech model id.")
        command.add_argument("--voice", help="Voice id supported by the selected model.")
        command.add_argument("--locale", default="en-US", help="Locale recorded in output metadata (default: en-US).")
        command.add_argument("--response-format", choices=sorted(FORMATS), default="mp3")
        command.add_argument("--instructions", help="Model-supported delivery directions; unsupported fields may be ignored by providers.")
        command.add_argument("--speed", type=float, help="Playback speed multiplier when supported by the selected model.")
        command.add_argument("--provider-options-json", dest="provider_options_json", help="JSON object keyed by provider slug for provider.options passthrough.")
        command.add_argument("--timeout", type=float, default=180, help="Per-request timeout in seconds (default: 180).")

    single = commands.choices["single"]
    single.add_argument("--id", default="phrase", help="Phrase identifier stored in metadata.")
    single.add_argument("--text", required=True, help="Exact phrase text to speak.")
    single.add_argument("--request-input", help="Optional model syntax (for example supported inline audio tags); defaults to --text.")
    single.add_argument("--output", required=True, help="Destination .mp3 or .pcm file.")

    batch = commands.choices["batch"]
    batch.add_argument("--input", required=True, help="JSONL phrase requests with id and text fields.")
    batch.add_argument("--output-dir", required=True, help="Root directory for generated phrase files.")
    batch.add_argument("--manifest", help="Manifest path (default: <output-dir>/manifest.json).")
    batch.add_argument("--resume", action="store_true", help="Skip completed files recorded in the matching manifest.")

    return parser


def main(argv: list[str] | None = None) -> int:
    parser = create_parser()
    args = parser.parse_args(argv)
    try:
        if args.command == "key":
            store_keychain_key()
        elif args.command == "models":
            if args.timeout <= 0:
                raise RequestError("Timeout must be greater than zero.")
            list_speech_models(args.timeout, read_keychain_key())
        else:
            args.provider_options = parse_provider_options(args.provider_options_json)
            if not args.model.strip() or not args.locale.strip() or (args.voice is not None and not args.voice.strip()):
                raise RequestError("Model, locale, and any supplied voice id must not be blank.")
            if args.speed is not None and args.speed <= 0:
                raise RequestError("Speed must be greater than zero.")
            if args.timeout <= 0:
                raise RequestError("Timeout must be greater than zero.")
            if args.command == "single":
                if not args.text.strip() or not args.id.strip():
                    raise RequestError("Phrase text and id must not be blank.")
                if args.request_input is not None and not args.request_input.strip():
                    raise RequestError("Model request input must not be blank when supplied.")
                run_single(args)
            else:
                run_batch(args)
    except RequestError as exc:
        print(f"Error: {exc}", file=sys.stderr)
        return 2
    except OSError as exc:
        print(f"File error: {exc}", file=sys.stderr)
        return 2
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
