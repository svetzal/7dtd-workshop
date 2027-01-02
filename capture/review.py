"""Compare a completed F8 capture with reviewed guide images. Never publish files."""
import argparse
import base64
import html
import os
import json
import sys
from journeys import MAP, review_trips
from pathlib import Path
import re
import subprocess

PANELS = (
    "home", "expedition",
    "plan", "plan-ready",
    "progress",
    "forges", "dew",
    "stash", "vehicle-stash", "prepare", "restock", "boxes", "storage", "stash-rules", "loadouts", "backpack-update", "toolbelt", "belt-upgrades", "find", "organize",
    "locations", "workstations",
    "settings-crafting", "settings-inventory", "settings-shortcuts",
)
ROOT = Path(__file__).resolve().parents[1]
GAME = Path(os.environ.get("GameDir", Path.home() / "Library/Application Support/Steam/steamapps/common/7 Days To Die"))


def latest(folder):
    markers = list(folder.glob("*/version.txt"))
    if not markers:
        raise SystemExit(f"No completed captures in {folder}. In solo play, press F8.")
    return max(markers, key=lambda path: path.stat().st_mtime_ns).parent


def pixels(path):
    # Decode only. Never resize a comparison or overwrite the input.
    raw = subprocess.check_output(["magick", str(path), "-depth", "8", "ppm:-"])
    header, data = raw.split(b"\n255\n", 1)
    magic, w, h = header.split()
    if magic != b"P6" or len(data) != 3 * int(w) * int(h):
        raise ValueError(f"Unexpected RGB data for {path}")
    return int(w), int(h), data


def comparison(before, after):
    w, h, old = before
    if (w, h) != after[:2]:
        return f"Review framing · {w} × {h} → {after[0]} × {after[1]}"
    new = after[2]
    # Ignore the build label only, in Workshop's 940 × 644 panel coordinates.
    right = w * 800 // 940
    top = (h * 36 + 643) // 644
    changes = 0
    for y in range(h):
        start = y * w * 3
        end = start + (right if y < top else w) * 3
        if old[start:end] == new[start:end]:
            continue
        changes += sum(old[i:i+3] != new[i:i+3] for i in range(start, end, 3))
    return f"Review · {changes:,} changed pixels" if changes else "Unchanged outside build label"


def embed(path, label):
    mime = "png" if path.suffix == ".png" else "jpeg"
    data = base64.b64encode(path.read_bytes()).decode()
    return f'<figure><figcaption>{label}</figcaption><img alt="{label}" src="data:image/{mime};base64,{data}"></figure>'


def report(current, baseline, stories=None):
    version = (current / "version.txt").read_text(encoding="utf-8-sig").strip()
    if not re.fullmatch(r"\d+\.\d+\.\d+", version):
        raise ValueError("Invalid capture version")
    page = ['''<!doctype html><meta charset="utf-8"><title>Workshop screenshot review</title>
<style>body{background:#202020;color:#eee;font:16px system-ui;margin:2rem}
section{display:grid;grid-template-columns:1fr 1fr;gap:1em}figure{margin:0}
img{width:100%;margin-top:.6em}h2{border-top:1px solid #777;padding-top:1em}
small{color:#f1d9a8;font-weight:400;margin-left:1em}</style>''',
            f"<h1>Workshop v{version} screenshot review</h1>",
            "<p>Check text, icons, warnings and framing before publishing. Pixel counts exclude the version label.</p>"]
    available = set()
    extra = [frame for steps in MAP.values() for step in steps for frame in step["frames"]]
    for panel in dict.fromkeys([*PANELS, *extra]):
        image = current / (panel + ".png")
        if not image.exists() and panel not in PANELS:
            print(panel, "Missing capture")
            continue
        new = pixels(image)
        available.add(panel)
        if abs(new[0] - new[1] * 940 / 644) > 4 or len(set(new[2])) < 16:
            raise ValueError(f"Check blank or misframed capture {image}")
        old = next((p for p in (baseline / (panel + ext) for ext in (".png", ".jpg")) if p.is_file()), None)
        status = comparison(pixels(old), new) if old else "First capture"
        print(panel, status)
        page.extend([f"<h2>{panel.replace('-', ' ').title()}<small>{html.escape(status)}</small></h2><section>",
                     embed(old, "Reference") if old else "<p>No reference yet</p>",
                     embed(image, "Candidate"), "</section>"])
    if stories is not None:
        page[3:3] = review_trips(current, version, stories, available)
    output = current / "review.html"
    output.write_text("\n".join(page), encoding="utf-8")
    print(output)
    return output


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("current", type=Path, nargs="?")
    parser.add_argument("--baseline", type=Path, default=ROOT / "book/src/images")
    parser.add_argument("--journeys", action="store_true", help="Read ET journey JSON on stdin")
    args = parser.parse_args()
    report(args.current or latest(GAME / "Mods/WorkshopGuide/shots"), args.baseline,
           json.load(sys.stdin) if args.journeys else None)
