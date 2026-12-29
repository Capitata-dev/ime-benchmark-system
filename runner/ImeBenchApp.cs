// The measuring window: the person picks the input method and its mode in
// the text box the usual way (Win+Space and so on), picks a set, and starts.
// The bench types each row's keys, commits the way the mode needs, records
// the text, and shows how far it is. Nothing on the PC is changed: the input
// method in use is read, not switched.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Microsoft.Win32;

class App : Form {
    // How a mode commits a row: Space then Enter, Enter alone, or nothing.
    enum Commit { SpaceEnter, Enter, None }
    class Mode {
        public string[] label; public string key; public Commit commit;
        public Mode(string ja, string en, string k, Commit c) { label = new[] { ja, en }; key = k; commit = c; }
    }
    static readonly Mode[] Modes = {
        new Mode("日本語（Space で変換、Enter で確定）", "Japanese (Space converts, Enter commits)", "jp", Commit.SpaceEnter),
        new Mode("日本語（ライブ変換、Enter で確定）", "Japanese (live conversion, Enter commits)", "live", Commit.Enter),
        new Mode("英単語を含む日本語（Space で変換、Enter で確定）", "Japanese with English (Space converts, Enter commits)", "mix", Commit.SpaceEnter),
        new Mode("英単語を含む日本語（ライブ変換、Enter で確定）", "Japanese with English (live conversion, Enter commits)", "mixlive", Commit.Enter),
        new Mode("英文（Space で変換、Enter で確定）", "English (Space converts, Enter commits)", "en", Commit.SpaceEnter),
        new Mode("英文（ライブ変換、Enter で確定）", "English (live conversion, Enter commits)", "enlive", Commit.Enter),
        new Mode("英文（自動修正）", "English (autocorrect)", "auto", Commit.None),
        new Mode("英文（直接入力）", "English (typed as is)", "direct", Commit.None),
    };
    // The input methods on the results page: the TSF class, the short name their
    // results go under, and their name in the installed programs list.
    static readonly string[][] Known = {
        new[] { "6F67E5C8-A873-4B69-8EC3-26DF00F642F1", "tekito", "TEKITO" },
        new[] { "03B5835F-F03C-411B-9CE2-AA23E1171E36", "msime", "Microsoft IME" },
        new[] { "D5A86FD5-5308-47EA-AD16-9C4EB160EC3C", "google", "Google 日本語入力" },
        new[] { "D4E1A2B3-5F6C-4D7E-8A9B-0C1D2E3F4A5B", "copilot", "Copilot Keyboard" },
        new[] { "10A67BC8-22FA-4A59-90DC-2546652C56BF", "mozkey", "Mozkey" },   // installs over Mozc with Mozc's IDs
        new[] { "10A67BC8-22FA-4A59-90DC-2546652C56BF", "mozc", "Mozc" },
        new[] { "2F677219-B03B-4F12-975D-1B74EFA24FB5", "beki", "Beki IME" },
        new[] { "3CA2ED9D-36D7-4E5E-92FB-5A702C39A46B", "shunti", "shunti IME" },
        new[] { "417D801B-A9BD-4C26-BD16-356A825A6998", "meltype", "Meltype" },
        new[] { "7E1D3C2A-5B8F-4C1E-9A3D-2F6B8C4E1A01", "sweet", "Sweet IME" },
    };
    // UI text, Japanese and English; the language follows Windows at start.
    static readonly Dictionary<string, string[]> T = new Dictionary<string, string[]> {
        { "set", new[] { "試験:", "Test:" } },
        { "name", new[] { "結果の名前:", "Result name:" } },
        { "mode", new[] { "モード:", "Mode:" } },
        { "pc", new[] { "PC（結果に記録）:", "PC (recorded):" } },
        { "learning", new[] { "学習:", "Learning:" } },
        { "learningHint", new[] { "（IME の設定に合わせて選択。掲載の対象は OFF のみ）", "(as set in the input method; published only if off)" } },
        { "wait", new[] { "確定までの時間:", "Time to commit:" } },
        { "waitHint", new[] { "秒（標準 0.45 秒。延ばした結果には時間を表示します）", "s (standard 0.45; a longer time is shown with the result)" } },
        { "settings", new[] { "IME の設定:", "Settings:" } },
        { "asDefault", new[] { "既定値", "Default" } },
        { "asChanged", new[] { "変更あり", "Changed" } },
        { "settingsHint", new[] { "（学習とライブ変換は除く。変更した結果は「自由設定」に掲載します）", "(besides learning and live conversion; changed: Custom settings)" } },
        { "changed", new[] { "変更した設定:", "Changed settings:" } },
        { "changedHint", new[] { "（項目名：値。複数は「;」で区切る）", "(setting: value; separate with \";\")" } },
        { "by", new[] { "掲載する名前:", "Name to show:" } },
        { "byHint", new[] { "（任意。結果ページに公開されます）", "(optional; published on the results page)" } },
        { "chooseSettings", new[] { "IME の設定が既定値か、変更ありかを選んでください。", "Choose whether the input method's settings are its defaults or changed." } },
        { "writeChanged", new[] { "変更した設定の項目名と値を入力してください。", "Enter the settings changed and their values." } },
        { "imeChanged", new[] { "IME が切り替わったため、一時停止しています。{0} に戻してください。", "Paused: the input method was switched. Switch back to {0}." } },
        { "start", new[] { "計測開始", "Start" } },
        { "stop", new[] { "中止", "Stop" } },
        { "all", new[] { "全試験を計測", "Measure all" } },
        { "stageJa", new[] { "日本語", "Japanese" } },
        { "stageMix", new[] { "英単語を含む日本語", "Japanese with English" } },
        { "stageEn", new[] { "英文", "English" } },
        { "stagePrompt", new[] { "次は「{0}」を計測します（{1} 試験）。\nIME を対応するモードに切り替えてから「はい」を押してください。\nこの IME で入力できない場合は、「いいえ」を押すと省略します。",
                                 "Next: {0} ({1} tests).\nPut the input method in the mode for it, then press Yes.\nPress No to skip what this input method cannot type." } },
        { "open", new[] { "結果フォルダを開く", "Open results folder" } },
        { "submit", new[] { "結果を提出", "Share the result" } },
        { "submitSteps", new[] { "結果フォルダ：\n{0}\n\n提出のしかた（プルリクエスト）：\n1. 「OK」を押すと、ブラウザで GitHub の results フォルダへのアップロード画面が開きます。同時に、結果フォルダを選んだ状態でエクスプローラーが開きます。\n2. 結果フォルダをフォルダごと、ブラウザの画面にドラッグします。中のファイルは変更しないでください。\n3. 画面の下で「Propose changes」を押し、次の画面で「Create pull request」を押します。\n4. 説明欄の項目（IME とバージョン、学習、変更した設定など）を記入して送信します。\n\nGitHub のアカウントが必要です。送信すると、自動で検査します。",
                                 "Result folder:\n{0}\n\nTo share it (a pull request):\n1. OK opens GitHub's upload page for the results folder in the browser, and Explorer with the result folder selected.\n2. Drag the whole result folder onto the page. Do not change the files in it.\n3. Press \"Propose changes\" at the bottom, then \"Create pull request\".\n4. Fill in the description (input method and version, learning, settings changed) and send it.\n\nA GitHub account is needed. A check runs on it automatically." } },
        { "ready", new[] { "入力欄をクリックし、計測する IME とモードに切り替えてから「計測開始」を押してください。",
                           "Click the text box, choose the input method and its mode, then press Start." } },
        { "noSets", new[] { "試験文が見つかりません: ", "No sets found: " } },
        { "noIme", new[] { "キーボードのみ（IME なし）", "Keyboard only (no input method)" } },
        { "cannotRead", new[] { "読み取れません: ", "Cannot read: " } },
        { "waitFront", new[] { "計測の画面が前面にないため、一時停止しています。クリックして前面に戻してください。",
                               "Waiting: the bench window is not in front. Click it to bring it back." } },
        { "chooseLearning", new[] { "学習が ON か OFF かを、IME の設定に合わせて選んでください。",
                                    "Choose whether learning is on or off (as set in the input method)." } },
        { "probe", new[] { "入力を確認中…", "Trying three rows…" } },
        { "notConverting", new[] { "日本語に変換されていません。IME とモード（ひらがな入力か、IME 本体のアプリが起動しているか）を確認してください。",
                                   "Nothing is converted to Japanese. Check the input method and its mode (kana input on, and the input method's own app running)." } },
        { "progress", new[] { "{0} / {1} 文（残り {3} 文）　残り約 {2}　（マウスやキーに触れると一時停止します）", "{0} / {1} rows ({3} left), about {2} left (touching the mouse or keys pauses it)" } },
        { "paused", new[] { "一時停止中：マウスとキーが止まって {0} 秒後に再開します", "Paused: goes on {0} s after the mouse and keys stop" } },
        { "minutes", new[] { "{0} 分", "{0} min" } },
        { "seconds", new[] { "{0} 秒", "{0} s" } },
        { "done", new[] { "完了しました: ", "Done: " } },
        { "stopped", new[] { "途中で終了しました（結果は不完全です）: ", "Stopped before the end (incomplete): " } },
    };
    int lang = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "ja" ? 0 : 1;
    string L(string key) { return T[key][lang]; }
    const int Delay = 150;   // the same pace as the batch runs
    // From the last key to Enter: the standard time, and what the person added
    // for an input method whose conversion changes a moment later.
    const int StandardWait = Delay * 3;
    int ExtraWait { get { return Math.Max(0, (int)Math.Round(waitBox.Value * 1000) - StandardWait); } }

