"""Build a local timeline for a solo playtest."""
import argparse
from html import escape
import json
import journey_review as journeys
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
        if name == "observer.gap":
            preview = receipt = None
            yield index, "Workshop observation gap. Recording continued."
        if name == "bookmark":
            yield index, "Bookmark"
        details = event.get("details", {})
        if name in ("craft.skipped", "craft.failed", "loadout.failed"):
            yield index, " · ".join(filter(None, (details.get("item"), details.get("reason") or details.get("error"))))
        if name == "loadout.scan" and details.get("blocked"):
            yield index, details["blocked"]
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


def describe(event):
    fields = event.get("details")
    if fields is None:
        return escape(" · ".join(f"{k} {v}" for k, v in event.items() if k not in ("ms", "event")))
    parts = [escape(event["panel"])] if event.get("panel") else []
    for key, value in fields.items():
        if value is None or value == []:
            continue
        if isinstance(value, list):
            rows = "".join(f"<li>{escape(format_row(row))}</li>" for row in value)
            parts.append(f"<details><summary>{escape(key)} ({len(value)})</summary><ul>{rows}</ul></details>")
        else:
            parts.append(f"<b>{escape(key)}</b> {escape(str(value))}")
    return " ".join(parts)


def format_row(row):
    if isinstance(row, str):
        return row
    if "before" in row:
        def stack(item):
            if not item:
                return "empty"
            quality = f" Q{item['quality']}" if item.get("quality") else ""
            wear = f" wear {item['wear']}" if item.get("wear") else ""
            return f"{item['quantity']} {item['item']}{quality}{wear}"
        return f"{row['location']} {row['grid']} slot {row['slot']} · {stack(row['before'])} → {stack(row['after'])}"
    mode = row.get("mode") or (f"Slot {row['slot']}" if "slot" in row else "Per recipe")
    return f"{mode} · {row['quantity']} {row['item']}"


def session_review(path, events, stage, offline):
    def phase(file):
        tag = file.with_suffix(".stage")
        return tag.read_text().strip() if tag.exists() else "unclassified"

    if stage:
        path.with_suffix(".stage").write_text(stage)
    stage = phase(path)
    history = []
    skipped = 0
    for file in path.parent.glob("*.jsonl"):
        if file == path or phase(file) != stage:
            continue
        try:
            other = read_session(file.read_text(encoding="utf-8-sig"))
            if other[-1]["event"] == "stop":
                history.append(journeys.evidence(other))
        except (OSError, ValueError, KeyError, TypeError):
            skipped += 1
    rows, source = journeys.catalog(offline)
    result = journeys.comparison(events, history, rows, source, stage)
    if skipped:
        result += f"<p>Skipped {skipped} unreadable recordings.</p>"
    return result


def render(events, analysis=""):
    links = "".join(f'<li><a href="#e{i}">{clock(events[i]["ms"])} · {escape(reason)}</a></li>'
                    for i, reason in sorted([*review(events), *journeys.friction(events)]))
    rows = []
    for i, event in enumerate(events):
        detail = describe(event)
        rows.append(f'<tr id="e{i}"><td>{clock(event["ms"])}</td><td>{escape(event["event"])}</td>'
                    f'<td>{detail}</td></tr>')
    state = "Stopped" if events[-1]["event"] == "stop" else "Live or interrupted"
    return f"""<!doctype html><meta charset="utf-8"><title>Workshop Observer</title>
<style>body{{font:16px/1.6 system-ui;background:#172126;color:#eee;margin:4% auto;width:92%;max-width:960px}}
a,h2{{color:#9edbcb}}table{{border-collapse:collapse;width:100%;font-variant-numeric:tabular-nums}}
td,th{{text-align:left;padding:.5rem;border-bottom:1px solid #415056}}
summary{{cursor:pointer;color:#9edbcb}}td{{overflow-wrap:anywhere}}tr:target{{background:#725328}}tr{{scroll-margin-top:35vh}}</style>
<h1>Workshop Observer</h1>{state} · {clock(events[-1]['ms'])} elapsed
{analysis}
<h2>Moments to review</h2><ul>{links or '<li>No flagged moments</li>'}</ul>
<p>Repeated clicks and backtracking can be deliberate. A later container visit may be unrelated.</p>
<h2>Timeline</h2><p>Slots count occupied stacks. Units count individual items.
Expand supplies, previews and changes for details. Only craft.queued confirms a successful queue submission.</p>
<table><tr><th>Elapsed</th><th>Observation</th><th>Details</th></tr>{''.join(rows)}</table>"""


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("session", type=Path, nargs="?")
    parser.add_argument("--stage", choices=["early", "mid", "late", "unclassified"],
                        help="Remember this play stage for local comparisons")
    parser.add_argument("--offline", action="store_true", help="Use the local capture map without ET")
    args = parser.parse_args()
    path = args.session or max(ROOT.glob("*.jsonl"), key=lambda p: p.stat().st_mtime, default=None)
    if not path:
        parser.error("No sessions found. Enter a solo world with Observer installed.")
    try:
        events = read_session(path.read_text(encoding="utf-8-sig"))
        html = render(events, session_review(path, events, args.stage, args.offline))
    except (ValueError, OSError) as error:
        parser.error(str(error))
    output = path.with_suffix(".html")
    output.write_text(html, encoding="utf-8")
    print(output)
