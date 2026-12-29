<p align="center">
  <img src="assets/logotext.svg" alt="IME精度測定 IME Benchmark system" width="560">
</p>

<p align="center">
  An open benchmark for Japanese input methods on Windows.<br>
  Japanese, English, and Japanese with English words, typed the same way into every input method.<br>
  Every output and every judgement is published.
</p>

<p align="center">
  <a href="https://capitata-dev.github.io/ime-benchmark-system/"><img src="assets/results-banner.en.svg" alt="View the results" width="560"></a>
</p>

<p align="center">
  <a href="README_JP.md">日本語</a> ·
  <a href="#measuring">Measuring</a> ·
  <a href="#results-page">Results page</a> ·
  <a href="#sharing-results">Sharing results</a> ·
  <a href="#principles">Principles</a> ·
  <a href="https://capitata.dev">capitata.dev</a>
</p>

A small Windows app (`runner/ImeBench.exe`) types each sentence's romaji into
its own text box, commits as the mode needs (Space then Enter, or Enter), and
records the text. It reads only which input method is in use, so any TSF
input method can be measured.

Tests are split into three kinds, each compared among the input methods
that can type it; kinds are not added together. Results with live conversion
on are shown apart from standard input, committed about 0.45 s after the last
key (the same for every input method).

Ranks are for results with default settings. A result with a longer time to
commit is added to the row of the standard one with its time, not ranked. Results with
changed settings are apart, under Custom settings.

- **Japanese**: romaji typed without separators.
- **Japanese with English words**: spaces around the words (-SP) or run together (-RUN). Only input methods that type the words in English without switching.
- **English sentences**: English typed as it is.

## Sets

The current sets are cycle 3 (`sets/c3_*.tsv`). Every slip set has at most
one slip per sentence.

| test | what | size |
|---|---|---|
| JA-A / JA-B / JA-C | Japanese with little / some / much ambiguity (names, terms, numbers) | 300 / 298 / 298 |
| JA-SLIP | sentences from JA-A to C with one slip | 300 |
| JA-CTX | Japanese only the sentence before decides; that sentence is put in the box first (reaches the input method from runner v0.4.0) | 200 |
| POST-JA / POST-JA-SLIP | tweet-like posts (right / up to one slip a sentence) | 100 posts (203 sentences) each |
| MIX-A / MIX-B / MIX-C (-SP / -RUN) | with English, little / some / much ambiguity (product names, abbreviations) | 148 / 147 / 150 |
| MIX-SLIP (-SP / -RUN) | with English and one slip (half in the Japanese, half in an English word) | 296 |
| POST-MIX / POST-MIX-SLIP (-SP / -RUN) | posts with English (right / with slips) | 99 posts (198 sentences) each |
| EN / EN-SLIP | English (right / one slip) | 300 each |
| POST-EN / POST-EN-SLIP | posts in English (right / one slip) | 100 posts each |
| AJIMEE | AJIMEE-Bench, all items, exactly as published (romaji keys added) | 200 |
| MOZC | Mozc evaluation rows with one expected conversion | 296 |

- The sets with English come spaced (-SP, `c3_mix*.tsv`) and run together (-RUN, `c3_mix*run.tsv`). Sets for switching the mode at "|" (`c3_mix*2.tsv`) exist but are not on the results page.
- Sizes are the rows scored: rows with the very same keys count once. Posts are typed and scored sentence by sentence.
- Each row's ambiguity and use (chat, work, names, numbers, tech, daily) is in `sets/c3_meta.tsv`.
- AJIMEE comes from azooKey/AJIMEE-Bench (CC BY-SA 3.0), MOZC from google/mozc (BSD-3-Clause); the rest was written for this benchmark.

The sentences were written fresh by Claude Sonnet 5.5 (JA-CTX by Claude Opus
5.5), not taken from any corpus; every kana reading was proofread by Claude
Opus 5.5 and checked by script against the romaji keys. The instructions and
the written sources are in `sources/c3/`.

