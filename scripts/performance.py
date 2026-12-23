"""Summarize isolated Windows measurements without combining separate runs."""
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
    if rows and rows[-1]["cycles"]:
        block(f"Stress run with {int(rows[-1]['cycles'])} changes",rows)
    elif len(warm) < 31:
        lines.extend(["Incomplete run. Need 31 samples starting after 60 seconds.",""])
    else:
        block("First five minutes after warm-up",warm[:31])
        window=warm[:31]
        a,b=window[0],window[-1]
        seconds=b["seconds"]-a["seconds"]
        valid=(299.5 <= seconds <= 300.5 and 60 <= a["seconds"] < 61
               and all(9.5 <= y["seconds"]-x["seconds"] <= 10.5 for x,y in zip(window,window[1:]))
               and all(r["visible"]==r["pets"]==a["pets"] for r in window))
        limit={1:80,3:130}.get(a["pets"])
        if not valid: lines.append("Incomplete visibility or sampling interval. No verdict.")
        elif limit:
            cpu=(b["cpuSeconds"]-a["cpuSeconds"])*100/(seconds*a["logicalCpus"])
            passed=mean(s["workingMiB"] for s in window)<=limit and cpu<.3
            lines.append(f"{'PASS' if passed else 'FAIL'} for {limit} MiB mean and CPU below 0.3%.")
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
