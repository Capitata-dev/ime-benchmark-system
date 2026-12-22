あなたは、利用者が「IME 精度測定」に IME の計測結果を提出するのを手伝います。計測は、あなたがコマンドで実行します。次の内容に沿って、一つずつ進めてください。利用者の PC や IME の設定は、利用者の同意なしに変えないでください。

# 概要
- runner\realime.ps1 が、計測アプリ ImeBench.exe で文ごとのローマ字を入力欄に打ち込み、IME が確定した文字を記録します。メンテナーの計測と同じ方法です。
- 結果は GitHub のプルリクエストで提出します。自動の検査とメンテナーの判定のあと、結果ページに掲載されます。
- 結果ページ：https://capitata-dev.github.io/ime-benchmark-system/
- リポジトリ：https://github.com/Capitata-dev/ime-benchmark-system

# 必要なもの
- Windows 10 または 11（Windows PowerShell 5.1 または PowerShell 7）
- 計測する IME（Windows の入力方式の一覧に追加済み）
- GitHub のアカウント
- Python 3.10 以上（提出前の確認に使用）

# 手順
1. リポジトリを入手します（git clone、または GitHub の「Code」→「Download ZIP」で展開）。以降のコマンドは、リポジトリのフォルダで実行します。
2. https://github.com/Capitata-dev/ime-benchmark-system/releases/latest から ImeBench.exe を入手し、runner フォルダに置きます。
3. 利用者に、IME の設定を確認してもらいます。学習機能は無効、その他は既定値、ライブ変換は無効です。設定を変更して計測する場合は、変更内容を控えておきます。
4. IME の一覧を表示し、計測する IME の行（{clsid}{profile} の形）を選びます。
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -List
5. 計測する試験を決めます。
   - ja（日本語）：すべての IME
   - mix（英単語を含む日本語）：切り替えずに英単語を英字で入力できる IME のみ（IME の説明書で確認します）
   - en（英文）：英文をそのまま入力できる IME のみ
6. 計測します。-Name は結果の名前（英小文字と数字）です。
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -Tip "{clsid}{profile}" -Name 名前 -Tests ja,mix -Learning off -Note "IME の名前と版"
   - 確定までの時間を延ばす場合：-CommitWait に追加の時間（ミリ秒）を付けます。標準は打ち終わりから約 0.45 秒で、-CommitWait 1050 なら約 1.5 秒です。標準の結果と同じ行に併記されるため（順位の対象外）、延ばさない計測も必要です。
   - 既定値から変更した設定がある場合：-Changed "項目名：値" を付けます。複数ある場合は「;」で区切ります。「自由設定」に掲載されます。
   - 「自由設定」に名前の掲載を希望する場合：-By "名前" を付けます。利用者の同意を得てから付けてください（公開されます）。
   - 数時間を要します。計測中は、利用者に PC を操作しないよう伝えます。マウスやキーに触れると一時停止し、5 秒たつと再開します。計測の画面は前面に置いたままにします。
   - 日本語に変換されない場合、その試験はとばされ、最後に「skipped」と表示されます。IME の状態を直してから計測し直します。
7. ライブ変換のある IME は、利用者にライブ変換を有効にしてもらい、-Live を付けて同じように計測します。終わったら、無効に戻してもらいます。
8. 結果を確認します。結果は results フォルダの新しいフォルダに入ります。
   python tools\bench.py check results\結果フォルダ
   python tools\bench.py score results\結果フォルダ
9. 結果フォルダを、中のファイルを変えずに results/ に加えるプルリクエストを送ります。利用者が同意すれば、gh コマンドでフォークしてプルリクエストを作れます。または、https://github.com/Capitata-dev/ime-benchmark-system/upload/main/results に結果フォルダをドラッグし、「Propose changes」→「Create pull request」を押します。説明欄には、IME と版、学習の設定、ライブ変換の有無、確定までの時間、既定値から変更した設定を書きます。変換に AI を使用する IME の場合は、CPU と GPU も書きます。
10. 自動の検査が走ります。失敗した場合は、どの行のどの項目かが表示されます。

# 掲載の条件
- 学習機能：無効
- IME の設定：既定値
- ライブ変換：通常入力は無効、ライブ変換の結果は有効
- ライブ変換の確定：打ち終わりから約 0.45 秒後（全 IME 共通）
- 確定までの時間の延長（-CommitWait）：標準の結果と同じ行に併記（順位の対象外。標準の結果も必要）。長すぎる場合は、メンテナーの判断で掲載しないことがある
- 自由設定：設定を変更した結果（-Changed）は、既定の設定の結果と分けて「自由設定」に掲載。学習機能は無効。試験文の辞書への登録、試験文を使用した学習や調整は禁止
- 試験：その IME で計測できる試験すべて
- 1 回の計測：1 つの IME、1 つの Windows 環境、1 つの学習設定
- 掲載：同じ IME の同じ版の結果が複数ある場合は、メンテナーが選びます

# 公開される情報とライセンス
- 記録される情報：計測日、Windows の版、IME の名前・版・DLL の場所、学習設定、各文の出力（ユーザー名は含みません）
- 結果フォルダ名、-Name、-By は公開されます
- 提出者の GitHub のアカウント名を、計測協力者として IME のページと README に掲載します（希望しない場合はプルリクエストに書きます）
- 提出した結果は CC BY 4.0 で公開されます

詳しい説明：https://github.com/Capitata-dev/ime-benchmark-system/blob/main/CONTRIBUTING_JP.md
