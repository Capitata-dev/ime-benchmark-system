<p align="center">
  <img src="assets/logotext.svg" alt="IME精度測定 IME Benchmark system" width="560">
</p>

<p align="center">
  Windows の日本語入力（IME）の精度を測るオープンなベンチマークです。<br>
  日本語、英文、英単語を含む日本語を、すべての IME に同じ手順で入力して比較します。<br>
  出力も判定も全部公開しています。
</p>

<p align="center">
  <a href="https://capitata-dev.github.io/ime-benchmark-system/"><img src="assets/results-banner.ja.svg" alt="結果を見る" width="560"></a>
</p>

<p align="center">
  <a href="README.md">English</a> ·
  <a href="#計測方法">計測方法</a> ·
  <a href="#結果ページ">結果ページ</a> ·
  <a href="#結果の共有">結果の共有</a> ·
  <a href="#方針">方針</a> ·
  <a href="https://capitata.dev">capitata.dev</a>
</p>

計測アプリ（`runner/ImeBench.exe`）は、文ごとのローマ字を自分の入力欄に打ち込み、モードに合わせて確定して、入った文字を記録します。確定は Space のあと Enter か、Enter だけ。IME の中身には触らず、どの IME が動いているかを読むだけなので、TSF 対応の IME なら何でも測れます。

試験は次の 3 区分に分け、各区分を入力できる IME 間で比較します。区分をまたいだ合算は行いません。ライブ変換を有効にした結果は、通常入力の結果と分けて載せます。ライブ変換は、打ち終わりから約 0.45 秒後に確定します（全 IME 共通）。

順位の対象は、既定の設定で計測した結果です。確定までの時間を延ばした結果は、標準の結果と同じ行に、時間とともに併記します（順位の対象外）。設定を変更した結果は、「自由設定」として分けて掲載します。

- **日本語**：区切らずに打ったローマ字
- **英単語を含む日本語**：英単語の前後を空白で区切る -SP と、区切らない -RUN。入力モードを切り替えずに英単語を英字で入力できる IME のみ
- **英文**：英文をそのまま入力

## セット

いまのセットは c3 です（`sets/c3_*.tsv`）。打ち間違いは、どのセットでも 1 文に 1 か所までです。

| テスト | 内容 | 数 |
|---|---|---|
| JA-A / JA-B / JA-C | 日本語。紛れが少ない文／中程度の文／多い文（固有名詞、専門用語、数字） | 300 / 298 / 298 |
| JA-SLIP | JA-A〜C から選んだ文に、打ち間違いを 1 か所 | 300 |
| JA-CTX | 前の文を見ないと決まらない文。前の文を入力欄に入れてから打つ（前の文が IME に届くのは計測アプリ v0.4.0 から） | 200 |
| POST-JA / POST-JA-SLIP | SNS の投稿のような文章（打ち間違いなし／文ごとに 1 か所まで） | 各 100 件（203 文） |
| MIX-A / MIX-B / MIX-C（-SP / -RUN） | 英単語混在。紛れが少ない文／中程度の文／多い文（製品名、略語など） | 148 / 147 / 150 |
| MIX-SLIP（-SP / -RUN） | 英単語混在の文に打ち間違いを 1 か所（日本語の部分と英単語に半分ずつ） | 296 |
| POST-MIX / POST-MIX-SLIP（-SP / -RUN） | 英単語混在の投稿（打ち間違いなし／あり） | 各 99 件（198 文） |
| EN / EN-SLIP | 英文（打ち間違いなし／1 か所） | 各 300 |
| POST-EN / POST-EN-SLIP | 英語の投稿（打ち間違いなし／1 か所） | 各 100 件 |
| AJIMEE | AJIMEE-Bench の全問。中身はそのままで、ローマ字のキーだけ追加 | 200 |
| MOZC | Mozc の評価データのうち、変換結果が 1 つに決まる行 | 296 |

- 英単語混在のセットは、空白で区切る打ち方（-SP、`c3_mix*.tsv`）と区切らない打ち方（-RUN、`c3_mix*run.tsv`）で用意しています。英語の部分でモードを切り替えて打つセット（`c3_mix*2.tsv`。「|」の位置で切り替え）もありますが、結果ページには載せていません。
- 数は採点に使う文の数です。キーがまったく同じ行は 1 回だけ数えます。投稿は文ごとに打って採点します。
- 各文の紛れの多さと用途（チャット、仕事の連絡、人名・地名、数字、技術用語、日常）は `sets/c3_meta.tsv` にあります。
- AJIMEE は azooKey/AJIMEE-Bench（CC BY-SA 3.0）、MOZC は google/mozc（BSD-3-Clause）から作っています。ほかは本ベンチマークで作った文です。

文は Claude Sonnet 5.5 が新しく書いたもので、既存のコーパスは使っていません。JA-CTX は Claude Opus 5.5 が書きました。読みは Claude Opus 5.5 が全部見直し、ローマ字のキーと合うかをスクリプトで確かめています。書くときの指示と元の文は `sources/c3/` にあります。

