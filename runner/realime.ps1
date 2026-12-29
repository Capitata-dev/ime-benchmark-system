# Several input methods and sets in one go, without the window, run from a
# command line (by a person or an AI assistant): ImeBench.exe activates each
# input method for its own window by its TSF IDs and types the keys. Slow
# (minutes per set). Touching the mouse or keys pauses it until they have been
# still for 5 s. Runs in Windows PowerShell 5.1 and PowerShell 7.
#
# Any input method in the Windows input list:
#   .\realime.ps1 -List
#   .\realime.ps1 -Tip "{clsid}{profile}" -Name myime [-Tests ja,mix,en] [-Live] -Learning off [-Changed "..."] [-CommitWait ms] [-By "..."] [-Note "..."]
# The input methods with a profile below:
#   .\realime.ps1 [-Group dev|heldout] [-Imes msime,google,...] [-Sets a,b] [-Limit N] [-Learning on|off] [-Note "..."]
#
# Each input method must already be in the Windows input list. Then:
#   python tools\bench.py check results\<this run>; python tools\bench.py score results\<this run>
param(
    [ValidateSet("dev", "heldout")][string]$Group = "dev",
    [string[]]$Imes = @("tekito", "tekitolive", "tekitomix", "msime", "google", "copilot", "mozc", "meltype"),
    [string[]]$Sets,
    [int]$Limit = 100000,
    [string]$Note = "",
    # Whether the input methods' learning was on. The bench does not change it;
    # say what it was (the published primary condition is "off").
    [ValidateSet("on", "off")][string]$Learning = "on",
    # AJIMEE-Bench's left context, put in the box before typing. Off: the input
    # methods measured did not read it (2026-10-12); kept for a later try.
    [switch]$Context,
    # Japanese input methods in the Windows input list, with the -Tip of each.
    [switch]$List,
    # Any input method: its TSF IDs as -List prints them, and a short name for
    # the results (lowercase letters and digits).
    [string]$Tip,
    [string]$Name,
    # The tests it takes: ja (Japanese), mix (English words inside Japanese,
    # typed without switching), en (English sentences).
    [string[]]$Tests = @("ja"),
    # Live conversion on in the input method: Enter commits, no Space.
    [switch]$Live,
    # Milliseconds to wait before Enter on top of the usual 450. The results page
    # lists such a result with its time, outside the ranks.
    [ValidateRange(0, 60000)][int]$CommitWait = 0,
    # Settings changed from the input method's defaults. Such a result is ranked
    # on the custom settings page and listed on the input method's page, apart from
    # the default results. Separate several changes with ";", each as the settings
    # window names it, so that others can set the same. -By: a name to show with
    # it (optional; it is published).
    [string]$Changed = "",
    [string]$By = ""
)
$ErrorActionPreference = "Stop"
# "powershell -File" hands a,b over as one string.
$Imes = @($Imes -split "," | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$Sets = @($Sets -split "," | ForEach-Object { $_.Trim() } | Where-Object { $_ })
$Tests = @($Tests -split "," | ForEach-Object { $_.Trim() } | Where-Object { $_ })
foreach ($x in $Tests) { if ($x -notin @("ja", "mix", "en")) { throw "-Tests: ja, mix or en, not '$x'" } }
$K = $PSScriptRoot
# Public repository: runner\ next to sets\, results\ and tools\.
$public = (Split-Path $K -Leaf) -eq "runner"
$root = if ($public) { Split-Path $K } else { $K }
$lib = if ($public) { "$root\tools\lib" } else { "$K\lib" }
# clsid, profile, keys that put it in the mode (hex VKs), options, set kinds it runs.
# TEKITO: 1A (IME off) = Auto, then 1C (Henkan) = Japanese; 1D then F3 = to Mix; 1D in Auto = Direct.
$ja = @("ajimee", "ja", "jatypo", "postsja")
$mix = @("mixB", "mixC", "postsmixB", "postsmixC")
$en = @("en", "enclean", "postsen", "postsentypo")
$T = @("{6F67E5C8-A873-4B69-8EC3-26DF00F642F1}", "{2876747C-FA52-4CCC-B308-F406190F8CDE}")
# product: its name in the installed programs list, for its version.
$profiles = [ordered]@{
    tekito       = @{ ids = $T; product = "TEKITO"; keys = "1A,1C"; kinds = $ja }
    tekitolive   = @{ ids = $T; product = "TEKITO"; keys = "1A,1C"; live = $true; once = $true; kinds = $ja }
    tekitomix    = @{ ids = $T; product = "TEKITO"; keys = "1A,1C,1D,F3"; once = $true; kinds = $ja + $mix }
    tekitomixlive = @{ ids = $T; product = "TEKITO"; keys = "1A,1C,1D,F3"; live = $true; once = $true; kinds = $ja + $mix + $en }
    tekitoauto   = @{ ids = $T; product = "TEKITO"; keys = "1A"; once = $true; english = $true; kinds = $en }
    tekitodirect = @{ ids = $T; product = "TEKITO"; keys = "1A,1D"; once = $true; english = $true; kinds = $en }
    # English sentences typed in Mix, converted with Space like the mix sets.
    tekitomixen  = @{ ids = $T; product = "TEKITO"; keys = "1A,1C,1D,F3"; once = $true; kinds = $en }
    # Japanese with English typed with the mode switched: to Direct and back to Japanese.
    tekitoswitch = @{ ids = $T; product = "TEKITO"; keys = "1A,1C"; once = $true; switch = "1A,1D;1C"; kinds = $mix }
    msime        = @{ ids = @("{03b5835f-f03c-411b-9ce2-aa23e1171e36}", "{A76C93D9-5523-4E90-AAFA-4DB112F9AC76}"); keys = "16"; switch = "19"; kinds = $ja + $mix }
    google       = @{ ids = @("{D5A86FD5-5308-47EA-AD16-9C4EB160EC3C}", "{773EB24E-CA1D-4B1B-B420-FA985BB0B80D}"); keys = "16"; switch = "19"; kinds = $ja + $mix }
    copilot      = @{ ids = @("{D4E1A2B3-5F6C-4D7E-8A9B-0C1D2E3F4A5B}", "{A1B2C3D4-E5F6-7890-1234-56789ABCDEF0}"); keys = "16"; switch = "19"; kinds = $ja + $mix }
    mozc         = @{ ids = @("{10A67BC8-22FA-4A59-90DC-2546652C56BF}", "{186F700C-71CF-43FE-A00E-AACB1D9E6D3D}"); keys = "16"; switch = "19"; kinds = $ja + $mix }
    beki         = @{ ids = @("{2F677219-B03B-4F12-975D-1B74EFA24FB5}", "{42CF9977-9B77-45D0-BD23-04C3A688F6B7}"); keys = "16"; switch = "19"; kinds = $ja + $mix }
    shunti       = @{ ids = @("{3CA2ED9D-36D7-4E5E-92FB-5A702C39A46B}", "{80F9DCBC-6C43-4043-B004-C6275415630E}"); keys = "16"; switch = "19"; kinds = $ja + $mix }
    # shunti IME turns English words typed in its Japanese mode into English
    # (its setting to tell English words apart, on by default): the mix sets typed in one mode.
    shuntimix    = @{ ids = @("{3CA2ED9D-36D7-4E5E-92FB-5A702C39A46B}", "{80F9DCBC-6C43-4043-B004-C6275415630E}"); keys = "16"; kinds = $mix }
    shuntimixlive = @{ ids = @("{3CA2ED9D-36D7-4E5E-92FB-5A702C39A46B}", "{80F9DCBC-6C43-4043-B004-C6275415630E}"); keys = "16"; live = $true; kinds = $mix }
    sumire       = @{ ids = @("{E7EA138E-69F8-11D7-A6EA-00065B84435C}", "{E7EA138F-69F8-11D7-A6EA-00065B84435C}"); keys = "16"; switch = "19"; kinds = $ja + $mix }
    meltype      = @{ product = "Meltype"; ids = @("{417D801B-A9BD-4C26-BD16-356A825A6998}", "{21F643F4-72D5-4946-BF70-0A126AB52D05}"); keys = "16"; kinds = $ja + $mix + $en }
    # Sweet IME takes English inside Japanese without a switch; whole English
    # sentences typed in its Japanese mode do not come out as English.
    sweet        = @{ product = "Sweet IME"; ids = @("{7E1D3C2A-5B8F-4C1E-9A3D-2F6B8C4E1A01}", "{7E1D3C2A-5B8F-4C1E-9A3D-2F6B8C4E1A02}"); keys = "16"; kinds = $ja + $mix }
    # English sentences in its Japanese mode (it has no English mode of its own).
    sweeten      = @{ product = "Sweet IME"; ids = @("{7E1D3C2A-5B8F-4C1E-9A3D-2F6B8C4E1A01}", "{7E1D3C2A-5B8F-4C1E-9A3D-2F6B8C4E1A02}"); keys = "16"; kinds = $en }
    # Mozkey installs over Mozc with Mozc's IDs: with it installed, "mozc" is Mozkey.
    # English words in its Japanese mode come out in English from its English
    # spelling dictionary: the mix sets typed in one mode.
    mozkey       = @{ product = "Mozkey"; ids = @("{10A67BC8-22FA-4A59-90DC-2546652C56BF}", "{186F700C-71CF-43FE-A00E-AACB1D9E6D3D}"); keys = "16"; kinds = $ja + $mix }
    # Live conversion, set on in each input method's own settings before the run.
    shuntilive   = @{ ids = @("{3CA2ED9D-36D7-4E5E-92FB-5A702C39A46B}", "{80F9DCBC-6C43-4043-B004-C6275415630E}"); keys = "16"; live = $true; kinds = $ja }
    bekilive     = @{ ids = @("{2F677219-B03B-4F12-975D-1B74EFA24FB5}", "{42CF9977-9B77-45D0-BD23-04C3A688F6B7}"); keys = "16"; live = $true; kinds = $ja }
    meltypelive  = @{ product = "Meltype"; ids = @("{417D801B-A9BD-4C26-BD16-356A825A6998}", "{21F643F4-72D5-4946-BF70-0A126AB52D05}"); keys = "16"; live = $true; kinds = $ja + $mix + $en }
    sweetlive    = @{ product = "Sweet IME"; ids = @("{7E1D3C2A-5B8F-4C1E-9A3D-2F6B8C4E1A01}", "{7E1D3C2A-5B8F-4C1E-9A3D-2F6B8C4E1A02}"); keys = "16"; live = $true; kinds = $ja + $mix }
    mozkeylive   = @{ product = "Mozkey"; ids = @("{10A67BC8-22FA-4A59-90DC-2546652C56BF}", "{186F700C-71CF-43FE-A00E-AACB1D9E6D3D}"); keys = "16"; live = $true; kinds = $ja + $mix }
}

# The name Windows shows for an input method, from its TSF registration.
function Tip-Name($clsid, $profile) {
    $key = "HKLM:\SOFTWARE\Microsoft\CTF\TIP\$clsid\LanguageProfile\0x00000411\$profile"
    $d = (Get-ItemProperty $key -ErrorAction SilentlyContinue).Description
    if ($d) { "$d" } else { "" }
}
if ($List) {
    foreach ($t in (Get-WinUserLanguageList | ForEach-Object { $_.InputMethodTips })) {
        if ($t -match '^0411:(\{[0-9A-Fa-f-]{36}\})(\{[0-9A-Fa-f-]{36}\})$') {
            "{0}{1}  {2}" -f $Matches[1], $Matches[2], (Tip-Name $Matches[1] $Matches[2])
        }
    }
    return
}
if ($Tip) {
    if ($Tip -notmatch '^(?:0411:)?(\{[0-9A-Fa-f-]{36}\})(\{[0-9A-Fa-f-]{36}\})$') { throw "-Tip: {clsid}{profile}, as -List prints it" }
    $ids = @($Matches[1], $Matches[2])
    if ($Name -notmatch '^[a-z0-9]+$') { throw "-Name: a short name in lowercase letters and digits" }
    $takes = @()   # not $k: names ignore case, and $K is the folder of ImeBench.exe
    if ("ja" -in $Tests) { $takes += $ja }
    if ("mix" -in $Tests) { $takes += $mix }
    if ("en" -in $Tests) { $takes += $en }
    $profiles[$Name] = @{ ids = $ids; product = (Tip-Name $ids[0] $ids[1]); keys = "16"; live = [bool]$Live; kinds = $takes }
    $Imes = @($Name)
}

if ($Group -eq "heldout") {
    $cycle = (Get-Content "$K\heldout\current.txt").Trim()
    $setDir = "$K\heldout\$cycle\sets"; $ext = ".tsv.gz"
} else {
    $setDir = if ($public) { "$root\sets" } else { "$K\dev\sets" }; $ext = ".tsv"
}
$kinds = @{}
(Get-Content "$setDir\sets.json" -Raw -Encoding utf8 | ConvertFrom-Json).PSObject.Properties | ForEach-Object { $kinds[$_.Name] = "$($_.Value)" }
# UTF-8 without a BOM, in Windows PowerShell 5.1 too.
function Write-Utf8([string]$path, [string[]]$lines) {
    [IO.File]::WriteAllText($path, (($lines -join "`r`n") + "`r`n"), (New-Object Text.UTF8Encoding $false))
}
if (-not $Sets) { $Sets = $kinds.Keys | Sort-Object }
$runId = (Get-Date -Format "yyyyMMdd-HHmmss") + "-real"
$run = if ($public) { "$root\results\$runId" } else { "$K\$Group\runs\$runId" }
New-Item -ItemType Directory -Force "$run\out" | Out-Null
$work = if ($Group -eq "heldout") { "$K\heldout\tmp_$runId" } else { "$run\work" }
New-Item -ItemType Directory -Force $work | Out-Null

# The PC, for the record. ImeBench before v0.6.1 cannot tell, and opens its window instead.
$pc = $null
$reader = Start-Process "$K\ImeBench.exe" -ArgumentList "--pc", "`"$work\pc.json`"" -PassThru
if (-not $reader.WaitForExit(10000)) { $reader.Kill(); $reader.WaitForExit() }
if (Test-Path "$work\pc.json") { $pc = Get-Content "$work\pc.json" -Raw -Encoding utf8 | ConvertFrom-Json }
else { Write-Warning "ImeBench.exe did not tell the PC: get v0.6.1 or later, or give the CPU, GPU and memory in the pull request" }

# Which input methods are in the input list now.
$tips = (Get-WinUserLanguageList | ForEach-Object { $_.InputMethodTips }) -join " "
$done = @(); $skipped = @(); $imeInfo = [ordered]@{}; $setHash = [ordered]@{}
# What each input method is: the DLL its TSF class loads, its version and date.
# The product version from the installed programs list, where the profile
# names its product (TEKITO's DLL carries no version; Meltype's its own).
$uninstall = @(Get-ItemProperty "HKLM:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*",
    "HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\*",
    "HKLM:\Software\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall\*" -ErrorAction SilentlyContinue)
function Ime-Info($clsid, $product) {
    $dll = (Get-ItemProperty "Registry::HKEY_CLASSES_ROOT\CLSID\$clsid\InprocServer32" -ErrorAction SilentlyContinue).'(default)'
    if (-not $dll -or -not (Test-Path $dll)) { return @{ dll = "$dll"; version = "?" } }
    $item = Get-Item $dll
    # The user's folders as variables: a published result does not carry the user name.
    $shown = $dll.Replace($env:LOCALAPPDATA, "%LOCALAPPDATA%").Replace($env:USERPROFILE, "%USERPROFILE%")
    $info = @{ dll = $shown; version = "$($item.VersionInfo.FileVersion)"; modified = $item.LastWriteTime.ToString("s") }
    if ($product) {
        $entry = $uninstall | Where-Object DisplayName -eq $product | Select-Object -First 1
        if ($entry) { $info.product_version = "$($entry.DisplayVersion)" }
    }
    $info
}
$cv = Get-ItemProperty "HKLM:\SOFTWARE\Microsoft\Windows NT\CurrentVersion"
# Windows 11 still says "Windows 10" in ProductName; its builds start at 22000.
$product = if ([int]$cv.CurrentBuild -ge 22000) { $cv.ProductName -replace "Windows 10", "Windows 11" } else { $cv.ProductName }
$windows = "$product $($cv.DisplayVersion) build $($cv.CurrentBuild).$($cv.UBR)"
# Rows of the whole batch, for the progress the bench window shows.
function Set-Rows([string]$s) {
    $n = if ($ext -eq ".tsv.gz") {
        $in = [IO.File]::OpenRead("$setDir\$s$ext")
        $r = New-Object IO.StreamReader((New-Object IO.Compression.GZipStream($in, [IO.Compression.CompressionMode]::Decompress)))
        $c = 0; while ($null -ne ($l = $r.ReadLine())) { if (($l -split "`t").Count -ge 4) { $c++ } }; $r.Close(); $c
    } else { @(Get-Content "$setDir\$s$ext" -Encoding utf8 | Where-Object { ($_ -split "`t").Count -ge 4 }).Count }
    [Math]::Min($n, $Limit)
}
$batchRows = 0; $rowsDone = 0; $jobs = 0; $jobNo = 0
function Runs-Set([string]$ime, [string]$s) {
    $p = $profiles[$ime]
    if ($kinds[$s] -notin $p.kinds) { return $false }
    # Cycle 3: Japanese with English typed with the mode switched ("...2" sets, keys
    # with "|") goes to every input method with a switch key; typed in one mode
    # (the other mix sets) only to the input methods that take it.
    $switched = $s -match "(^|_)(mix|postsmix).*2$"
    return -not ($kinds[$s] -in $mix -and ($switched -xor [bool]$p.switch))
}
foreach ($ime in $Imes) { foreach ($s in $Sets) { if (Runs-Set $ime $s) { $batchRows += Set-Rows $s; $jobs++ } } }
$env:IMEBENCH_TOTAL = "$batchRows"