    readonly InputBox box = new InputBox { Height = 70, Dock = DockStyle.Top };
    readonly Label imeLabel = new Label { AutoSize = true };
    readonly ComboBox setBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 260 };
    readonly ComboBox modeBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 360 };
    readonly RadioButton learnOn = new RadioButton { Text = "ON", AutoSize = true };
    readonly RadioButton learnOff = new RadioButton { Text = "OFF", AutoSize = true };
    readonly TextBox nameBox = new TextBox { Width = 200 };
    readonly RadioButton asDefault = new RadioButton { AutoSize = true }, asChanged = new RadioButton { AutoSize = true };
    readonly TextBox changedBox = new TextBox { Width = 300, Enabled = false }, byBox = new TextBox { Width = 160, Enabled = false };
    readonly NumericUpDown waitBox = new NumericUpDown { Width = 70, DecimalPlaces = 2, Increment = 0.5m, Minimum = StandardWait / 1000m, Maximum = 60m, Value = StandardWait / 1000m };
    readonly Button start = new Button { Width = 120, Height = 34 };
    readonly Button stop = new Button { Width = 80, Height = 34, Enabled = false };
    readonly Button all = new Button { Width = 140, Height = 34 };
    readonly ProgressBar bar = new ProgressBar { Width = 560, Height = 22 };
    readonly Label status = new Label { AutoSize = true, MaximumSize = new Size(620, 0) };
    readonly Button openFolder = new Button { Width = 180, Visible = false };
    readonly Button submit = new Button { Width = 140, Visible = false };
    readonly Label labSet = new Label { AutoSize = true }, labName = new Label { AutoSize = true }, labMode = new Label { AutoSize = true },
                   labLearn = new Label { AutoSize = true }, labHint = new Label { AutoSize = true },
                   labWait = new Label { AutoSize = true }, labWaitHint = new Label { AutoSize = true },
                   labSettings = new Label { AutoSize = true }, labSettingsHint = new Label { AutoSize = true },
                   labChanged = new Label { AutoSize = true }, labChangedHint = new Label { AutoSize = true },
                   labBy = new Label { AutoSize = true }, labByHint = new Label { AutoSize = true },
                   labPc = new Label { AutoSize = true, MaximumSize = new Size(620, 0) };
    readonly ComboBox langBox = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 100 };
    readonly Timer poll = new Timer { Interval = 1000 };

    readonly string root, setsDir, resultsDir;
    Dictionary<string, string> kinds = new Dictionary<string, string>();
    Guid imeClsid, imeProfile;
    string imeDll = "", imeProduct = "", imeVersion = "", imeProductVersion = "";
    Guid runClsid, runProfile;   // the input method a run started with
    string runName = "";
    bool stopping;
    string lastRun;

    public App() {
        string exeDir = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        // Public repository: runner\ next to sets\ and results\. The private kit: dev\sets, dev\runs.
        bool pub = Path.GetFileName(exeDir).Equals("runner", StringComparison.OrdinalIgnoreCase);
        root = pub ? Path.GetDirectoryName(exeDir) : exeDir;
        setsDir = pub ? Path.Combine(root, "sets") : Path.Combine(root, "dev", "sets");
        resultsDir = pub ? Path.Combine(root, "results") : Path.Combine(root, "dev", "runs");

        Text = "IME精度測定 — IME Benchmark system";
        try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
        Width = 660; Height = 580; TopMost = true; FormBorderStyle = FormBorderStyle.FixedSingle; MaximizeBox = false;
        var panel = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, Padding = new Padding(10), WrapContents = false };
        panel.Controls.Add(Row(langBox, new Label { Text = "IME:", AutoSize = true }, imeLabel));
        panel.Controls.Add(Row(labSet, setBox, labName, nameBox));
        panel.Controls.Add(Row(labMode, modeBox));
        panel.Controls.Add(Row(labLearn, learnOn, learnOff, labHint));
        panel.Controls.Add(Row(labSettings, asDefault, asChanged, labSettingsHint));
        panel.Controls.Add(Row(labChanged, changedBox, labChangedHint));
        panel.Controls.Add(Row(labBy, byBox, labByHint));
        panel.Controls.Add(Row(labWait, waitBox, labWaitHint));
        panel.Controls.Add(Row(labPc));
        panel.Controls.Add(Row(start, all, stop));
        panel.Controls.Add(bar);
        panel.Controls.Add(status);
        panel.Controls.Add(Row(openFolder, submit));
        Controls.Add(panel);
        Controls.Add(box);

        langBox.Items.Add("日本語"); langBox.Items.Add("English");
        langBox.SelectedIndex = lang;
        langBox.SelectedIndexChanged += (s, e) => { lang = langBox.SelectedIndex; ApplyLanguage(); };
        ApplyLanguage();
        LoadSets();
        asChanged.CheckedChanged += (s, e) => changedBox.Enabled = byBox.Enabled = asChanged.Checked;
        start.Click += (s, e) => Measure();
        all.Click += (s, e) => MeasureAll();
        stop.Click += (s, e) => { stopping = true; };
        openFolder.Click += (s, e) => { if (lastRun != null) Process.Start("explorer.exe", lastRun); };
        submit.Click += (s, e) => Submit();
        poll.Tick += (s, e) => ReadIme();
        poll.Start();
        Shown += (s, e) => { box.Focus(); ReadIme(); Scripted(); };
    }

    // Optional: --set NAME --mode KEY --wait SECONDS --changed "SETTINGS" --by NAME
    // --keys 1A,1C --start, the same steps a person takes (pick the set and mode, put the input method in its mode,
    // press the button), for a scripted run.
    void Scripted() {
        var a = Environment.GetCommandLineArgs();
        string keys = null; bool go = false, goAll = false;
        for (int i = 1; i < a.Length; i++) {
            if (a[i] == "--set" && i + 1 < a.Length) setBox.SelectedItem = a[++i];
            else if (a[i] == "--mode" && i + 1 < a.Length) { string m = a[++i]; for (int j = 0; j < Modes.Length; j++) if (Modes[j].key == m) modeBox.SelectedIndex = j; }
            else if (a[i] == "--keys" && i + 1 < a.Length) keys = a[++i];
            else if (a[i] == "--learning" && i + 1 < a.Length) { string l = a[++i]; learnOn.Checked = l == "on"; learnOff.Checked = l == "off"; }
            else if (a[i] == "--lang" && i + 1 < a.Length) langBox.SelectedIndex = a[++i] == "en" ? 1 : 0;
            else if (a[i] == "--wait" && i + 1 < a.Length) waitBox.Value = Math.Min(waitBox.Maximum, Math.Max(waitBox.Minimum, decimal.Parse(a[++i], System.Globalization.CultureInfo.InvariantCulture)));
            else if (a[i] == "--changed" && i + 1 < a.Length) { asChanged.Checked = true; changedBox.Text = a[++i]; }
            else if (a[i] == "--by" && i + 1 < a.Length) byBox.Text = a[++i];
            else if (a[i] == "--start") go = true;
            else if (a[i] == "--all") { go = true; goAll = true; }
        }
        if (a.Length > 1 && !asChanged.Checked) asDefault.Checked = true;
        if (keys != null) {
            Native.SetForegroundWindow(Handle);
            box.Focus();
            Bench.Settle(500);
            foreach (var k in keys.Split(',')) { Bench.Press(Convert.ToUInt16(k, 16), false); Bench.Settle(150); }
            Bench.Settle(500);
            ReadIme();
        }
        if (go) BeginInvoke(new Action(goAll ? (Action)MeasureAll : Measure));
    }

    void ApplyLanguage() {
        int mode = Math.Max(0, modeBox.SelectedIndex);
        modeBox.Items.Clear();
        foreach (var m in Modes) modeBox.Items.Add(m.label[lang]);
        modeBox.SelectedIndex = mode;
        labSet.Text = L("set"); labName.Text = L("name"); labMode.Text = L("mode");
        labLearn.Text = L("learning"); labHint.Text = L("learningHint"); labWait.Text = L("wait"); labWaitHint.Text = L("waitHint");
        labSettings.Text = L("settings"); asDefault.Text = L("asDefault"); asChanged.Text = L("asChanged"); labSettingsHint.Text = L("settingsHint");
        labChanged.Text = L("changed"); labChangedHint.Text = L("changedHint"); labPc.Text = L("pc") + " " + Pc.Line(langBox.SelectedIndex == 0); labBy.Text = L("by"); labByHint.Text = L("byHint");
        start.Text = L("start"); all.Text = L("all"); stop.Text = L("stop"); openFolder.Text = L("open"); submit.Text = L("submit");
        if (!stop.Enabled && !openFolder.Visible) status.Text = L("ready");
        if (imeClsid == Guid.Empty && imeProduct != "") { imeProduct = ""; ReadIme(); }
    }

    static FlowLayoutPanel Row(params Control[] controls) {
        var row = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Margin = new Padding(0, 2, 0, 2) };
        foreach (var c in controls) { c.Margin = new Padding(3, 6, 3, 0); row.Controls.Add(c); }
        return row;
    }

    void LoadSets() {
        var json = Path.Combine(setsDir, "sets.json");
        if (!File.Exists(json)) { status.Text = L("noSets") + setsDir; start.Enabled = false; return; }
        foreach (Match m in Regex.Matches(File.ReadAllText(json), "\"([^\"]+)\"\\s*:\\s*\"([^\"]+)\""))
            if (File.Exists(Path.Combine(setsDir, m.Groups[1].Value + ".tsv"))) kinds[m.Groups[1].Value] = m.Groups[2].Value;
        // The current sets (cycle 3) and the two outside ones; the earlier sets
        // stay in sets/ for the results measured on them.
        if (kinds.Keys.Any(k => k.StartsWith("c3_")))
            foreach (var k in kinds.Keys.Where(k => !k.StartsWith("c3_") && k != "ajimee" && k != "mozc").ToList()) kinds.Remove(k);
        foreach (var k in kinds.Keys.OrderBy(k => k)) setBox.Items.Add(k);
        if (setBox.Items.Count > 0) setBox.SelectedIndex = 0;
    }

    // The input method active for this window, and the DLL its TSF class loads.
    void ReadIme() {
        try {
            TF_INPUTPROCESSORPROFILE p;
            Active(out p);
            if (p.clsid == imeClsid && p.guidProfile == imeProfile && imeProduct != "") return;
            string dll = "", product = "", version = "", key = "", installed = "";
            if (p.clsid != Guid.Empty) {
                dll = Registry.GetValue(@"HKEY_CLASSES_ROOT\CLSID\{" + p.clsid + @"}\InprocServer32", "", "") as string ?? "";
                dll = Environment.ExpandEnvironmentVariables(dll);
                if (File.Exists(dll)) version = FileVersionInfo.GetVersionInfo(dll).FileVersion ?? "";
                // Its name on the results page, or the one it registers with Windows.
                var known = Known.Where(k => new Guid(k[0]) == p.clsid).ToArray();
                var match = known.FirstOrDefault(k => Installed(k[2]) != "") ?? known.LastOrDefault();
                product = match != null ? match[2] : Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\CTF\TIP\{" + p.clsid + @"}\LanguageProfile\0x00000411\{" + p.guidProfile + "}", "Description", "") as string ?? "";
                if (product == "") product = Path.GetFileNameWithoutExtension(dll);
                key = match != null ? match[1] : "";
                installed = Installed(product);
            } else {
                product = L("noIme");
            }
            // The user's folders as variables: a published result does not carry the user name.
            string shown = dll.Replace(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "%LOCALAPPDATA%")
                              .Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "%USERPROFILE%");
            imeClsid = p.clsid; imeProfile = p.guidProfile; imeDll = shown; imeProduct = product; imeVersion = version; imeProductVersion = installed;
            imeLabel.Text = product + " " + (installed != "" ? installed : version);
            nameBox.Text = key != "" ? key : Regex.Replace(product.ToLowerInvariant(), "[^a-z0-9]+", "");
            nameBox.Enabled = key == "" && !stop.Enabled;   // a known one goes under its own name
        } catch (Exception e) {
            imeLabel.Text = L("cannotRead") + e.Message;
        }
    }

    // The version in the installed programs list ("" if it is not there): some
    // input methods' DLLs carry none, or their own.
    static string Installed(string product) {
        if (product == "") return "";
        foreach (var root in new[] { Registry.LocalMachine, Registry.CurrentUser })
            foreach (var path in new[] { @"Software\Microsoft\Windows\CurrentVersion\Uninstall", @"Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" })
                using (var list = root.OpenSubKey(path)) {
                    if (list == null) continue;
                    foreach (var name in list.GetSubKeyNames())
                        using (var entry = list.OpenSubKey(name)) {
                            string shown = entry == null ? "" : entry.GetValue("DisplayName") as string ?? "", v = entry == null ? "" : entry.GetValue("DisplayVersion") as string ?? "";
                            if (v != "" && (shown == product || shown == product + " " + v)) return v;
                        }
                }
        return "";
    }

    static void Active(out TF_INPUTPROCESSORPROFILE p) {
        Guid keyboard = new Guid("34745C63-B2F0-4784-8B67-5E12C8701A31");
        ((ITfInputProcessorProfileMgr)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("33C53A50-F456-4884-B049-85FD643ECFED")))).GetActiveProfile(ref keyboard, out p);
    }

    // Still the input method the run started with.
    bool SameIme() {
        TF_INPUTPROCESSORPROFILE p;
        Active(out p);
        return p.clsid == runClsid && p.guidProfile == runProfile;
    }

    // A switch to another input method (Win+Space by accident) stops the typing
    // until the person switches back: a result is one input method's.
    void WaitForIme() {
        while (!stopping && !SameIme()) {
            status.Text = string.Format(L("imeChanged"), runName);
            Bench.Settle(300);
        }
    }

    bool InFront() { return Native.GetForegroundWindow() == Handle; }

    void WaitForFront() {
        while (!InFront() && !stopping) {
            WaitIdle();
            status.Text = L("waitFront");
            Native.TakeFront(Handle);
            Bench.Settle(300);
        }
    }

    // While the person uses the PC: wait until mouse and keys have been still.
    double pausedSeconds;
    void WaitIdle() {
        if (!UserInput.Busy || stopping) return;
        string was = status.Text;
        var start = DateTime.UtcNow;
        while (UserInput.Busy && !stopping) {
            status.Text = string.Format(L("paused"), (UserInput.IdleLeftMs + 999) / 1000);
            Bench.Settle(200);
        }
        pausedSeconds += (DateTime.UtcNow - start).TotalSeconds;
        status.Text = was;
    }

    // Types one row's keys and returns what the text box got (null: lost the
    // front, or the person used the PC on the way; the row is then typed again).
    bool touched;
    string TypeRow(string keys, Commit commit, string context) {
        touched = false;
        WaitIdle();
        WaitForFront();
        WaitForIme();
        int touches = UserInput.Count;
        Func<bool> undisturbed = () => InFront() && UserInput.Count == touches && !stopping;
        box.Clear();
        // The text before the input (JA-CTX): in the box, taken off the result.
        if (context != "") box.Text = context;
        box.Focus();
        Bench.Settle(50);
        bool lost = false;
        foreach (char ch in keys) {
            if (!undisturbed()) { lost = true; break; }
            Bench.Type(ch);
            Bench.Settle(Delay / 10);
        }
        if (!lost) {
            Bench.Settle(Delay);
            // The same time to Enter with and without Space, as in realime.ps1's runs.
            if (commit == Commit.SpaceEnter && undisturbed()) Bench.Press(0x20, false);
            if (commit != Commit.None) Bench.Settle(Delay * 2 + ExtraWait);
            if (commit != Commit.None && undisturbed()) Bench.Press(0x0D, false);
            Bench.Settle(Delay * 2);
            lost = !undisturbed() || !SameIme();
        }
        if (lost) {
            if (InFront()) Bench.Press(0x1B, false);   // drop what is half typed, in this window only
            touched = UserInput.Count != touches;
            return null;
        }
        string text = box.Text.Replace("\r", "").Replace("\n", "");
        return context != "" && text.StartsWith(context) ? text.Substring(context.Length) : text;
    }

    // A set to type in a mode, one output file each.
    class Job {
        public string set; public Mode mode; public List<string[]> rows;
        public Dictionary<string, string> contexts = new Dictionary<string, string>();
        public string Context(string id) { string c; return contexts.TryGetValue(id, out c) ? c : ""; }
    }

    // <set>.context.tsv: id, tab, the text before the input.
    Dictionary<string, string> Contexts(string set) {
        var d = new Dictionary<string, string>();
        var path = Path.Combine(setsDir, set + ".context.tsv");
        if (File.Exists(path))
            foreach (var l in File.ReadLines(path, Encoding.UTF8)) {
                int tab = l.IndexOf('\t');
                if (tab > 0) d[l.Substring(0, tab)] = l.Substring(tab + 1);
            }
        return d;
    }

    static readonly string[] JapaneseKinds = { "ja", "ajimee", "jatypo", "postsja" };
    static readonly string[] MixKinds = { "mixB", "mixC", "postsmixB", "postsmixC" };
    static readonly string[] EnglishKinds = { "en", "enclean", "postsen", "postsentypo" };

    Mode ModeByKey(string key) { return Modes.First(m => m.key == key); }

    List<string[]> Rows(string set) {
        return File.ReadAllLines(Path.Combine(setsDir, set + ".tsv"), Encoding.UTF8).Select(l => l.Split('\t')).Where(f => f.Length >= 4).ToList();
    }

    bool Ready() {
        if (!learnOn.Checked && !learnOff.Checked) {
            MessageBox.Show(this, L("chooseLearning"), "IME精度測定", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        if (!asDefault.Checked && !asChanged.Checked) {
            MessageBox.Show(this, L("chooseSettings"), "IME精度測定", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return false;
        }
        if (asChanged.Checked && changedBox.Text.Trim() == "") {
            MessageBox.Show(this, L("writeChanged"), "IME精度測定", MessageBoxButtons.OK, MessageBoxIcon.Information);
            changedBox.Focus();
            return false;
        }
        return true;
    }

    // One set in the chosen mode.
    void Measure() {
        if (setBox.SelectedItem == null || !Ready()) return;
        string set = (string)setBox.SelectedItem;
        var mode = Modes[modeBox.SelectedIndex];
        var job = new Job { set = set, mode = mode, rows = Rows(set), contexts = Contexts(set) };
        Run(new List<List<Job>> { new List<Job> { job } }, mode.key, null);
    }

    // Every set, in three stages (Japanese, Japanese with English, English); the
    // person puts the input method in each stage's mode, or skips a mode it lacks.
    void MeasureAll() {
        if (!Ready()) return;
        var chosen = Modes[modeBox.SelectedIndex];
        bool auto = chosen.commit == Commit.Enter;   // an input method that converts as it goes
        var stages = new List<List<Job>>();
        foreach (var stage in new[] {
            new { kinds = JapaneseKinds, mode = ModeByKey(auto ? "live" : "jp") },
            new { kinds = MixKinds, mode = ModeByKey(auto ? "mixlive" : "mix") },
            new { kinds = EnglishKinds, mode = ModeByKey(auto ? "enlive" : "en") } }) {
            var jobs = kinds.Keys.Where(k => stage.kinds.Contains(kinds[k])).OrderBy(k => k)
                            .Select(k => new Job { set = k, mode = stage.mode, rows = Rows(k), contexts = Contexts(k) }).ToList();
            if (jobs.Count > 0) stages.Add(jobs);
        }
        Run(stages, "all", stages.Count > 1 ? (Func<List<Job>, bool>)AskStage : null);
    }

    bool AskStage(List<Job> stage) {
        string what = L(EnglishKinds.Contains(kinds[stage[0].set]) ? "stageEn" : MixKinds.Contains(kinds[stage[0].set]) ? "stageMix" : "stageJa");
        var answer = MessageBox.Show(this, string.Format(L("stagePrompt"), what, stage.Count), "IME精度測定", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        Native.SetForegroundWindow(Handle);
        box.Focus();
        return answer == DialogResult.Yes;
    }

    // What the person chooses before a run, and cannot change during it.
    Control[] Choices { get { return new Control[] { setBox, modeBox, learnOn, learnOff, asDefault, asChanged, changedBox, byBox, nameBox, waitBox, start, all }; } }

    void Run(List<List<Job>> stages, string runKey, Func<List<Job>, bool> ask) {
        string name = Regex.Replace(nameBox.Text.ToLowerInvariant(), "[^a-z0-9]+", "");
        if (name == "") name = "ime";
        foreach (Control c in Choices) c.Enabled = false;
        stop.Enabled = true; openFolder.Visible = false; submit.Visible = false; stopping = false;
        poll.Stop();
        ReadIme();
        runClsid = imeClsid; runProfile = imeProfile; runName = imeProduct;
        var started = DateTime.Now;
        string runDir = Path.Combine(resultsDir, started.ToString("yyyyMMdd-HHmmss") + "-" + name + "-" + runKey);
        Directory.CreateDirectory(Path.Combine(runDir, "out"));
        pausedSeconds = 0;
        int total = stages.Sum(st => st.Sum(j => j.rows.Count)), done = 0;
        double typingSeconds = 0;
        bar.Maximum = Math.Max(1, total); bar.Value = 0;
        var measured = new List<Job>();
        bool complete = true;

        foreach (var stage in stages) {
            if (stopping) break;
            if (ask != null && !ask(stage)) {
                total -= stage.Sum(j => j.rows.Count);
                bar.Maximum = Math.Max(1, Math.Max(total, done));
                continue;
            }
            foreach (var job in stage) {
                if (stopping) break;
                // Three rows first: Japanese that stays romaji means the input method is
                // not converting (wrong mode, or a part of it not running).
                if (JapaneseKinds.Contains(kinds[job.set]) && job.mode.commit != Commit.None) {
                    int romaji = 0;
                    status.Text = L("probe");
                    for (int i = 0; i < Math.Min(3, job.rows.Count); i++) {
                        var t = TypeRow(job.rows[i][2], job.mode.commit, job.Context(job.rows[i][1]));
                        if (t != null && Regex.IsMatch(t, "[a-z]{4}")) romaji++;
                    }
                    if (romaji >= 2) {
                        MessageBox.Show(this, L("notConverting"), "IME精度測定", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        stopping = true;
                        break;
                    }
                }
                string system = "real." + name + "-" + job.mode.key;
                var outPath = Path.Combine(runDir, "out", system + "__" + job.set + ".tsv");
                int jobDone = 0;
                var jobStart = DateTime.Now;
                Directory.CreateDirectory(Path.Combine(runDir, "times"));
                using (var tw = new StreamWriter(Path.Combine(runDir, "times", system + "__" + job.set + ".tsv"), false, new UTF8Encoding(false)))
                using (var w = new StreamWriter(outPath, false, new UTF8Encoding(false))) {
                    foreach (var f in job.rows) {
                        if (stopping) break;
                        string text = null;
                        var rowStart = DateTime.UtcNow;
                        for (int attempt = 0; text == null && attempt < 5 && !stopping; attempt++) {
                            rowStart = DateTime.UtcNow;
                            text = TypeRow(f[2], job.mode.commit, job.Context(f[1]));
                            if (touched) attempt--;   // a person using the PC does not use up a try
                        }
                        if (text == null) break;
                        w.Write(f[0] + "\t" + f[1] + "\t" + text + "\n");
                        tw.Write(f[0] + "\t" + f[1] + "\t" + Bench.UnixMs(rowStart) + "\t" + Bench.UnixMs(DateTime.UtcNow) + "\n");
                        jobDone++; done++;
                        bar.Value = Math.Min(bar.Maximum, done);
                        double perRow = (typingSeconds + (DateTime.Now - jobStart).TotalSeconds - pausedSeconds) / done;
                        var left = TimeSpan.FromSeconds(perRow * (total - done));
                        string leftText = left.TotalMinutes >= 1 ? string.Format(L("minutes"), Math.Ceiling(left.TotalMinutes)) : string.Format(L("seconds"), Math.Ceiling(left.TotalSeconds));
                        status.Text = job.set + "　" + string.Format(L("progress"), done, total, leftText, total - done);
                    }
                }
                typingSeconds += (DateTime.Now - jobStart).TotalSeconds;
                if (jobDone > 0) measured.Add(job);
                if (jobDone < job.rows.Count) complete = false;
            }
        }
        if (stopping) complete = false;
        if (measured.Count > 0) WriteMeta(runDir, measured, started, complete);
        Finish(runDir, complete && measured.Count > 0);
    }

    // Sharing a result as a pull request: the app only shows the steps and
    // opens GitHub's upload page and the folder; the person does the rest.
    void Submit() {
        if (lastRun == null) return;
        MessageBox.Show(this, string.Format(L("submitSteps"), lastRun), "IME精度測定", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Process.Start("https://github.com/Capitata-dev/ime-benchmark-system/upload/main/results");
        Process.Start("explorer.exe", "/select,\"" + lastRun + "\"");
    }

    void Finish(string runDir, bool complete) {
        foreach (Control c in Choices) c.Enabled = true;
        changedBox.Enabled = byBox.Enabled = asChanged.Checked;
        stop.Enabled = false;
        nameBox.Enabled = !Known.Any(k => new Guid(k[0]) == imeClsid);
        lastRun = runDir;
        openFolder.Visible = true;
        submit.Visible = complete;
        status.Text = (complete ? L("done") : L("stopped")) + runDir;
        poll.Start();
    }

    static string J(string s) {
        var b = new StringBuilder("\"");
        foreach (char c in s ?? "") {
            if (c == '"' || c == '\\') b.Append('\\').Append(c);
            else if (c < 0x20) b.AppendFormat("\\u{0:x4}", (int)c);
            else b.Append(c);
        }
        return b.Append('"').ToString();
    }

    static string Sha256(byte[] data) {
        using (var h = SHA256.Create()) return string.Concat(h.ComputeHash(data).Select(x => x.ToString("x2")));
    }

    void WriteMeta(string runDir, List<Job> jobs, DateTime started, bool complete) {
        string harness = Sha256(File.ReadAllBytes(Application.ExecutablePath)).Substring(0, 12);
        var cv = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        string product = cv == null ? "Windows" : (cv.GetValue("ProductName") as string ?? "Windows");
        int build;
        // Windows 11 still says "Windows 10" in ProductName; its builds start at 22000.
        if (cv != null && int.TryParse(cv.GetValue("CurrentBuild") as string, out build) && build >= 22000) product = product.Replace("Windows 10", "Windows 11");
        string windows = cv == null ? "?" : string.Format("{0} {1} build {2}.{3}", product, cv.GetValue("DisplayVersion"), cv.GetValue("CurrentBuild"), cv.GetValue("UBR"));
        string name = Regex.Replace(nameBox.Text.ToLowerInvariant(), "[^a-z0-9]+", "");
        var json = new StringBuilder("{\n");
        json.Append(" \"date\": " + J(started.ToString("yyyy-MM-dd HH:mm")) + ",\n");
        json.Append(" \"windows\": " + J(windows) + ",\n");
        json.Append(" \"pc\": " + Pc.Json() + ",\n");
        json.Append(" \"imes\": { " + J(name) + ": { \"product\": " + J(imeProduct) + ", \"version\": " + J(imeVersion) +
                    (imeProductVersion != "" ? ", \"product_version\": " + J(imeProductVersion) : "") + ", \"dll\": " + J(imeDll) +
                    ", \"clsid\": " + J(imeClsid.ToString()) + ", \"profile\": " + J(imeProfile.ToString()) + " } },\n");
        json.Append(" \"modes\": { " + string.Join(", ", jobs.Select(j => J(j.set) + ": " + J(j.mode.key))) + " },\n");
        json.Append(" \"learning\": " + J(learnOn.Checked ? "on" : "off") + ",\n");
        json.Append(" \"changed\": " + J(asChanged.Checked ? changedBox.Text.Trim() : "") + ",\n");
        json.Append(" \"by\": " + J(asChanged.Checked ? byBox.Text.Trim() : "") + ",\n");
        json.Append(" \"commit_wait_ms\": " + ExtraWait + ",\n");
        json.Append(" \"sets_sha256\": { " + string.Join(", ", jobs.Select(j => J(j.set) + ": " + J(Sha256(File.ReadAllBytes(Path.Combine(setsDir, j.set + ".tsv")))))) + " },\n");
        json.Append(" \"complete\": " + (complete ? "true" : "false") + ",\n");
        json.Append(" \"harness\": " + J("ImeBench " + harness) + "\n}\n");
        File.WriteAllText(Path.Combine(runDir, "meta.json"), json.ToString(), new UTF8Encoding(false));
        // The hash of every file as measured: the check sees any later edit.
        var manifest = new StringBuilder();
        foreach (var f in Directory.GetFiles(runDir, "*", SearchOption.AllDirectories).OrderBy(x => x, StringComparer.Ordinal)) {
            string rel = f.Substring(runDir.Length).TrimStart('\\').Replace('\\', '/');
            if (rel == "manifest.sha256") continue;
            manifest.Append(Sha256(File.ReadAllBytes(f)) + "  " + rel + "\n");
        }
        File.WriteAllText(Path.Combine(runDir, "manifest.sha256"), manifest.ToString(), new UTF8Encoding(false));
    }
}
