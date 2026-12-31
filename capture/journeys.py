"""Match a local F8 review to an ET export. Never upload or infer a test result."""
import html
import json
import uuid
from pathlib import Path

MAP = json.loads(Path(__file__).with_name("journeys.json").read_text())


def match(mapping, stories):
    by_id = {story["id"]: story for story in stories}
    for key, steps in mapping.items():
        story = by_id.get(key)
        if not story or story["steps"] != [s["interaction"] for s in steps]:
            raise ValueError(f"Review the ET step order for {key} before attaching screenshots")
        for step in steps:
            if step["checkpoint"] not in step["frames"]:
                raise ValueError(f"Missing checkpoint for {key}")
    return by_id


def checkpoints(steps, available):
    return [dict(position=i, interaction_id=s["interaction"], test=s["check"],
                 result="REVIEW", screenshot=s["checkpoint"] + ".png")
            for i, s in enumerate(steps, 1) if s["checkpoint"] in available]


def review_trips(folder, version, stories, available):
    by_id = match(MAP, stories)
    screen = folder / "screen.txt"
    size = screen.read_text(encoding="utf-8-sig").strip() if screen.exists() else "unknown screen"
    run = dict(revision="v" + version, environment="WorkshopGuide synthetic scenes, visual review only",
               viewport=f"7 Days to Die on macOS, {size}, cropped Workshop panel",
               viewport_key="desktop", execution_id=str(uuid.UUID(folder.name)))
    page = ['<h1>Player journeys</h1><p>Can a new player find the next action, predict the cost and confirm the outcome?</p>']
    for key, steps in MAP.items():
        story = by_id[key]
        page.append(f'<h2>{html.escape(story["name"])}</h2><p>{html.escape(story["narrative"])}</p>')
        for i, step in enumerate(steps, 1):
            page.append(f'<h3>{i}. {step["interaction"]}</h3><p>{html.escape(step["check"])}</p>')
            for frame in step["frames"]:
                if frame in available:
                    page.append(f'<figure><figcaption>{frame}</figcaption><img src="{frame}.png" alt="{frame}"></figure>')
                else:
                    page.append(f'<p>Missing capture: {frame}</p>')
        draft = folder / f"{key}.draft.json"
        draft.write_text(json.dumps(dict(run, steps=checkpoints(steps, available)), indent=2))
    for key in by_id.keys() - MAP.keys():
        page.append(f'<p>No capture sequence for {html.escape(key)}</p>')
    return page
