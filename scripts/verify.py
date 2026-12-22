"""Validate the portable ZIP and trial installer extraction in a fresh directory."""
import hashlib
from pathlib import Path
import sys
import xml.etree.ElementTree as ET
from zipfile import ZipFile

root, trial = map(Path, sys.argv[1:3])
lines = ["# MiliDesk " + sys.argv[3], ""]
for name in ("MiliDesk-Setup.exe", "MiliDesk-win-x64.zip"):
    digest = hashlib.sha256((root / name).read_bytes()).hexdigest().upper()
    if digest != (root / (name + ".sha256")).read_text().split()[0]:
        raise ValueError(name)
    lines.append(f"- {name}  SHA256 {digest}")
with ZipFile(root / "MiliDesk-win-x64.zip") as archive:
    expected = {"MiliDesk-win-x64/" + p.relative_to(trial).as_posix(): p
                for p in trial.rglob("*") if p.is_file()}
    if set(archive.namelist()) != set(expected) or len(archive.namelist()) != len(expected):
        raise ValueError("File names differ")
    for name, file in expected.items():
        if archive.read(name) != file.read_bytes() or file.read_bytes() != (root / name).read_bytes():
            raise ValueError(name)
    lines.append(f"- {len(expected)} files match the installer and the uncompressed EXE distribution")
results = {}
# Each invocation produces one TRX per test project. Don't merge stale results.
projects = {"MiliDesk.Core.Tests", "MiliDesk.Windows.Tests", "MiliDesk.Infrastructure.Tests"}
reports = sorted((root / "tests").glob("*.trx"), key=lambda p:p.stat().st_mtime_ns)[-len(projects):]
for trx in reports:
    report = ET.parse(trx)
    names = {Path(t.get("storage")).stem.lower() for t in report.findall(".//{*}UnitTest")}
    if len(names) != 1:
        raise ValueError("Unrecognized test report")
    project = next(p for p in projects if p.lower() in names)
    projects.remove(project)
    for row in report.findall(".//{*}UnitTestResult"):
        results[row.get("testName")] = row.get("outcome")
if projects:
    raise ValueError(f"Missing reports: {projects}")
if not results or set(results.values()) != {"Passed"}:
    raise ValueError("Missing or failing tests")
lines += ["", f"## {len(results)} passed", ""] + ["- " + name for name in sorted(results)]
(root / "TEST-REPORT.md").write_text("\n".join(lines)+"\n",encoding="utf-8")
print(lines[4], lines[6])
