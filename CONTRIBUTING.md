# Contributing

<p><b>English</b> | <a href="CONTRIBUTING_JP.md">日本語</a></p>

## Sharing a result

Measure with `runner\realime.ps1`, the same as the maintainers. To leave it
to an AI assistant that can run commands, give it the
[text for AI assistants](AI_GUIDE.md).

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
- **Input method settings:** defaults for standard results. Results with changed settings are welcome as Custom settings.
- **Live conversion:** off for standard input; on for the live conversion results, committed about 0.45 s after the last key (the same for every input method).
- **A longer time to commit:** for an input method whose conversion changes a moment later, set "Time to commit" in the app or add `-CommitWait <extra milliseconds>`. The result is added to the row of the standard one with its time, not ranked; send the standard result too (not needed with custom settings). The maintainers may leave out very long ones.
- **Custom settings:** any setting may be changed except learning. The results are ranked apart from the standard ones, and the changes are listed on the input method's page. Record them with `-Changed "<what changed>"`, or under "Changed settings" in the app, naming each setting and value as the settings window does, separated with `;`. Add `-By "<name>"`, or fill in "Name to show", to show a name. No standard result is needed. Learning stays off, and putting test sentences in a dictionary or training or tuning on them is not allowed.
- **Tests:** every test the input method can take. With custom settings, one of `ja`, `mix` and `en` is enough (with every test in it).
- **One run:** one input method, one Windows build and one learning setting.
- **Publishing:** where there are several results for the same version of an input method, the maintainers choose which to show.

### What is published, and the license

- A run folder records the date, the Windows version, the PC (CPU, GPU, memory, power), the input method's name, version and DLL location, the learning setting and each sentence's output. No computer or user name is recorded. The names given to the result (`-Name`, `-By`) and the folder name are published. Your GitHub account name is shown on the input method's page and in the README as the one who measured; say so in the pull request if you do not want it.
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
