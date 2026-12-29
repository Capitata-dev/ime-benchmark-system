"""Builds the results page (site/index.html) from the result bundles: every
number is computed here from the raw outputs, the sets and labels.tsv.

  python tools/site.py [--out site]
"""
from __future__ import annotations

import argparse
import datetime
import os
import subprocess
import json
import math
import re
import shutil
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent))
import bench  # noqa: E402

ROOT = bench.KIT
NAMES = {
    "tekito": "TEKITO", "tekitolive": "TEKITO (live)", "tekitomix": "TEKITO Mix", "tekitoauto": "TEKITO Auto",
    "tekitodirect": "TEKITO Direct", "msime": "Microsoft IME", "google": "Google 日本語入力",
    "copilot": "Copilot Keyboard", "mozc": "Mozc", "meltype": "Meltype", "beki": "Beki IME", "shunti": "shunti IME", "sumire": "Sumire IME",
    "sweet": "Sweet IME", "mozkey": "Mozkey",
    "shuntilive": "shunti IME (live)", "bekilive": "Beki IME (live)", "meltypelive": "Meltype (live)",
    "sweetlive": "Sweet IME (live)", "mozkeylive": "Mozkey (live)",
    # The same modes measured in a later run on the English tests.
    "tekitomixen": "TEKITO Mix", "sweeten": "Sweet IME",
    # Mixed English typed in one mode, where the Japanese run had a switch key.
    "shuntimix": "shunti IME", "shuntimixlive": "shunti IME (live)", "tekitomixlive": "TEKITO Mix (live)",
}
GOOD = {"exact", "A"}
HIDDEN: set[str] = set()
OWN_PAGE_ONLY: dict[str, str] = {}
# Each mode of an input method is its own row (TEKITO, TEKITO Mix, TEKITO Auto).
OVERVIEW_AS: dict[str, str] = {}
# Each test is compared among the input methods that can do it: Japanese
# among all that type Japanese (TEKITO in its Japanese mode); Japanese with
# English words among those that type the words in English without switching;
# English sentences among those that type them as they are. A mode of TEKITO
# outside these (TEKITO Mix on Japanese, TEKITO Auto) is on its own page only.
JAPANESE = ["TEKITO", "Microsoft IME", "Google 日本語入力", "Copilot Keyboard", "Mozc", "Mozkey", "Beki IME", "shunti IME", "Meltype", "Sweet IME"]
# Mozkey, as installed, puts only the words in its English spelling dictionary
# in English: its mixed results are on its own page only.
MIXED = ["TEKITO Mix", "Meltype", "Sweet IME", "shunti IME"]
ENGLISH = ["TEKITO Mix", "Meltype"]
live = lambda names: [n + " (live)" for n in names]
MODE_GROUPS = [  # (view, family, test, members, reference)
    ("normal", "jp", "ja", JAPANESE, []),
    ("normal", "mm", "mix", MIXED, []), ("normal", "mm", "mixrun", MIXED, []),
    ("normal", "en", "en", ENGLISH, []),
    ("live", "jp", "ja", live(JAPANESE), []),
    ("live", "mm", "mix", live(MIXED), []), ("live", "mm", "mixrun", live(MIXED), []),
    ("live", "en", "en", live(ENGLISH), []),
]
OVERVIEW_ORDER = ["tekito", "tekitomix", "tekitoauto"]


def windows_name(text: str) -> str:
    """Windows 11 reports itself as "Windows 10"; its builds start at 22000."""
    m = re.search(r"build (\d+)", text)
    return text.replace("Windows 10", "Windows 11") if m and int(m.group(1)) >= 22000 else text


def slug(name: str) -> str:
    """A file name for an input method: its key, as in NAMES."""
    inv = {}
    for k, v in NAMES.items():
        inv.setdefault(v, k)
    return inv.get(name, "".join(c for c in name.lower() if c.isalnum()))


