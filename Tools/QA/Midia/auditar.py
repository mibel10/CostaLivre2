#!/usr/bin/env python3
"""Audit source media and Unity import policy; does not build or change assets."""
import argparse
import json
from pathlib import Path
import re
import subprocess

AUDIO = {".aif", ".aiff", ".aac", ".flac", ".m4a", ".mp3", ".ogg", ".opus", ".wav"}
VIDEO = {".asf", ".avi", ".m4v", ".mkv", ".mov", ".mp4", ".mpeg", ".mpg", ".ogv", ".webm", ".wmv"}
ENGINE = {"EngineSport.wav": 24899, "EngineStreet.wav": 26563}
POSITIONAL_CITY = {"BikeMotor.ogg", "StreetMotor.ogg", "Siren.ogg",
                   "Conversation1.ogg", "Conversation2.ogg", "Conversation3.ogg"}
AMBIENT_CITY = {"DistantTraffic.ogg", "Wind.ogg"}


def settings(meta):
    def integer(name):
        m = re.search(rf"(?m)^\s+{name}: (\d+)\s*$", meta)
        return int(m[1]) if m else None

    return (integer("compressionFormat"), integer("loadType"), integer("forceToMono"),
            bool(re.search(r"(?m)^  platformSettingOverrides: \{\}$", meta)))


def check(relative, stream, imported):
    codec = stream.get("codec_name")
    channels = stream.get("channels")
    compression, load, forced, no_overrides = imported
    errors = []
    engine = ENGINE.get(relative.name) if relative.parent.name == "Sfx2026" else None
    if not no_overrides:
        errors.append("Unity platform overrides require review")
    if forced not in (0, 1):
        errors.append("missing forceToMono")
    if compression != (0 if engine else 1):
        errors.append("unexpected Unity import codec")
    if relative.suffix.lower() == ".ogg" and codec != "vorbis":
        errors.append("expected Ogg Vorbis source (not Opus)")
    if relative.parent.name == "Score" or relative.name in AMBIENT_CITY and relative.parent.name == "CityAudio":
        if channels != 2 or forced != 0:
            errors.append("stereo score/ambient bed must stay stereo")
    if relative.parent.name == "CityAudio" and relative.name in POSITIONAL_CITY and channels != 1:
        errors.append("positional city source must be mono")
    if engine and (codec != "pcm_s16le" or channels != 1 or stream.get("sample_rate") != "32000"
                   or stream.get("time_base") != "1/32000" or stream.get("duration_ts") != engine or load != 0):
        errors.append("engine loop PCM, mono, sample count or load mode changed")
    if relative.parent.name in {"Cinematics", "Falas"} and (load != 0 or forced != 0):
        errors.append("keep dialogue channels and DecompressOnLoad for sample analysis")
    return errors


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", nargs="?", type=Path, default=Path(__file__).resolve().parents[3])
    args = parser.parse_args()
    assets = args.root / "Assets"
    if not assets.is_dir():
        parser.error(f"missing project Assets directory: {assets}")
    errors, found, inventory = [], set(), {}
    for item in sorted(assets.rglob("*")):
        ext = item.suffix.lower()
        if not item.is_file() or ext not in AUDIO | VIDEO:
            continue
        relative = item.relative_to(args.root)
        count, size = inventory.get(ext, (0, 0))
        inventory[ext] = count + 1, size + item.stat().st_size
        if ext in VIDEO:
            errors.append(f"{relative}: video introduced; review codec, playback platforms and import policy")
            continue
        try:
            probe = subprocess.run(["ffprobe", "-v", "error", "-select_streams", "a:0",
                                  "-show_entries", "stream=codec_name,channels,sample_rate,time_base,duration_ts",
                                  "-of", "json", str(item)], check=True, capture_output=True, text=True)
            stream = json.loads(probe.stdout)["streams"][0]
            meta = item.with_suffix(item.suffix + ".meta").read_text()
            errors.extend(f"{relative}: {reason}" for reason in check(relative, stream, settings(meta)))
            if relative.parent.name == "Sfx2026" and relative.name in ENGINE:
                found.add(relative.name)
        except (OSError, ValueError, KeyError, IndexError, subprocess.CalledProcessError) as exc:
            errors.append(f"{relative}: cannot verify source/import metadata ({exc})")
    for missing in sorted(ENGINE.keys() - found):
        errors.append(f"expected engine loop missing: {missing}")
    for ext, (count, size) in sorted(inventory.items()):
        print(f"{ext}: {count} files / {size:,} source bytes")
    if not any(ext in VIDEO for ext in inventory):
        print("No source videos found")
    for error in errors:
        print(f"ERROR {error}")
    return 1 if errors else 0


if __name__ == "__main__":
    raise SystemExit(main())