**Earlier sets**: the sets before cycle 3 (JA, JA-SLIP, MIX-SP, MIX-RUN and
so on, with two slips) and the results measured on them stay as they are. The
held-out cycles c1 and c2 are published in `heldout/c1/` and `heldout/c2/`,
matching `heldout/c1_commitments.txt` and `heldout/c2_commitments.txt`.

## Judging

An output that differs from the meant text is not always wrong (後で/あとで,
or a homophone that fits). A language model judges each one as a whole
sentence, seeing only the meant text and the output, with no input method
names (`JUDGE.md`):

- **A**: same words, other notation (kanji/kana, okurigana, width, case)
- **B**: other words that still read naturally (read on its own unless the set gives context)
- **C**: an error a reader would notice (including a wrong proper noun or number)

How a number is written (kanji or digits, thousands separators) is evened out before judging: 三月十五日 and 3月15日 are an exact match.

Each (meant text, output) pair is judged once and published in `labels.tsv`.
Claude Opus 5.5 and Claude Sonnet 5.5 agreed on 98.5% of 200 outputs (Cohen's
kappa 0.94); Sonnet does routine judging.

## Metrics

- **Sentences**: exact %, **fair %** (exact + A), +B %, CER, with 95% Wilson intervals.
- **AJIMEE**: AJIMEE-Bench's own acc@1 and MinCER.
- **Posts**: posts right, **places to fix per post**, CER.
- **English**: sentences right, slips fixed, correct words broken.
- **Comparisons**: exact McNemar test on the same rows; p ≥ 0.05 counts as no difference.

## Measuring

1. Download `ImeBench.exe` from Releases into `runner\\`, or build it once (the compiler ships with Windows):

   ```powershell
   & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -target:winexe -win32icon:runner\icon\app.ico -r:System.Drawing.dll -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsFormsIntegration.dll" -r:System.Xaml.dll -out:runner\ImeBench.exe runner\ImeBench.cs runner\ImeBenchApp.cs
   ```

2. Run `runner\ImeBench.exe`, click its text box, and switch to the input
   method and mode to measure as usual (Win+Space and so on).
3. Choose the test, the mode, whether learning is on and whether the input
   method's settings are its defaults, then press **Start**. **Measure all**
   runs every test. If settings are changed, enter them under "Changed
   settings" (the result goes to Custom settings). "Time to commit" can be made
   longer (0.45 s is standard). If the first three rows stay romaji, it stops
   and tells you.

While it runs, it shows the rows and time left. Touching the mouse or keys
pauses it; it goes on 5 s after they stop, typing the row it was on again. If
another input method gets switched on, it waits until you switch back.

The window is in Japanese or English. Results go to
`results/<date-time>-<name>-<mode>/`:

- `out/`: the outputs
- `meta.json`: Windows build, the PC (CPU, GPU, memory, power), the input method's DLL and version, mode,
  learning, changed settings, time to commit, the set's SHA-256, the app's hash
- `times/`: when each row was typed
- `manifest.sha256`: the hash of every file

Then:

```powershell
python tools\bench.py check results\<run>
python tools\bench.py score results\<run>
```

`runner\realime.ps1` measures several tests in one go from a command line;
see [CONTRIBUTING.md](CONTRIBUTING.md).

## Results page

`tools/site.py` builds the [results page](https://capitata-dev.github.io/ime-benchmark-system/) (GitHub Pages, Japanese and
English) on every push:

- results for standard input and for live conversion, each on its own page:
  accuracy per kind of mode and group, with 95% intervals and whether each is
  different from the first
- a page per input method: where it was measured and its rank, accuracy per
  test against the others, sentences only it got wrong
- a page per test: accuracy, every sentence's outputs, the McNemar test
- the method and conditions (versions, conversion engines, dates), and
  further analysis

`--pdf` also writes A4 portrait PDFs with Chrome or Edge, each with when and
where the results were measured:

