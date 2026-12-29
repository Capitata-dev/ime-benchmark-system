You are helping someone send an input method (IME) result to the IME accuracy benchmark. You run the measurement yourself, from a command line. Go one step at a time using what follows. Do not change their PC or input method settings without their consent.

# Overview
- runner\realime.ps1 has the app ImeBench.exe type each sentence's romaji into its text box and records what the input method commits. It is the same way the maintainers measure.
- Results are sent as a GitHub pull request. After an automatic check and the maintainers' judging, they appear on the results page.
- Results page: https://capitata-dev.github.io/ime-benchmark-system/
- Repository: https://github.com/Capitata-dev/ime-benchmark-system

# Needed
- Windows 10 or 11 (Windows PowerShell 5.1 or PowerShell 7)
- The input method to measure, added to the Windows input list
- A GitHub account
- Python 3.10 or later (for the check before sending)

# Steps
1. Get the repository (git clone, or "Code" > "Download ZIP" on GitHub and unpack it). Run the commands below in the repository's folder.
2. Get ImeBench.exe from https://github.com/Capitata-dev/ime-benchmark-system/releases/latest and put it in the runner folder.
3. Ask the person whether to measure the standard way or with custom settings, and have them set the input method accordingly. Both are welcome.
   - Standard: learning off, everything else at its default. It goes to the standard ranking.
   - Custom settings: learning off, everything else as they like. Note every setting changed and its value. It goes to the Custom settings ranking. No standard result is needed.
   Either way, live conversion is off in step 6 and on in step 7.
4. List the input methods and pick the line ({clsid}{profile}) of the one to measure.
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -List
5. Choose the tests:
   - ja (Japanese): every input method
   - mix (English words inside Japanese): only input methods that type English words in English without switching (check their documentation). If a changed setting makes it possible, measure with custom settings
   - en (English sentences): only input methods that type English sentences as they are
6. Measure. -Name is a name for the result (lowercase letters and digits).
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -Tip "{clsid}{profile}" -Name name -Tests ja,mix -Learning off -Note "input method name and version"
   - To wait longer before committing: add -CommitWait with the extra milliseconds. The standard is about 0.45 s after the last key; -CommitWait 1050 makes it about 1.5 s. The result is added to the row of the standard one (not ranked), so a run without it is needed too. With custom settings, the longer run alone is enough.
   - With custom settings: always add -Changed "setting: value", separated with ";". Without it, the result is taken as a standard one.
   - To show a name under Custom settings: add -By "name". Ask the person first; it is published.
   - It takes a few hours. Ask the person not to use the PC meanwhile. Touching the mouse or keys pauses it; it goes on 5 s after they stop. Keep the bench window in front.
   - A test where nothing is converted to Japanese is skipped and listed as "skipped" at the end. Fix the input method's state and measure again.
7. For an input method with live conversion, ask the person to turn it on, and measure the same way with -Live. Then ask them to turn it off again.
8. Check the result. It is in a new folder under results.
   python tools\bench.py check results\run-folder
   python tools\bench.py score results\run-folder
9. Open a pull request that adds the run folder under results/ with its files unchanged. If the person agrees, the gh command can fork and open it. Or drag the folder onto https://github.com/Capitata-dev/ime-benchmark-system/upload/main/results and press "Propose changes", then "Create pull request". In the description, give the input method and version, the learning setting, whether live conversion was on, the time to commit, and any changed settings. Give the CPU, the GPU and the memory too, and whether the input method's AI ran on the CPU or the GPU, if known.
10. A check runs automatically. If it fails, it says which row or field.

# Conditions for publishing
- Learning: off
- Settings: defaults for the standard way, any for custom settings
- Live conversion: off for standard input, on for the live results
- Live conversion commit: about 0.45 s after the last key, the same for every input method
- A longer time to commit (-CommitWait): added to the row of the standard result, which is also needed; not ranked. With custom settings it is ranked and needs no standard result. The maintainers may leave out very long ones
- Custom settings (-Changed): ranked apart from the standard results. Only these are not allowed: learning on, test sentences in a dictionary, and training or tuning on them
- Tests: every test the input method can take. With custom settings, one of ja, mix and en is enough (with every test in it)
- One run: one input method, one Windows build, one learning setting
- Several results for the same version of an input method: the maintainers choose which to show

# What is published, and the license
- Recorded: date, Windows version, the PC (CPU, GPU, memory, power), input method name, version and DLL location, learning setting, each sentence's output (no computer or user name)
- The run folder's name, -Name and -By are published
- The sender's GitHub account name is shown on the input method's page and in the README as the one who measured (say so in the pull request if they do not want it)
- Results sent are published under CC BY 4.0

More: https://github.com/Capitata-dev/ime-benchmark-system/blob/main/CONTRIBUTING.md
