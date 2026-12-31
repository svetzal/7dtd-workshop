"""Read-only comparisons between local sessions and ET's ordered interactions."""
from collections import Counter
from html import escape
import json
from pathlib import Path
import subprocess


ROOT = Path(__file__).resolve().parents[1]
MAPPED = {key: [step["interaction"] for step in steps]
          for key, steps in json.loads((ROOT / "capture/journeys.json").read_text()).items()}


def catalog(offline=False):
    if not offline:
        try:
            data = subprocess.run(["et", "list", "journeys", "--all", "--json"], cwd=ROOT,
                                  capture_output=True, check=True, timeout=10, stdin=subprocess.DEVNULL)
            rows = json.loads(data.stdout)
            if isinstance(rows, list) and all(isinstance(r, dict) and isinstance(r.get("steps"), list)
                                             and "id" in r and "name" in r for r in rows):
                return rows, "ET"
        except (OSError, subprocess.SubprocessError, ValueError):
            pass
    return [dict(id=k, name=k, steps=v) for k, v in MAPPED.items()], (
        "Local capture map" if offline else "ET unavailable · local capture map")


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


def evidence(events):
    """Return ordered step witnesses within a single episode, never across saves."""
    best = {}
    paths = {}
    trace = []
    pending = {}
    saved_gear = {}
    active_loadout = switched = None
    applied = reviewed_result = False
    source = None
    previous = 0
    detailed = any(e["event"] == "button" for e in events)

    def step(key, position, index):
        path = pending.get(key, [])
        if position == 0:
            path = []
        if len(path) != position:
            return
        path = path + [index]
        pending[key] = path
        if len(path) > len(best.get(key, [])):
            best[key] = path

    for i, event in enumerate(events):
        name = event["event"]
        d = event.get("details", {})
        button = d.get("control")
        boundary = event["ms"] - previous > 300000 or name in ("workshop.close", "planner", "observer.gap", "stop")
        if boundary:
            pending.clear()
            source = None
            trace.clear()
        if boundary or name == "loadout.cleared":
            active_loadout = switched = None
            applied = reviewed_result = False
        if name in ("loadout.scan", "loadout.saved") and d.get("name"):
            if name == "loadout.saved" or active_loadout != d["name"]:
                switched = d["name"] if (name == "loadout.saved" and active_loadout and
                                         active_loadout != d["name"] and d.get("screen") == "Preview") else None
                applied = reviewed_result = False
            active_loadout = d["name"]
        elif name == "loadout.applied" and switched:
            applied = True
        elif name == "loadout.failed":
            switched = None
            applied = reviewed_result = False
        elif name == "loadout.result" and applied:
            message = d.get("message", "")
            reviewed_result = message.startswith((switched + ":", switched + "   /   ", switched + " ready."))
            if reviewed_result:
                step("switch_loadout", 0, i)
            applied = False
        elif button == "View details" and reviewed_result:
            step("switch_loadout", 1, i)
            reviewed_result = False
        previous = event["ms"]
        if (name.startswith("panel.") and name != "panel.stash") or name in ("stash.warning", "stash.unavailable"):
            pending.pop("pin", None)
            source = None
            for key in ("first_haul", "unload_vehicle", "place_engine"):
                pending.pop(key, None)
        if name == "stash.preview":
            source = event["source"]
            key = "first_haul" if source == "backpack" else "unload_vehicle"
            if event.get("items", 0) > 0:
                step(key, 0, i)
            else:
                pending.pop(key, None)
            if source != "backpack":
                pending.pop("place_engine", None)
            elif len(pending.get("place_engine", [])) == 2 and event["items"] > 0:
                step("place_engine", 2, i)
            elif event["unmatched"] and detailed:
                step("place_engine", 0, i)
        elif button == "Selection" and pending.get("pin"):
            step("place_engine", 1, i)
            pending.pop("pin")
        elif button == "Back":
            pending.pop("pin", None)
        elif button == "Pin to box..." and "place_engine" in pending:
            pending["pin"] = [i]
        elif name == "stash.receipt" and event["items"] > 0 and event["source"] == source:
            step("first_haul" if source == "backpack" else "unload_vehicle", 1, i)
            if source == "backpack":
                step("place_engine", 3, i)
            source = None
        elif button in ("Replace saved toolbelt with current", "From backpack", "From locked slots"):
            pending["save"] = i
        elif name == "loadout.saved" and d.get("belt") and "save" in pending:
            step("return_to_hunting", 0, i)
            saved_gear[d["name"]] = i
            pending.pop("save")
        elif name == "loadout.result":
            for loadout, saved in saved_gear.items():
                if d["message"].startswith(loadout + " ready."):
                    step("return_to_hunting", 0, saved)
                    step("return_to_hunting", 1, i)
                    break
        elif name == "panel.progress" or button == "Workshop order":
            if len(pending.get("recover_order", [])) == 2:
                step("recover_order", 2, i)
            else:
                pending["progress"] = i
            step("repair_kits", 2, i)
        elif button in ("Resume", "Craft extra + resume") and "progress" in pending:
            step("recover_order", 0, pending["progress"])
            step("recover_order", 1, i)
        elif name == "panel.craft":
            pending["craft"] = [i]
        elif button == "Submit plan" and "craft" in pending:
            pending["submit"] = i
        elif name in ("craft.queued", "craft.failed") and d.get("item") == "resourceRepairKit" and "submit" in pending:
            step("repair_kits", 0, pending["craft"][0])
            if name == "craft.queued":
                step("repair_kits", 1, i)
            pending.pop("submit")

        # Look for repeatable paths outside the mapped checkpoint sequences.
        if name.startswith("panel."):
            label = name[6:]
        elif name in ("loadout.saved", "loadout.applied", "inventory.applied", "craft.queued", "container.open"):
            label = name
        else:
            continue
        if trace and trace[-1][0] == label:
            continue
        trace.append((label, i))
        trace = trace[-3:]
        if len(set(x for x, _ in trace)) == 3 and event["ms"] - events[trace[0][1]]["ms"] <= 120000:
            if any("." in x for x, _ in trace):
                paths.setdefault(tuple(x for x, _ in trace), trace[0][1])
    return best, paths