| PDF | what |
|---|---|
| `report-summary.en.pdf` | summary |
| `report-full.en.pdf` | summary and every test in full |
| `report.<input method>.en.pdf` | one input method |

Japanese ones end in `.ja.pdf`.

## Citing results

When you cite a result in an article, a post or a product page, we strongly
recommend, though do not require, either a link to
[what the results do not show](https://capitata-dev.github.io/ime-benchmark-system/#note)
or that text in your own document. A part of it is fine, too. As Markdown:
[LIMITS.md](LIMITS.md) (CC0 1.0).
The accuracy says neither how easy an input method is to use nor which one is
better overall.

We also recommend giving the input method's version and when it was measured:
results differ between versions, PCs and conditions. For example:

```text
Source: IME Benchmark system (input method and version, when measured)
https://capitata-dev.github.io/ime-benchmark-system/
What the results do not show: https://capitata-dev.github.io/ime-benchmark-system/#note
```

## Sharing results

The steps are in [CONTRIBUTING.md](CONTRIBUTING.md).

Add your run folder under `results/` in a pull request, without editing it.
**Share the result** in the app shows the steps and opens GitHub's upload page.
GitHub Actions checks it (every row once, the set's hash, the metadata, a
released build of the app, no file changed after measuring, each row typed in
the time its keys take) and scores it from the raw outputs; scores in a
submission are never used.
Maintainers judge new outputs and add them to `labels.tsv`.

## Contributors of results

Thank you to everyone who has measured and sent results.

- [ulong32](https://github.com/ulong32): Mozkey 1.4.0

## Planned

- The effort to fix a result, as the extra keys it takes.
- Live conversion as shown while typing.

## Principles

IME Benchmark system is made by Capitata, which also makes the TEKITO input
method. A benchmark run by one of the measured parties is easy to doubt, so
this one is built to be checked, not trusted.

- **A measure, not a showcase.** It exists to find out how input methods
  actually do, including where TEKITO does worse and TEKITO's own bugs.
- **No tuning to the test.** TEKITO is developed against its own tests, not
  this benchmark, and this benchmark is run apart from TEKITO's development.
- **Same conditions for every input method.** Every input method, TEKITO
  included, is typed by the same program with the same keys, using released
  builds. Only these runs are compared. Results with changed settings are ranked
  apart, under Custom settings.
- **Everything checkable.** Code, sets, raw outputs and every judgement are
  public. Anyone can re-score every result.
- **Open to others.** Anyone can submit results or propose sets and changes
  through pull requests. Changes to how scores are computed are made in
  public, with the reason.

## License

Code (`runner/`, `tools/`, `.github/`): Apache License 2.0 ([LICENSE](LICENSE)). Data
keeps its own license:

| data | license |
|---|---|
| `sets/ajimee.*` | CC BY-SA 3.0; azooKey/AJIMEE-Bench (commit 401666cd), built on the Japanese Wikipedia Typo Dataset v2; romaji keys added |
| `sets/mozc.tsv` | BSD-3-Clause ([LICENSES/mozc.txt](LICENSES/mozc.txt)); google/mozc `evaluation.tsv` (commit b9c3fcbd); romaji keys added |
| text written for this benchmark (`sets/`, `heldout/`, `sources/`), `results/`, `labels.tsv` | CC BY 4.0 |
| `LIMITS.md`, `LIMITS_JP.md` | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `assets/`, `runner/icon/` (logos, icon) | all rights reserved by Capitata |

The logo lettering uses [851ゴチカクット](https://pm85122.onamae.jp/851Gkktt.html)
(試) and [f.k 機械彫刻](https://font.kim/) (IME精度測定), converted to outlines.

IME Benchmark system is made by [Capitata](https://capitata.dev).

<p align="center">
  <a href="https://capitata.dev">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="assets/capitata-dark.png">
      <img src="assets/capitata-light.png" alt="Capitata" width="160">
    </picture>
  </a>
</p>
