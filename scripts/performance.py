"""Summarize isolated WPF measurements without combining separate runs."""
from pathlib import Path
from statistics import mean
from collections import Counter
import csv,sys
def summarize(path):
    with path.open(encoding="utf-8-sig") as data:
        rows=[{k:float(v) for k,v in r.items()} for r in csv.DictReader(data)]
    lines=["# "+path.name, ""]
    def block(label, samples):
        if len(samples)<2:return
        a,b=samples[0],samples[-1]
        cpu=(b['cpuSeconds']-a['cpuSeconds'])*100/((b['seconds']-a['seconds'])*a['logicalCpus'])
        ws=[r['workingMiB'] for r in samples]
        states=Counter(int(r['visible']) for r in samples)
        lines.extend([f"## {label}","",f"{a['seconds']:.1f}–{b['seconds']:.1f} s, {len(samples)} samples, {int(a['logicalCpus'])} logical processors, visible count → samples {dict(states)}.",
            f"CPU {cpu:.3f}% · working set {mean(ws):.2f} MiB mean, {max(ws):.2f} MiB peak, {sum(x>150 for x in ws)} samples above 150 MiB.",
            " · ".join(f"{key} {int(a[key])} → {int(b[key])} (max {int(max(s[key] for s in samples))})" for key in ["handles","gdi","user"]),""])
    warm=[s for s in rows if s["seconds"]>=60]
    block("First five minutes after warm-up",warm[:31])
    if len(warm)>35:
        block("All post-warm-up samples",warm)
        block("Last five minutes",warm[-31:])
        visible = []
        latest = []
        for sample in warm:
            if sample["pets"] != sample["visible"]:
                visible.clear()
                continue
            visible.append(sample)
            if len(visible) >= 31:
                latest = visible[-31:]
        block("Last five minutes with all animals visible", latest)
    result="\n".join(lines)+"\n"
    path.with_suffix(".md").write_text(result,encoding="utf-8")
    print(result)
if __name__=="__main__":
    for version in sys.argv[1:]:
        for path in (Path("artifacts")/version/"perf").glob("measure-*.csv"):summarize(path)