def comparison(events, history, rows, source, stage):
    current, paths = evidence(events)
    finished = events[-1]["event"] == "stop"
    complete = history + ([(current, paths)] if finished else [])
    status = "This session is included." if finished else "This unfinished session is excluded from counts."
    counts = Counter(path for _, found in complete for path in found)
    parts = [f"<h2>Journey review</h2><p>{escape(source)} · {escape(stage)} · {len(complete)} finished sessions. "
             f"{status}</p>",
             "<p>Links show ordered evidence. A match does not prove the player’s intent, exact items or satisfaction.</p>",
             "<table><tr><th>Journey</th><th>This session</th><th>Matched / started</th></tr>"]
    for row in rows:
        key, steps = row["id"], row["steps"]
        title = escape(row["name"])
        if key not in MAPPED or steps != MAPPED[key]:
            parts.append(f"<tr><td>{title}</td><td>Needs evidence mapping</td><td>—</td></tr>")
            continue
        hits = current.get(key, [])
        started = sum(key in result for result, _ in complete)
        matched = sum(len(result.get(key, [])) == len(steps) for result, _ in complete)
        links = " → ".join(f'<a href="#e{idx}">{escape(step)}</a>' for step, idx in zip(steps, hits))
        status = "Matched" if len(hits) == len(steps) else "Partial" if hits else "No evidence"
        if not hits:
            links = escape(" → ".join(steps))
        if hits and len(hits) < len(steps):
            links += " · Next expected " + escape(steps[len(hits)])
        # A failure after starting is evidence of friction. Only suggest retirement
        # when repeated alternative completions also exist, never for silence.
        flag = " · Review for friction" if started >= 3 and not matched else ""
        goal = escape(row.get("narrative", ""))
        if goal:
            title = f"<details><summary>{title}</summary>{goal}</details>"
        parts.append(f"<tr><td>{title}</td><td>{status}<br>{links}</td><td>{matched} / {started}{flag}</td></tr>")
    parts.append("</table><h2>Retirement review</h2>")
    candidates = []
    for row in rows:
        key = row["id"]
        if key not in MAPPED or row["steps"] != MAPPED[key]:
            continue
        alternatives = [other["id"] for other in rows if other["id"] != key and row.get("goal")
                        and other.get("goal") == row["goal"] and other["steps"] == MAPPED.get(other["id"])]
        opportunities = sum(key in result and any(len(result.get(k, [])) == len(MAPPED[k]) for k in alternatives)
                            for result, _ in complete)
        if opportunities >= 3 and not any(len(result.get(key, [])) == len(MAPPED[key]) for result, _ in complete):
            candidates.append(f"{escape(row['name'])} · another path to the same goal matched in {opportunities} sessions")
    parts.append("<br>".join(candidates) or "No candidates with enough evidence.")
    parts.append("<p>Requires three finished sessions with a start and an alternative match for the same goal, "
                 "and no matches here. Check for blockers or missing evidence first. ET stays unchanged.</p>"
                 "<h2>Recurring paths to investigate</h2>")
    found = []
    for path, count in counts.most_common():
        if count < 2:
            break
        label = escape(" → ".join(path))
        if path in paths:
            label = f'<a href="#e{paths[path]}">{label}</a>'
        found.append(f"<li>{label} · {count} sessions</li>")
    parts.append("<ul>" + "".join(found[:10]) + "</ul>" if found else "<p>No path repeated in two finished sessions.</p>")
    return "".join(parts)