**前のセット**：c3 より前のセット（JA、JA-SLIP、MIX-SP、MIX-RUN など。打ち間違いは 2 か所）と、それで測った結果は、そのまま残しています。held-out として使っていた c1 と c2 は、中身を `heldout/c1/`、`heldout/c2/` に公開しました。`heldout/c1_commitments.txt`、`heldout/c2_commitments.txt` のハッシュと照合できます。

## 判定

意図した文と違う出力でも、間違いとは限りません。「後で」と「あとで」は同じ文ですし、短い文なら同音異義語でも自然に読めることがあります。そこで違う出力は、言語モデルに文全体を読ませて判定しています。見せるのは意図した文と出力だけで、IME 名は伏せます（`JUDGE.md`）。

- **A**：言葉は同じで、表記だけ違う（漢字とかな、送りがな、全角と半角、大文字と小文字）
- **B**：言葉は違うが、文として自然に読める（前の文がないセットは、その文だけで読む）
- **C**：読めば気づく誤り（固有名詞や数字の誤りを含む）

数字の書き方（漢数字と算用数字、桁区切り）の違いは、判定の前にそろえます。「三月十五日」と「3月15日」は完全一致です。

判定は（意図した文、出力）の組ごとに 1 回だけ。結果は `labels.tsv` にあります。同じ 200 件を Claude Opus 5.5 と Claude Sonnet 5.5 に判定させたところ、98.5% が一致しました（Cohen's kappa 0.94）。ふだんの判定は Sonnet です。

## 指標

- **文**：完全一致率、**fair %**（完全一致と A の合計）、+B %、文字誤り率（CER）。どれも 95% 信頼区間（Wilson）付き
- **AJIMEE**：AJIMEE-Bench 公式の acc@1 と MinCER
- **投稿**：全体が正しい投稿の割合、**投稿 1 件あたりの直す箇所の数**、CER
- **英語**：正しい文の割合、直せた打ち間違いの数、正しかったのに変えてしまった単語の数
- **比較**：同じ文で 2 つの IME を比べる McNemar 検定（正確検定）。p ≥ 0.05 なら差なし

## 計測方法

