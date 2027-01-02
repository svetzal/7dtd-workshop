"""Build a local timeline for a solo playtest."""
import argparse
from html import escape
import json
import re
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
        if name == "forge.auto" and details["state"] == "paused":
            yield index, f'{details["location"]} · Auto-load paused · {details["reason"]}'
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
                yield index, f'{event["items"]} items · {clock(event["ms"] - preview["ms"])} from latest preview'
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


def friction(events):
    panels = []
    for i, event in enumerate(events):
        name = event["event"]
        if name.startswith("panel.") or name in ("workshop.close", "stop"):
            panels.append((name, i))
            if name in ("workshop.close", "stop"):
                panels.clear()
            if len(panels) >= 3 and panels[-3][0] == name != panels[-2][0]:
                yield i, "Backtrack · " + " → ".join(p[6:] for p, _ in panels[-3:])
    for i, event in enumerate(events):
        if event["event"] != "stash.preview" or not event.get("items"):
            continue
        for j in range(i + 1, len(events)):
            later = events[j]
            if later["event"] in ("stash.preview", "stash.receipt", "stop"):
                break
            if later["ms"] - event["ms"] > 60000:
                break
            if later["event"] == "container.open":
                yield i, "Container opened after a Stash preview without a receipt · check for a manual transfer"
                break
    # Group consecutive clicks even when saves or inventory samples fall between them.
    clicks = [(i, e) for i, e in enumerate(events) if e["event"] in ("button", "workshop.close", "stop")
              or e["event"].startswith("panel.")]
    start = 0
    while start < len(clicks):
        i, e = clicks[start]
        end = start + 1
        if e["event"] == "button":
            control = e["details"]["control"]
            while (end < len(clicks) and clicks[end][1].get("details", {}).get("control") == control
                   and clicks[end][1]["ms"] - clicks[end-1][1]["ms"] <= 10000):
                end += 1
            if end - start >= 3:
                label = "Next page" if control == ">" and e["details"].get("y") == 575 else control
                yield i, f"{end-start} consecutive clicks · {label}"
        start = end


def shared_shortages(events):
    affected = {}
    for event in events:
        data = event.get("details", {})
        if event["event"] == "craft.shortage":
            ingredient = data.get("ingredient")
        elif event["event"] == "craft.skipped":
            reason = re.sub(r"^Need [\d,.\s]+/\s+", "", data.get("reason") or "")
            match = (re.match(r"^(.+?)\s+/\s+Short [0-9]", reason) or
                     re.match(r"^Hand craft needs [\d,.\s]+ (.+?) \(", reason))
            ingredient = match[1] if match else None
        else:
            continue
        if ingredient and data.get("item"):
            affected.setdefault(ingredient, set()).add(data["item"])
    return "".join(f"<li>{escape(name)} · {escape(', '.join(sorted(items)))}</li>"
                   for name, items in affected.items() if len(items) > 1)


def render(events, stage="unclassified"):
    clicks = sum(e["event"] == "button" for e in events)
    shared = shared_shortages(events)
    lifecycle = ""
    if any(e["event"] in ("craft.stage", "craft.completed", "craft.delivered") for e in events):
        counts = {key: sum(e["event"] == "craft." + key for e in events)
                  for key in ("queued", "stage", "completed", "delivered")}
        lifecycle = (f'<h2>Crafting</h2><p>Submissions {counts["queued"]} · Automatic stages {counts["stage"]} · '
                     f'Station orders completed {counts["completed"]} · Delivered {counts["delivered"]}</p>'
                     '<p>Completion and delivery count station orders observed in this session, including restored orders. '
                     'Player queue submissions have no delivery tracking.</p>')
    links = "".join(f'<li><a href="#e{i}">{clock(events[i]["ms"])} · {escape(reason)}</a></li>'
                    for i, reason in sorted([*review(events), *friction(events)]))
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
· {clicks} button clicks · Stage {escape(stage)}
{lifecycle}{f"<h2>Shared shortages</h2><ul>{shared}</ul>" if shared else ""}<h2>Moments to review</h2><ul>{links or '<li>No flagged moments</li>'}</ul>
<p>Repeated clicks and backtracking can be deliberate. A later container visit may be unrelated.</p>
<h2>Timeline</h2><p>Slots count occupied stacks. Units count individual items.
Expand supplies, previews and changes for details. A queue event alone does not confirm pickup. Older recordings can include automatic stages in craft.queued.</p>
<table><tr><th>Elapsed</th><th>Observation</th><th>Details</th></tr>{''.join(rows)}</table>"""


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("session", type=Path, nargs="?")
    parser.add_argument("--stage", choices=["early", "mid", "late", "unclassified"],
                        help="Remember this play stage beside the recording")
    args = parser.parse_args()
    path = args.session or max(ROOT.glob("*.jsonl"), key=lambda p: p.stat().st_mtime, default=None)
    if not path:
        parser.error("No sessions found. Enter a solo world with Observer installed.")
    try:
        events = read_session(path.read_text(encoding="utf-8-sig"))
        tag = path.with_suffix(".stage")
        if args.stage:
            tag.write_text(args.stage)
        html = render(events, tag.read_text().strip() if tag.exists() else "unclassified")
    except (ValueError, OSError) as error:
        parser.error(str(error))
    output = path.with_suffix(".html")
    output.write_text(html, encoding="utf-8")
    print(output)
