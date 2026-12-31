"""Build the player guide and check links as served under a project subpath."""
from html.parser import HTMLParser
from pathlib import Path
from shutil import copytree, copy2
from subprocess import run
from tempfile import TemporaryDirectory
from urllib.parse import unquote, urlsplit
from xml.etree import ElementTree
import os
import json
import re

root = Path(__file__).resolve().parent
output = root / "book"
version = "v" + ElementTree.parse(root.parent / "ModInfo.xml").find("Version").attrib["value"]
tag = os.getenv("GITHUB_REF", "")
release = tag.startswith("refs/tags/")
if release and tag != "refs/tags/" + version:
    raise SystemExit(f"Release tag must match {version}")
status = "Release" if release else "Development preview"
banner = f'<p class="guide-version"><strong>{status} · Workshop {version}</strong> · 7 Days to Die 3.5 (b16)'
if not release:
    banner += '<br>Some features may be ahead of the latest download.'
banner += '</p>'

journeys = json.loads((root.parent / "capture/journeys.json").read_text())


def check_tours(body):
    tours = {}
    for key, interaction in re.findall(r"<!-- journey (\w+) (\w+) -->", body):
        tours.setdefault(key, []).append(interaction)
    for key, interactions in tours.items():
        if interactions != [step["interaction"] for step in journeys.get(key, [])]:
            raise SystemExit(f"Check guide steps for {key} against capture/journeys.json")


with TemporaryDirectory() as directory:
    project = Path(directory)
    for name in ("book.toml", "guide.css"):
        copy2(root / name, project)
    source = copytree(root / "src", project / "src")
    for chapter in source.glob("*.md"):
        if chapter.name == "SUMMARY.md":
            continue
        title, body = chapter.read_text().split("\n", 1)
        check_tours(body)
        chapter.write_text(f"{title}\n\n{banner}\n{body}")
    run(["mdbook", "build", str(project), "--dest-dir", str(output)], check=True)


class Links(HTMLParser):
    def __init__(self):
        super().__init__()
        self.ids = set()
        self.urls = []

    def handle_starttag(self, tag, attrs):
        for key, value in attrs:
            if key == "id":
                self.ids.add(value)
            elif key in ("href", "src") and value:
                self.urls.append(value)


pages = {}
for page in output.rglob("*.html"):
    pages[page] = Links()
    pages[page].feed(page.read_text())
for page, links in pages.items():
    for url in links.urls:
        ref = urlsplit(url)
        if ref.netloc or ref.scheme:
            continue
        path = (page.parent / unquote(ref.path).removeprefix("/7dtd-workshop/")).resolve() if ref.path else page
        if path.is_dir():
            path /= "index.html"
        if not path.is_relative_to(output) or not path.is_file() or (
            ref.fragment and path in pages and unquote(ref.fragment) not in pages[path].ids
        ):
            raise SystemExit(f"Broken link in {page.name}: {url}")
for chapter in (root / "src").glob("*.md"):
    if chapter.name != "SUMMARY.md" and banner not in (output / chapter.with_suffix(".html").name).read_text():
        raise SystemExit(f"Missing version in {chapter.name}")
print(f"Verified {len(pages)} HTML files for {status} {version}")