def wilson(k: int, n: int) -> tuple[float, float]:
    if not n:
        return 0.0, 0.0
    z, p = 1.96, k / n
    mid = (p + z * z / (2 * n)) / (1 + z * z / n)
    half = z * math.sqrt(p * (1 - p) / n + z * z / (4 * n * n)) / (1 + z * z / n)
    return max(0.0, 100 * (mid - half)), min(100.0, 100 * (mid + half))


def row_name(system: str) -> str:
    """The row an output belongs to: its mode's name, and the time to Enter where
    it was longer than usual ("Mozkey @1.50 (live)", from "real.mozkeylive+1050").
    The app writes the mode after a hyphen (mozkey-live)."""
    s, _, wait = system.removeprefix("real.").partition("+")
    base, _, mode = s.partition("-")
    if mode in ("live", "mixlive") and base + "live" in NAMES:
        base += "live"
    base = OVERVIEW_AS.get(base, base)
    name = NAMES.get(base, base)
    if not wait:
        return name
    stem = name.removesuffix(" (live)")
    return f"{stem} @{(450 + int(wait)) / 1000:.2f}{name[len(stem):]}"


def batch_name(system: str) -> str:
    """The app's name for a mode ("real.tekito-mix") as realime.ps1 has it ("real.tekitomix")."""
    base, sep, mode = system.removeprefix("real.").partition("-")
    if not sep:
        return system
    tries = {"live": ["live"], "mix": ["mix"], "mixlive": ["mixlive", "live"], "en": ["mixen", "en"],
             "enlive": ["mixlive", "live"], "auto": ["auto"], "direct": ["direct"]}.get(mode, [])
    found = next((base + x for x in tries if base + x in NAMES), None)
    if not found and mode in ("live", "mixlive", "enlive"):
        found = base + "-live"
    return "real." + (found or base)


def no_wait(name: str) -> str:
    return re.sub(r" @[\d.]+", "", name)


def wait_of(name: str) -> str:
    m = re.search(r" @([\d.]+)", name)
    return m.group(1) if m else ""


def display(system: str) -> str:
    if "+" in system:
        return row_name(system)
    name = system.removeprefix("real.")
    base, _, mode = name.partition("-")
    return NAMES.get(base, base) + (f" ({mode})" if mode else "")