1. Releases から `ImeBench.exe` を落として `runner\` に置きます。自分でビルドするなら、次を一度実行するだけです。コンパイラは Windows に最初から入っています。

   ```powershell
   & "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" -nologo -target:winexe -win32icon:runner\icon\app.ico -r:System.Drawing.dll -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationFramework.dll" -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\PresentationCore.dll" -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsBase.dll" -r:"$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\WPF\WindowsFormsIntegration.dll" -r:System.Xaml.dll -out:runner\ImeBench.exe runner\ImeBench.cs runner\ImeBenchApp.cs
   ```

2. `runner\ImeBench.exe` を起動し、入力欄をクリックします。Win+Space などで、計測する IME とモードに切り替えます。
3. 試験、モード、学習の ON/OFF、IME の設定（既定値か変更ありか）を選び、**計測開始** を押します。**全試験を計測** を押すと、すべての試験を続けて計測します。設定を変更した場合は「変更した設定」に項目名と値を記入します（「自由設定」に掲載）。「確定までの時間」は延長できます（標準は 0.45 秒）。最初の 3 文がローマ字のままの場合は、計測を中止して知らせます。

計測中は、残りの文の数と残り時間が出ます。マウスかキーに触ると一時停止し、5 秒止まると続きから再開します。触っている間に打っていた文は、最初から打ち直します。途中で別の IME に切り替わった場合は、元の IME に戻すまで一時停止します。

画面は日本語と英語で切り替えられます。結果は `results/<日時>-<名前>-<モード>/` に入ります。

- `out/`：出力
- `meta.json`：Windows のビルド、PC（CPU、GPU、メモリ、電源）、IME の DLL とバージョン、モード、学習の設定、変更した設定、確定までの時間、セットの SHA-256、アプリのハッシュ
- `times/`：文ごとの打ち始めと打ち終わりの時刻
- `manifest.sha256`：全ファイルのハッシュ

確認と採点はこの 2 行です。

```powershell
python tools\bench.py check results\<結果フォルダ>
python tools\bench.py score results\<結果フォルダ>
```

`runner\realime.ps1` は、画面を使わず、複数の試験をまとめて計測するスクリプトです。手順は [CONTRIBUTING_JP.md](CONTRIBUTING_JP.md) にあります。

## 結果ページ

push するたびに、`tools/site.py` が[結果ページ](https://capitata-dev.github.io/ime-benchmark-system/)（GitHub Pages、日本語と英語）を作り直します。

- 通常入力とライブ変換の結果。それぞれ別のページで、モードの種類と区分ごとの正解率を、95% 信頼区間と 1 位との差の有無とともに掲載
- IME 別のページ。対応状況と順位、試験ごとの正解率（他の IME との比較）、その IME のみが誤った文
- 試験別のページ。正解率、文ごとの出力、McNemar 検定
- 計測方法と計測条件（バージョン、変換エンジン、計測期間）、詳細分析

`--pdf` を付けると、Chrome か Edge で A4 縦の PDF を作ります。

| PDF | 中身 |
|---|---|
| `report-summary.ja.pdf` | 要約 |
| `report-full.ja.pdf` | 要約と全試験の詳細 |
| `report.<IME>.ja.pdf` | IME ごとの結果 |

英語版は `.en.pdf` です。どれも計測の日時と環境を載せています。

## 結果の引用

記事、SNS、製品紹介などで結果を引用する際は、[結果に関する注意事項](https://capitata-dev.github.io/ime-benchmark-system/#note)へのリンクの併記、または注意事項の文章の転載を強く推奨します（必須ではありません）。一部のみの転載でも構いません。転載用の Markdown は [LIMITS_JP.md](LIMITS_JP.md)（CC0 1.0）です。正解率は、IME の使いやすさや総合的な優劣を示すものではありません。

IME のバージョンと計測時期の併記も推奨します。バージョン、PC の性能、条件が異なると、結果も異なります。

記載例：

```text
出典：IME精度測定（IME 名 バージョン、計測時期）
https://capitata-dev.github.io/ime-benchmark-system/
結果に関する注意事項：https://capitata-dev.github.io/ime-benchmark-system/#note
```

## 結果の共有

手順は [CONTRIBUTING_JP.md](CONTRIBUTING_JP.md) にまとめました。

大まかには、測った結果フォルダを手を加えずに `results/` に入れ、プルリクエストを送るだけです。アプリの **結果を提出** を押すと、手順が出て、GitHub のアップロード画面が開きます。GitHub Actions が中身を検査し、生の出力から採点し直します。検査するのは、セットの全行が 1 回ずつあるか、セットのハッシュが合うか、必要な情報がそろっているか。公開している版のアプリで測ったか、計測のあとにファイルが書き換えられていないか、各文が実際に打てる時間をかけて打たれたかも確かめます。提出された点数は使いません。

まだ判定していない出力は、メンテナーが判定して `labels.tsv` に足します。

## 計測協力

計測結果をご提出いただいた方々です。ありがとうございます。

- [ulong32](https://github.com/ulong32)：Mozkey 1.4.0

## 今後の予定

- 直す手間を、正解にするまでの追加のキー数で出す
- 入力中に見えるライブ変換の評価

## 方針

IME精度測定は、TEKITO という IME を開発している Capitata が作っています。測られる側が作ったベンチマークを、そのまま信用してもらえるとは考えていません。だから、誰でも確かめられる形にしました。

- **TEKITO の宣伝のためのものではありません。** TEKITO が負けた結果も、ここで見つかった TEKITO の不具合も載せます。
- **テストに合わせた調整はしません。** TEKITO の開発には、このベンチマークとは別のテストを使っています。このベンチマークの評価も、TEKITO の開発とは別に行っています。
- **条件はどの IME も同じです。** TEKITO も含め、同じプログラムで同じキーを打ちます。測るのは公開済みの版だけで、比較に使うのもその結果だけです。設定を変更した結果は、「自由設定」として別の順位に分けます。
- **全部公開しています。** コード、セット、生の出力、判定。誰でも全結果を採点し直せます。
- **参加は誰でも歓迎します。** 結果の提出も、セットや計測方法の提案も、プルリクエストで受け付けます。採点方法を変えるときは、理由を書いたうえで公開の場で変えます。

## ライセンス

コード（`runner/`、`tools/`、`.github/`）のライセンスは Apache License 2.0（[LICENSE](LICENSE)）です。データはそれぞれのライセンスに従います。

| データ | ライセンス |
|---|---|
| `sets/ajimee.*` | CC BY-SA 3.0。azooKey/AJIMEE-Bench（コミット 401666cd）。日本語 Wikipedia 入力誤りデータセット v2 に基づく。ローマ字のキーを追加 |
| `sets/mozc.tsv` | BSD-3-Clause（[LICENSES/mozc.txt](LICENSES/mozc.txt)）。google/mozc の `evaluation.tsv`（コミット b9c3fcbd）。ローマ字のキーを追加 |
| 本ベンチマークで作った文（`sets/`、`heldout/`、`sources/`）、`results/`、`labels.tsv` | CC BY 4.0 |
| `LIMITS.md`、`LIMITS_JP.md` | [CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/) |
| `assets/`、`runner/icon/`（ロゴ、アイコン） | 権利は Capitata にあります |

ロゴの文字は [851ゴチカクット](https://pm85122.onamae.jp/851Gkktt.html)（「試」）と [f.k 機械彫刻](https://font.kim/)（「IME精度測定」）をアウトライン化したものです。

IME精度測定は [Capitata](https://capitata.dev) が開発しています。

<p align="center">
  <a href="https://capitata.dev">
    <picture>
      <source media="(prefers-color-scheme: dark)" srcset="assets/capitata-dark.png">
      <img src="assets/capitata-light.png" alt="Capitata" width="160">
    </picture>
  </a>
</p>
