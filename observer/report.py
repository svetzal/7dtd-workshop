"""Build a local timeline for a solo playtest."""
import argparse
from html import escape
import json
from pathlib import Path

ROOT = Path.home() / ".workshop-observer"


def read_session(text):
    events = []
    for line in text.splitlines(keepends=True):
        try:
            events.append(json.loads(line))
        except json.JSONDecodeError:
            if line.endswith("\n"):
                raise
    if not events:
        raise ValueError("No complete events yet")
    return events


def clock(ms):
    return f"{ms // 60000}:{ms / 1000 % 60:04.1f}"


def review(events):
    journeys = json.loads((Path(__file__).resolve().parents[1] / "capture/journeys.json").read_text())
    preview = receipt = None
    for index, event in enumerate(events):
        name = event["event"]
        if name == "bookmark":
            yield index, "Bookmark"
        if name == "stash.preview":
            preview = event
            receipt = None
            if event["unmatched"]:
                yield index, f'{event["unmatched"]} stacks without matching storage'
        elif name in ("stash.warning", "stash.unavailable"):
            yield index, "Review the Stash interruption"
        elif name == "stash.receipt":
            if preview and preview["source"] == event["source"] and event["items"]:
                journey = "first_haul" if event["source"] == "backpack" else "unload_vehicle"
                steps = [step["interaction"] for step in journeys[journey]]
                if steps == ["review_haul", "stash"]:
                    yield index, f'Possible {journey} · {clock(event["ms"] - preview["ms"])} from latest preview'
            preview = None
            receipt = event if event["items"] else None
        elif name == "container.open" and receipt:
            if event["ms"] - receipt["ms"] <= 60000:
                yield index, "Container opened within a minute of Stash"
            receipt = None
        elif name == "workshop.close" or name.startswith("panel."):
            preview = None


def render(events):
    links = "".join(f'<li><a href="#e{i}">{clock(events[i]["ms"])} · {escape(reason)}</a></li>'
                    for i, reason in review(events))
    rows = []
    for i, event in enumerate(events):
        detail = " · ".join(f"{k} {v}" for k, v in event.items() if k not in ("ms", "event"))
        rows.append(f'<tr id="e{i}"><td>{clock(event["ms"])}</td><td>{escape(event["event"])}</td>'
                    f'<td>{escape(detail)}</td></tr>')
    state = "Stopped" if events[-1]["event"] == "stop" else "Live or interrupted"
    return f"""<!doctype html><meta charset="utf-8"><title>Workshop Observer</title>
<style>body{{font:16px/1.6 system-ui;background:#172126;color:#eee;margin:4% auto;width:92%;max-width:960px}}
a,h2{{color:#9edbcb}}table{{border-collapse:collapse;width:100%;font-variant-numeric:tabular-nums}}
td,th{{text-align:left;padding:.5rem;border-bottom:1px solid #415056}}
tr:target{{background:#725328}}tr{{scroll-margin-top:35vh}}</style>
<h1>Workshop Observer</h1>{state} · {clock(events[-1]['ms'])} elapsed
<h2>Moments to review</h2><ul>{links or '<li>No flagged moments</li>'}</ul>
<p>Journey matches use the preview and receipt sequence. A later container visit may be unrelated.</p>
<h2>Timeline</h2><p>Slots count occupied stacks. Units count individual items.
Preview items are proposed. Receipt items were transferred.</p>
<table><tr><th>Elapsed</th><th>Observation</th><th>Details</th></tr>{''.join(rows)}</table>"""


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("session", type=Path, nargs="?")
    args = parser.parse_args()
    path = args.session or max(ROOT.glob("*.jsonl"), key=lambda p: p.stat().st_mtime, default=None)
    if not path:
        parser.error("No sessions found. Enter a solo world with Observer installed.")
    try:
        html = render(read_session(path.read_text(encoding="utf-8-sig")))
    except (ValueError, OSError) as error:
        parser.error(str(error))
    output = path.with_suffix(".html")
    output.write_text(html, encoding="utf-8")
    print(output)