def find_browser() -> str:
    """A Chrome or Edge to print the page: CHROME, or the usual install paths."""
    candidates = [os.environ.get("CHROME", ""), "google-chrome", "google-chrome-stable", "chromium", "chromium-browser",
                  r"C:\Program Files\Google\Chrome\Application\chrome.exe",
                  r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"]
    for c in candidates:
        if c and (shutil.which(c) or Path(c).exists()):
            return shutil.which(c) or c
    sys.exit("no Chrome or Edge found for --pdf (set CHROME)")


CURRENT = "c3_"
# Product versions the bundle did not record (the DLL carries none, or its own
# file version), from the install records at the time: (bundle, input method).
ADDED_VERSIONS = {
    ("20261212-081920-real", "tekito"): "1.2.0", ("20261212-081920-real", "meltype"): "1.8.0",
    ("20261212-235405-real", "tekito"): "1.2.0",
}
# Install-record versions that differ from the version the project releases under.
RELEASE_VERSIONS = {("mozkey", "101.3.0"): "1.3.0", ("mozkey", "101.4.0"): "1.4.0"}
# Who measured a bundle, where the commit that added it does not say or is not
# to be shown: bundle, and the GitHub account ("" to show none).
CONTRIBUTED: dict[str, str] = {}
MAINTAINERS = {"Canta360"}
# What the page says about each input method that no bundle records. "checked":
# the versions it was checked for; a new version has to be added there by hand.
IMES = json.loads((Path(__file__).parent / "imes.json").read_text(encoding="utf-8"))
C3_ORDER = ["jaA", "jaB", "jaC", "jaslip", "jactx", "postsja", "postsjaslip", "ajimee", "mozc", "mixA", "mixB", "mixC", "mixslip", "postsmix", "postsmixslip",
            "mixArun", "mixBrun", "mixCrun", "mixsliprun", "postsmixrun", "postsmixsliprun",
            "mixA2", "mixB2", "mixC2", "mixslip2", "postsmix2", "postsmixslip2", "en", "enslip", "postsen", "postsenslip"]


def contributors() -> dict[str, str | None]:
    """Bundle to the GitHub account that added it, "" for a maintainer, None if the commit does not say."""
    git = lambda *a: subprocess.run(["git", *a], cwd=ROOT, capture_output=True, text=True, encoding="utf-8").stdout
    out: dict[str, str | None] = {}
    if git("rev-parse", "--is-shallow-repository").strip() == "false":
        who = None
        for line in git("log", "--diff-filter=A", "--name-only", "--format=@%ae", "--", "results/*/meta.json").splitlines():
            if line.startswith("@"):
                m = re.fullmatch(r"@(?:\d+\+)?([^@]+)@users\.noreply\.github\.com", line)
                who = ("" if m[1] in MAINTAINERS else m[1]) if m else None
            elif line:
                out[line.split("/")[1]] = who
    return out | CONTRIBUTED


# The PC of a bundle whose meta.json has none (before ImeBench v0.6.1), from its
# pull request; "maintainers" for ours. "ai": where the input method's AI ran
# ("cpu" or "gpu"), which the app cannot tell: added here for any bundle.
PCS = json.loads((Path(__file__).parent / "pcs.json").read_text(encoding="utf-8"))


def pc_of(bundle: str, meta: dict, by: str | None) -> dict | None:
    """The PC a bundle was measured on, in short names, or None if nobody said."""
    pc = (meta.get("pc") or {}) | PCS.get(bundle, {})
    # Ours were all measured on one PC until then; a later one has to say.
    if "cpu" not in pc and by == "" and bundle < "20261229":
        pc = PCS["maintainers"] | pc
    if "cpu" not in pc:
        return None
    short = lambda s: re.sub(r"^\d+th Gen |\((R|TM)\)|\b(Intel|AMD|NVIDIA) (?=Core|Ryzen|EPYC|Radeon|GeForce)| \d+-Core Processor$| CPU @.*$| GPU$", "", re.sub(r"\((R|TM)\)", "", s)).strip()
    gpus = [short(g) for g in pc.get("gpu", [])]
    # The graphics inside the CPU only where there is no other.
    own = [g for g in gpus if not re.fullmatch(r"(Intel (UHD |Iris Xe |Arc )?Graphics.*|(AMD )?Radeon\s*(Graphics|\d+M)?)", g)]
    return {"cpu": short(pc["cpu"]), "gpu": own or gpus, "gb": pc.get("memory_gb"), "ai": pc.get("ai", ""), "battery": pc.get("power") == "battery"}


def gaps(data: dict, custom: list[dict]) -> list[str]:
    """What has to be filled in by hand before the page is right."""
    out = set()
    readmes = {f: (ROOT / f).read_text(encoding="utf-8").splitlines() for f in ("README.md", "README_JP.md")}
    shown = [d for e in data["sets"].values() for d in e["systems"]] + [d for v in data.get("extra", {}).values() for d in v]
    for d in shown + custom:
        name, bundle, version = base_ime(d["name"]), d["bundle"], d["version"]
        sender = d.get("sender", d["by"])   # a custom run's "by" is the name its sender asked for
        if name not in IMES:
            out.add(f"{name}: not in tools/imes.json (and its display name in NAMES, site.py)")
        elif version not in IMES[name]["checked"]:
            out.add(f"{name} {version or '(no version recorded)'}: check its engine, AI model and note, then add the version to \"checked\" in tools/imes.json")
        if not re.search(r"\d", version):
            out.add(f"{bundle}: no version of {name}; add it to ADDED_VERSIONS, site.py")
        if d["learning"] != "off":
            out.add(f"{bundle}: learning is {d['learning'] or 'not recorded'}; the page says it is off")
        if d.get("pending"):
            out.add(f"{bundle}: outputs of {name} not judged yet (labels.tsv)")
        if sender is None:
            out.add(f"{bundle}: the commit does not say who measured it; add it to CONTRIBUTED, site.py")
        if not d["pc"]:
            out.add(f"{bundle}: the PC is not known; add it to tools/pcs.json from the pull request")
        entry = f"[{sender}](https://github.com/{sender})"
        for f, lines in readmes.items():
            if sender and not any(entry in l and f"{name} {version}" in l for l in lines):
                out.add(f"{f}: add {entry} with {name} {version}")
    # The text on the results' limits, as a page and as files to copy.
    limits = [(ROOT / f).read_text(encoding="utf-8") for f in ("LIMITS_JP.md", "LIMITS.md")]
    for key, *text in re.findall(r'\b(note\w+): \["(.*?)",\s*"(.*?)"\]', (Path(__file__).parent / "site_template.html").read_text(encoding="utf-8")):
        if any(x not in l for x, l in zip(text, limits)):
            out.add(f"LIMITS.md, LIMITS_JP.md: not the page's text ({key})")
    for r in data["overview"]["rows"]:
        if r["name"] == base_ime(r["name"]) and r["name"] not in JAPANESE:
            out.add(f"{r['name']}: in no comparison; add it to JAPANESE, site.py")
    return sorted(out)


def test_sets(data: dict, test: str) -> list[str]:
    """The sets of one kind of test, in page order."""
    kinds = {"ja": ("ajimee", "ja", "jatypo", "postsja"), "mix": ("mixB", "mixC", "postsmixB", "postsmixC"),
             "mixrun": ("mixB", "mixC", "postsmixB", "postsmixC"), "en": ("en", "enclean", "postsen", "postsentypo")}[test]
    names = [n for n in data["overview"]["sets"] if data["sets"][n]["kind"] in kinds]
    if test == "mix":
        names = [n for n in names if not n.endswith("run")]
    if test == "mixrun":
        names = [n for n in names if n.endswith("run")]
    return names


def rank_groups(data: dict, rows: dict) -> list[dict]:
    """Per view (normal, live), mode kind and test: the members measured on
    every set ranked by the rows right over those sets pooled, "tie" when
    McNemar finds no difference from the first; reference rows unranked."""
    out = []
    for view, mode, test, members, ref in MODE_GROUPS:
        names = test_sets(data, test)
        if not names:
            continue
        ranked = pooled(data, [rows[m] for m in members if m in rows], names)
        if len(ranked) < 2:
            continue
        refs = pooled(data, [rows[m] for m in ref if m in rows], names)
        top = ranked[0]
        for e in ranked:
            common = [x for x in e["verdicts"] if x in top["verdicts"]]
            a = sum(1 for x in common if top["verdicts"][x] in GOOD and e["verdicts"][x] not in GOOD)
            b = sum(1 for x in common if e["verdicts"][x] in GOOD and top["verdicts"][x] not in GOOD)
            e["p"] = 1.0 if e is top else bench.mcnemar(a, b)
            e["tie"] = e["p"] >= 0.05
        for e in ranked + refs:
            e.pop("verdicts")
            longer = pooled(data, [w for w in data["overview"]["waited"] if no_wait(w["name"]) == e["name"]], names)
            if longer:
                e["longer"] = {"sec": wait_of(longer[0]["name"]), "fair": longer[0]["fair"]}
        out.append({"view": view, "mode": mode, "test": test, "sets": names, "systems": ranked, "ref": refs})
    return out


def pooled(data: dict, members: list[dict], names: list[str]) -> list[dict]:
    """Rows right over the sets pooled, for the members measured on all of them."""
    entries = []
    for r in members:
        if not all(n in r["values"] for n in names):
            continue
        verdicts = {}
        for n in names:
            sysd = next(x for x in data["sets"][n]["systems"] if x["system"] == r["systems"][n])
            verdicts.update({f"{n}|{k}": v for k, v in sysd["verdict"].items()})
        k = sum(1 for v in verdicts.values() if v in GOOD)
        lo, hi = wilson(k, len(verdicts))
        entries.append({"name": r["name"], "k": k, "n": len(verdicts), "fair": 100 * k / len(verdicts), "lo": lo, "hi": hi,
                        "exact": 100 * sum(1 for v in verdicts.values() if v == "exact") / len(verdicts),
                        "lenient": 100 * sum(1 for v in verdicts.values() if v in GOOD or v == "B") / len(verdicts),
                        "verdicts": verdicts})
    return sorted(entries, key=lambda e: -e["fair"])


def rank_custom(data: dict, runs: list[dict]) -> list[dict]:
    """The custom settings page: per test, the runs that have every set of it,
    standard and live together, ranked as rank_groups does; "base" is the same
    mode with its default settings."""
    out = []
    for test in ("ja", "mix", "mixrun", "en"):
        names = test_sets(data, test)
        entries = []
        for r in runs:
            if not names or not all(n in r["verdicts"] for n in names):
                continue
            v = {f"{n}|{k}": x for n in names for k, x in r["verdicts"][n].items()}
            k = sum(1 for x in v.values() if x in GOOD)
            row = next((o for o in data["overview"]["rows"] if o["name"] == r["name"]), None)
            base = pooled(data, [row], names) if row else []
            entries.append({**{f: r[f] for f in ("id", "name", "version", "date", "changed", "wait", "by")},
                            "fair": 100 * k / len(v), "base": base[0]["fair"] if base else None, "v": v})
        entries.sort(key=lambda e: -e["fair"])
        for e in entries:
            top = entries[0]["v"]
            a = sum(1 for x in e["v"] if top[x] in GOOD and e["v"][x] not in GOOD)
            b = sum(1 for x in e["v"] if e["v"][x] in GOOD and top[x] not in GOOD)
            e["tie"] = e is not entries[0] and bench.mcnemar(a, b) >= 0.05
        if entries:
            out.append({"test": test, "entries": [{f: x for f, x in e.items() if f != "v"} for e in entries]})
    return out


def base_ime(name: str) -> str:
    """The input method a row belongs to: TEKITO for TEKITO Mix and TEKITO (live)."""
    return re.sub(r" (Mix|Auto|Direct)$", "", no_wait(name).removesuffix(" (live)"))


def write_pdfs(out: Path, data: dict) -> None:
    browser = find_browser()
    # Three kinds: a one-page summary, the full report, and one page per input method.
    jobs = [("report-summary", "summary"), ("report-full", "full")]
    jobs += [(f"report.{slug(n)}", "ime&ime=" + slug(n)) for n in sorted({base_ime(r["name"]) for r in data["overview"]["rows"]})]
    for lang in ("ja", "en"):
        for stem, mode in jobs:
            pdf = (out / f"{stem}.{lang}.pdf").resolve()
            url = (out / "index.html").resolve().as_uri() + f"?print={mode}&lang={lang}"
            subprocess.run([browser, "--headless=new", "--disable-gpu", "--no-pdf-header-footer",
                            "--run-all-compositor-stages-before-draw", "--virtual-time-budget=20000",
                            f"--print-to-pdf={pdf}", url], check=True, capture_output=True, timeout=180)
            pages = len(re.findall(rb"/Type\s*/Page\b", pdf.read_bytes()))
            print(f"wrote {pdf}: {pages} pages")
            if mode == "summary" and pages > 2:
                sys.exit(f"{pdf.name}: {pages} pages; the summary is two")


def main() -> int:
    ap = argparse.ArgumentParser()
    ap.add_argument("--out", default=str(ROOT / "site"))
    ap.add_argument("--pdf", action="store_true", help="also write report.ja.pdf and report.en.pdf (A4) with a headless Chrome or Edge")
    ap.add_argument("--strict", action="store_true", help="fail when something the page says by hand is missing or out of date")
    args = ap.parse_args()
    sets = bench.load_sets("dev")
    labels = bench.load_labels("dev")
    data = {"sets": {}, "commitments": [], "generated": datetime.date.today().isoformat()}
    custom: dict[tuple[str, str], dict] = {}
    measured_by = contributors()
    # A bundle still being measured has no meta.json yet.
    for bundle in sorted(p for p in (ROOT / "results").iterdir() if (p / "meta.json").is_file()):
        meta = json.loads((bundle / "meta.json").read_text(encoding="utf-8"))
        verified = "maintainer" in meta.get("measured_by", "")
        for (measured, set_name), texts in bench.load_outputs(bundle).items():
            system = batch_name(measured)
            s = sets.get(set_name)
            # Mixed English typed with the mode switched ("...2" sets): not shown.
            if not s or system in HIDDEN or re.search(r"(^|_)(mix|postsmix).*2$", set_name):
                continue
            entry = data["sets"].setdefault(set_name, {"kind": s["kind"], "rows": [], "systems": []})
            if not entry["rows"]:
                entry["rows"] = [{"id": f"{r['source']}:{r['id']}", "meant": r["meant"]} for r in s["rows"]]
            if s["kind"] in bench.ENGLISH_KINDS:
                # English: right is the sentence exactly as meant.
                en, per = bench.score_english(s["rows"], texts)
                sc = {"n": en["n"], "exact": en["exact"], "fair": en["exact"], "lenient": en["exact"], "pending": 0,
                      "cer": 0.0}
            else:
                sc, per = bench.score_sentences(s["rows"], texts, labels)
            lo, hi = wilson(sc["fair"], sc["n"])
            ime_key = system.removeprefix("real.").partition("-")[0]
            imes = meta.get("imes", {})
            # A mode of one input method (tekitolive) may be recorded under its name (tekito).
            info = imes.get(ime_key) or next((v for k, v in imes.items() if ime_key.startswith(k)), "")
            row_out = {f"{r['source']}:{r['id']}": texts.get((r["source"], r["id"]), "") for r in s["rows"]}
            sysd = {
                "system": system, "name": display(system), "bundle": bundle.name, "verified": verified, "by": measured_by.get(bundle.name, ""),
                "pc": pc_of(bundle.name, meta, measured_by.get(bundle.name, "")),
                "harness": meta.get("harness", ""),
                "date": meta.get("date", ""), "learning": meta.get("learning", ""), "windows": windows_name(meta.get("windows", "")),
                "version": info if isinstance(info, str) else (info.get("product_version") or f"{info.get('product', '')} {info.get('version', '')}".strip()),
                "n": sc["n"], "exact": 100 * sc["exact"] / sc["n"], "fair": 100 * sc["fair"] / sc["n"],
                "lenient": 100 * sc["lenient"] / sc["n"], "cer": sc["cer"], "lo": lo, "hi": hi, "pending": sc["pending"],
                "verdict": per, "out": row_out,
            }
            added = next((v for (b, k), v in ADDED_VERSIONS.items() if b == bundle.name and ime_key.startswith(k)), None)
            if added:
                sysd["version"], sysd["versionAdded"] = added, True
            released = next((v for (k, i), v in RELEASE_VERSIONS.items() if ime_key.startswith(k) and sysd["version"] == i), None)
            if released:
                sysd["version"] = released
            if s["kind"] == "ajimee":
                aj = bench.score_ajimee(s["rows"], texts)
                sysd["acc1"] = 100 * aj["acc1"] / sc["n"]
                sysd["mincer"] = aj["mincer"]
            # Settings changed: on the custom settings page and the input method's own.
            # Only a longer wait before Enter: shown inside the input method's own row.
            # The app commits nothing in its English and Direct modes: no wait there.
            changed, wait = meta.get("changed", ""), int(meta.get("commit_wait_ms") or 0)
            if measured.endswith(("-auto", "-direct")):
                wait = 0
            if wait and not changed:
                sysd["system"] = f"{system}+{wait}"
                sysd["name"] = display(sysd["system"])
            if changed:
                run = custom.setdefault((bundle.name, system), {"id": f"{bundle.name}|{system}", "name": sysd["name"], "version": sysd["version"], "date": sysd["date"],
                                                                "changed": [c.strip() for c in re.split("[;\uff1b]", changed) if c.strip()], "wait": wait, "by": meta.get("by", ""), "verdicts": {},
                                                                "bundle": bundle.name, "learning": sysd["learning"], "sender": sysd["by"], "pc": sysd["pc"]})
                run["verdicts"][set_name] = per
                continue
            if system in OWN_PAGE_ONLY:
                sysd["set"] = set_name
                data.setdefault("extra", {}).setdefault(NAMES[OWN_PAGE_ONLY[system]], []).append(sysd)
                continue
            entry["systems"].append(sysd)
    # Cycle 3 on the main page, each input method's newest measurement of a
    # set; cycles 1 and 2 (older sets, and older bundles of the shared sets)
    # and earlier measurements on old.html. A measurement taken again on the
    # same harness (a mistake in the first one) is not shown at all.
    data["sets"] = {n: e for n, e in data["sets"].items() if e["systems"]}
    c3_bundles = [d["bundle"] for n, e in data["sets"].items() if n.startswith(CURRENT) for d in e["systems"]]
    start = min(c3_bundles) if c3_bundles else "~"
    old = {"sets": {}, "commitments": [], "generated": data["generated"], "old": True}
    for n, e in list(data["sets"].items()):
        newest = {}
        for d in e["systems"]:
            if d["system"] not in newest or d["bundle"] > newest[d["system"]]["bundle"]:
                newest[d["system"]] = d
        e["systems"] = [d for d in e["systems"]
                        if d is newest[d["system"]] or d["harness"] != newest[d["system"]]["harness"]]
        keep = [d for d in e["systems"] if d is newest[d["system"]]
                and (n.startswith(CURRENT) or (n in ("ajimee", "mozc") and d["bundle"] >= start))]
        rest = [d for d in e["systems"] if d not in keep]
        if rest:
            old["sets"][n] = dict(e, systems=rest)
        if keep:
            e["systems"] = keep
        else:
            del data["sets"][n]
    for f in sorted((ROOT / "heldout").glob("*_commitments.txt")):
        # Hashes of cycles 1 and 2 go with their results on old.html.
        page = data if f.stem.startswith("c3") or f.stem[:2] > "c3" else old
        page["commitments"].append({"cycle": f.stem.split("_")[0],
                                    "lines": [l for l in f.read_text(encoding="utf-8").splitlines() if l and not l.startswith("#")]})
    out = Path(args.out)
    out.mkdir(parents=True, exist_ok=True)
    finish(data)
    missing = gaps(data, list(custom.values()))
    data["custom"] = rank_custom(data, list(custom.values()))
    write_page(out / "index.html", data)
    if old["sets"]:
        finish(old)
        write_page(out / "old.html", old, "site_template_old.html")
    shutil.copyfile(ROOT / "assets" / "logotext.svg", out / "logotext.svg")
    shutil.copyfile(ROOT / "assets" / "icon.png", out / "icon.png")
    for name in ("capitata.svg", "capitata-dark.png"):
        shutil.copyfile(ROOT / "assets" / name, out / name)
    print(f"wrote {out / 'index.html'}: {len(data['sets'])} sets; old.html: {len(old['sets'])} sets")
    for g in missing:
        print(f"to fill in: {g}")
    if missing and args.strict:
        return 1
    if args.pdf:
        write_pdfs(out, data)
    return 0


def write_page(path: Path, data: dict, template: str = "site_template.html") -> None:
    page = (Path(__file__).parent / template).read_text(encoding="utf-8")
    data["slugs"] = {n: slug(n) for n in {base_ime(r["name"]) for r in data["overview"]["rows"]}}
    payload = json.dumps(data, ensure_ascii=False).replace("</", "<\\/")
    guides = [(ROOT / f).read_text(encoding="utf-8").strip() for f in ("AI_GUIDE_JP.md", "AI_GUIDE.md")]
    page = page.replace("/*AI_GUIDE*/[]", json.dumps(guides, ensure_ascii=False).replace("</", "<\\/"))
    page = page.replace("/*IMES*/{}", json.dumps(IMES, ensure_ascii=False).replace("</", "<\\/"))
    path.write_text(page.replace("/*DATA*/null", payload), encoding="utf-8", newline="\n")


def finish(data: dict) -> None:
    """Pairwise tests, the overview and the ranks for one page's sets."""
    # McNemar for every pair on the same set.
    for entry in data["sets"].values():
        systems = entry["systems"]
        entry["systems"].sort(key=lambda d: -d["fair"])
        pairs = {}
        for a in systems:
            for b in systems:
                if a is b:
                    continue
                common = [r for r in a["verdict"] if r in b["verdict"]]
                x = sum(1 for r in common if a["verdict"][r] in GOOD and b["verdict"][r] not in GOOD)
                y = sum(1 for r in common if b["verdict"][r] in GOOD and a["verdict"][r] not in GOOD)
                pairs[f"{a['system']}|{b['system']}"] = {"a": x, "b": y, "p": bench.mcnemar(x, y)}
        entry["pairs"] = pairs
    # Overview: each input method's main score on every set, side by side.
    order = {"ajimee": 0, "ja": 1, "jatypo": 2, "postsja": 3, "mixB": 4, "mixC": 5, "postsmixB": 6, "postsmixC": 7,
             "en": 8, "enclean": 9, "postsen": 10, "postsentypo": 11}
    names = sorted(data["sets"], key=lambda n: (order.get(data["sets"][n]["kind"], 99), n))
    # The current sets (cycle 3) once anything is measured on them; the older
    # sets stay on the page below as they were.
    current = [n for n in names if n.startswith(CURRENT) or n in ("ajimee", "mozc")] if any(n.startswith(CURRENT) for n in names) else []
    if current:
        names = sorted(current, key=lambda n: C3_ORDER.index(n.removeprefix(CURRENT)) if n.removeprefix(CURRENT) in C3_ORDER else 99)
    data["current"] = CURRENT if any(n.startswith(CURRENT) for n in current) else ""
    rows = {}
    for set_name in names:
        for sysd in data["sets"][set_name]["systems"]:
            base = sysd["system"].removeprefix("real.").partition("-")[0]
            # One input method in its modes is one row (TEKITO in Japanese, Mix and Auto);
            # for a set measured in several modes the first mode listed wins.
            label = row_name(sysd["system"])
            rank = OVERVIEW_ORDER.index(base) if base in OVERVIEW_ORDER else 99
            row = rows.setdefault(label, {"name": label, "values": {}, "bundles": {}, "systems": {}, "rank": {}})
            if rank < row["rank"].get(set_name, 100) or (rank == row["rank"].get(set_name) and sysd["bundle"] >= row["bundles"].get(set_name, "")):
                row["rank"][set_name] = rank
                row["values"][set_name] = sysd["fair"]
                row["bundles"][set_name] = sysd["bundle"]
                row["systems"][set_name] = sysd["system"]
    for r in rows.values():
        r.pop("rank", None)
    # One input method, one row: a result with a longer time to Enter goes inside
    # the row of the usual one, the newest if there are several.
    waited = {}
    for name in sorted((n for n in rows if wait_of(n)), key=lambda n: max(rows[n]["bundles"].values())):
        r = rows.pop(name)
        if no_wait(name) in rows:
            waited[no_wait(name)] = {"name": name, "sec": wait_of(name), "values": r["values"], "systems": r["systems"]}
        else:
            print(f"not shown: {name} has no result with the usual time to Enter")
    data["overview"] = {"sets": names, "rows": sorted(rows.values(), key=lambda r: r["name"]), "waited": list(waited.values())}
    data["groups"] = rank_groups(data, rows)


if __name__ == "__main__":
    raise SystemExit(main())
