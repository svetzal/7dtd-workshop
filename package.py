"""Package the Release build as a single folder for the game's Mods directory."""

import os
import re
from pathlib import Path
import xml.etree.ElementTree as ET
from zipfile import ZipFile, ZIP_DEFLATED

version = ET.parse("ModInfo.xml").find("Version").attrib["value"]
if os.getenv("GITHUB_REF_TYPE") == "tag":
    if os.environ["GITHUB_REF_NAME"] != f"v{version}":
        raise SystemExit(f"Expected release tag v{version} for this ModInfo.xml")
    sections = re.split(r"^## ", Path("CHANGELOG.md").read_text(), flags=re.MULTILINE)
    entries = [section.partition("\n")[2].strip() for section in sections[1:]
               if re.fullmatch(rf"\[{re.escape(version)}\] - \d{{4}}-\d{{2}}-\d{{2}}", section.partition("\n")[0])]
    if len(entries) != 1 or not entries[0]:
        raise SystemExit(f"Expected one populated changelog entry for {version}")
    if "GITHUB_OUTPUT" in os.environ:
        with open(os.environ["GITHUB_OUTPUT"], "a") as output:
            print("notes<<END_WORKSHOP_NOTES", entries[0], "END_WORKSHOP_NOTES", sep="\n", file=output)

windows = "Config/XUi_InGame/windows.xml"
ET.parse(windows)
target = Path("bin/Release/netstandard2.1")
files = {
    "LICENSE": Path("LICENSE"),
    "Workshop.dll": Path("host") / target / "Workshop.dll",
    "WorkshopPlans.bytes": target / "Workshop.Diagnostics.dll",
    "ModInfo.xml": Path("ModInfo.xml"),
    windows: Path(windows),
    "Config/Localization.csv": Path("Config/Localization.csv"),
}

output = Path(f"dist/Workshop-{version}.zip")
output.parent.mkdir(exist_ok=True)
with ZipFile(output, "w", ZIP_DEFLATED) as archive:
    for name, source in files.items():
        archive.write(source, f"Workshop/{name}")

with ZipFile(output) as archive:
    if any("observer" in name.lower() or name.endswith(".jsonl") for name in archive.namelist()):
        raise SystemExit("Developer observer files in player ZIP")
    for name, source in files.items():
        data = archive.read(f"Workshop/{name}")
        if not data or data != source.read_bytes():
            raise SystemExit(f"Invalid packaged file {name}")
print(output)
