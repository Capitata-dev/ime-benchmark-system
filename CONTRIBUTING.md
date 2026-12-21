# Contributing

<p><b>English</b> | <a href="CONTRIBUTING_JP.md">日本語</a></p>

## Sharing a result

Measure with `runner\realime.ps1`, the same as the maintainers. To leave it
to an AI assistant that can run commands, give it the text for AI assistants
under [Help us measure](https://capitata-dev.github.io/ime-benchmark-system/#join) on the results page.

1. Download `ImeBench.exe` from Releases (or build it, see the README) into `runner\`.
2. Find the input method's line:

   ```powershell
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -List
   ```

3. Measure. For `-Tests`, choose from Japanese `ja`, English words inside
   Japanese `mix` (only input methods that type them in English without
   switching) and English sentences `en` (only input methods that type them as
   they are). For live conversion results, turn it on in the input method and
   add `-Live`. It takes a few hours; touching the mouse or keys pauses it.

   ```powershell
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -Tip "<line from -List>" -Name <lowercase letters and digits> -Tests ja -Learning off
   ```

4. Check the result:

   ```powershell
   python tools\bench.py check results\<your run>
   python tools\bench.py score results\<your run>
   ```

5. Open a pull request that adds the run folder under `results/` as it is;
   dragging it onto the [upload page](https://github.com/Capitata-dev/ime-benchmark-system/upload/main/results) is enough.
   In the description, give the input method and version, the learning
   setting, whether live conversion was on and any changed settings. Do not
   edit the files in the folder.
6. A check runs on the pull request. If it fails, the message says which row
   or field is wrong.
7. Outputs nobody has judged yet are judged by the maintainers, which can
   take a few days. Your result then appears on the results page.

Results for input methods not yet on the page, and for newer versions than
those shown, are especially welcome.

### Conditions for publishing

- **Learning:** off.
- **Input method settings:** defaults. Note any changed setting in the pull request.
- **Live conversion:** off for standard input; on for the live conversion results.
- **Tests:** every test the input method can take.
- **One run:** one input method, one Windows build and one learning setting.
- **Publishing:** where there are several results for the same version of an input method, the maintainers choose which to show.

### What is published, and the license

- A run folder records the date, the Windows version, the input method's name, version and DLL location, the learning setting and each sentence's output. No user name is recorded. The name given to the result (`-Name`) and the folder name are published.
- Results you send are published under CC BY 4.0.

## Proposing a change

- **A wrong judgement:** open an issue with the line of `labels.tsv`.
- **New sentences or a new test:** open an issue first; held-out sets are
  written by the maintainers, so new public sentences become a later public set.
- **How scores are computed:** open an issue with the reason. Changes are made
  in public and noted in the README.

## Code

Pull requests to `runner/` and `tools/` are welcome. Keep the scoring
compatible with published results, or say why it changes.
