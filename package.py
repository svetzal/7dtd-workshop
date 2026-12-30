"""Package the Release build as a single folder for the game's Mods directory."""

import os
from pathlib import Path
import xml.etree.ElementTree as ET
from zipfile import ZipFile, ZIP_DEFLATED

version = ET.parse("ModInfo.xml").find("Version").attrib["value"]
if os.getenv("GITHUB_REF_TYPE") == "tag" and os.environ["GITHUB_REF_NAME"] != f"v{version}":
    raise SystemExit(f"Expected release tag v{version} for this ModInfo.xml")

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
    for name, source in files.items():
        data = archive.read(f"Workshop/{name}")
        if not data or data != source.read_bytes():
            raise SystemExit(f"Invalid packaged file {name}")
print(output)