foreach ($ime in $Imes) {
    $p = $profiles[$ime]
    if (-not $p) { throw "no profile $ime" }
    if ($tips -notmatch [regex]::Escape("$($p.ids[0])$($p.ids[1])")) {
        $skipped += "$ime (not in the Windows input list)"
        continue
    }
    # TEKITO's live conversion is a setting (user.db, Japanese and Mix): on for
    # the live profiles, off for the others; the user's values are put back at
    # the end.
    if ($ime -like "tekito*") {
        $want = if ($p.live) { 1 } else { 0 }
        $was = python "$lib\set_live.py" $want
        if ($null -eq $script:liveWas) { $script:liveWas = $was }
        Start-Sleep -Seconds 2
    }
    $env:IMEBENCH_KEYS = $p.keys
    $env:IMEBENCH_LIVE = if ($p.live) { "1" } else { "0" }
    $env:IMEBENCH_KEYS_ONCE = if ($p.once) { "1" } else { "0" }
    $env:IMEBENCH_ENGLISH = if ($p.english) { "1" } else { "0" }
    $env:IMEBENCH_CONVERT_KEY = "0"
    $env:IMEBENCH_COMMIT_WAIT = "$CommitWait"
    $env:IMEBENCH_SWITCH = if ($p.switch) { $p.switch } else { "19" }
    foreach ($s in $Sets) {
        if (-not (Runs-Set $ime $s)) { continue }
        $keys = "$work\${s}_keys.tsv"
        if (-not (Test-Path $keys)) {
            if ($ext -eq ".tsv.gz") {
                $in = [IO.File]::OpenRead("$setDir\$s$ext")
                $gz = New-Object IO.Compression.GZipStream($in, [IO.Compression.CompressionMode]::Decompress)
                $o = [IO.File]::Create($keys); $gz.CopyTo($o); $o.Close(); $gz.Close(); $in.Close()
            } else { Copy-Item "$setDir\$s$ext" $keys }
        }
        # Left context (AJIMEE-Bench): put in the box before the keys are typed.
        $env:IMEBENCH_CONTEXT = if (($Context -or $s -like "*ctx*") -and (Test-Path "$setDir\$s.context.tsv")) { "$setDir\$s.context.tsv" } else { "" }
        $setHash[$s] = (Get-FileHash $keys -Algorithm SHA256).Hash.ToLower()
        $imeInfo[$ime] = Ime-Info $p.ids[0] $p.product
        $out = "$work\real.$ime`__$s.tsv"
        # Probe: three rows first. Japanese that comes out as romaji means the
        # input method is not converting at all (e.g. Meltype without its
        # Meltype.exe running); measuring it would only record the setup.
        if ($kinds[$s] -in $ja) {
            (Start-Process "$K\ImeBench.exe" -ArgumentList $p.ids[0], $p.ids[1], "`"$keys`"", "`"$work\probe.tsv`"", 3 -PassThru).WaitForExit()
            $probe = @(Get-Content "$work\probe.tsv" -Encoding utf8 -ErrorAction SilentlyContinue)
            $romaji = @($probe | Where-Object { ($_ -split "`t")[2] -cmatch "[a-z]{4}" }).Count
            if ($probe.Count -eq 0 -or $romaji -ge 2) {
                $skipped += "$ime/$s (probe: Japanese not converted, $romaji of $($probe.Count) rows as romaji)"
                "$ime $s`: not converting, skipped"
                continue
            }
        }
        $start = Get-Date
        $jobNo++
        $env:IMEBENCH_LABEL = "$ime $s ($jobNo/$jobs)"
        $env:IMEBENCH_BEFORE = "$rowsDone"
        # Waits for ImeBench only: -Wait would also wait for a process the input
        # method starts from it and leaves running (TEKITO's AI).
        (Start-Process "$K\ImeBench.exe" -ArgumentList $p.ids[0], $p.ids[1], "`"$keys`"", "`"$out`"", $Limit -PassThru).WaitForExit()
        $rowsDone += Set-Rows $s
        "{0} {1}: {2:N1} min" -f $ime, $s, ((Get-Date) - $start).TotalMinutes
        if ($Group -eq "heldout") {
            $in = [IO.File]::OpenRead($out); $o = [IO.File]::Create("$run\out\real.$ime`__$s.tsv.gz")
            $gz = New-Object IO.Compression.GZipStream($o, [IO.Compression.CompressionLevel]::Optimal)
            $in.CopyTo($gz); $gz.Close(); $o.Close(); $in.Close()
        } else { Move-Item $out "$run\out\" }
        # When each row was typed, for the check that it was typed at all.
        New-Item -ItemType Directory -Force "$run\times" | Out-Null
        if (Test-Path "$out.times") { Move-Item "$out.times" "$run\times\real.$ime`__$s.tsv" }
        $done += "$ime/$s"
    }
}
if ($null -ne $script:liveWas -and $script:liveWas -ne "") {
    python "$lib\set_live.py" --restore $script:liveWas | Out-Null
}
Remove-Item -Recurse -Force $work
@{ group = $Group; kind = "real-ime"; note = $Note; date = (Get-Date -Format "yyyy-MM-dd HH:mm"); done = $done; skipped = $skipped
   windows = $windows; pc = $pc; imes = $imeInfo; learning = $Learning; sets_sha256 = $setHash
   changed = $Changed; commit_wait_ms = $CommitWait; by = $By
   harness = "ImeBench " + (Get-FileHash "$K\ImeBench.exe").Hash.Substring(0, 12).ToLower() } |
    ConvertTo-Json -Depth 4 | ForEach-Object { Write-Utf8 "$run\meta.json" $_ }
# The hash of every file as measured: the check sees any later edit.
Write-Utf8 "$run\manifest.sha256" @(Get-ChildItem $run -Recurse -File | Where-Object Name -ne "manifest.sha256" | Sort-Object FullName |
    ForEach-Object { "{0}  {1}" -f (Get-FileHash $_.FullName).Hash.ToLower(), $_.FullName.Substring($run.Length + 1).Replace("\", "/") })
if ($skipped) { "skipped: " + ($skipped -join "; ") }
"real-IME outputs in $run; score with: python bench.py score <engine run> --with $run"
