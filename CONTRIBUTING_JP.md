# 参加のしかた

<p><a href="CONTRIBUTING.md">English</a> | <b>日本語</b></p>

## 結果を提出する

計測には、メンテナーと同じ `runner\realime.ps1` を使います。コマンドを実行できる AI アシスタントに任せる場合は、[結果ページの「計測へのご協力」](https://capitata-dev.github.io/ime-benchmark-system/#join)にある AI 向けの説明を渡してください。

1. Releases から `ImeBench.exe` を落として `runner\` に置きます。自分でビルドする方法は README に書いてあります。
2. 計測する IME の行を確認します。

   ```powershell
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -List
   ```

3. 計測します。`-Tests` は、日本語 `ja`、英単語を含む日本語 `mix`（入力モードを切り替えずに英単語を英字で入力できる IME のみ）、英文 `en`（英文をそのまま入力できる IME のみ）から選びます。ライブ変換の結果は、IME のライブ変換を有効にして `-Live` を付けます。数時間を要します。マウスやキーに触れると一時停止します。

   ```powershell
   powershell -ExecutionPolicy Bypass -File runner\realime.ps1 -Tip "<-List の行>" -Name <英小文字と数字> -Tests ja -Learning off
   ```

4. 結果を確認します。

   ```powershell
   python tools\bench.py check results\<結果フォルダ>
   python tools\bench.py score results\<結果フォルダ>
   ```

5. 結果フォルダをそのまま `results/` に入れ、プルリクエストを送ります。[アップロード画面](https://github.com/Capitata-dev/ime-benchmark-system/upload/main/results)に結果フォルダをドラッグするだけでも送れます。説明欄には、IME と版、学習の設定、ライブ変換の有無、既定値から変えた設定を書きます。中のファイルは編集しないでください。
6. 送ると自動で検査が走ります。引っかかった場合は、どの行のどの項目かが表示されます。
7. まだ判定していない出力はメンテナーが判定します。数日かかることもあります。済んだら、結果ページに載ります。

未掲載の IME と、掲載より新しいバージョンの結果を特に募集しています。

### 掲載の条件

- **学習機能**：無効。
- **IME の設定**：既定値。既定値から変更した設定は、プルリクエストに記載してください。
- **ライブ変換**：通常入力は無効、ライブ変換の結果は有効にして計測します。
- **試験**：当該 IME で計測可能な全試験。
- **1 回の計測**：IME 1 種、Windows 環境 1 種、学習設定 1 種。
- **掲載**：同一 IME・同一バージョンの結果が複数ある場合、掲載する結果はメンテナーが選択します。

### 公開される情報とライセンス

- 結果フォルダには、計測日、Windows のバージョン、IME の名称・バージョン・DLL の場所、学習設定、各文の出力が記録されます。ユーザー名は記録されません。結果に付けた名前（`-Name`）と結果フォルダ名は公開されます。
- 提出した結果は、CC BY 4.0 で公開します。

## 提案する

- **判定がおかしい**：`labels.tsv` の該当行を添えて issue を立ててください。
- **新しい文やテストを足したい**：まずは issue で相談を。held-out はメンテナーが作るので、新しい文は次の公開セットに入ります。
- **採点方法を変えたい**：理由を書いて issue を立ててください。変えるときは公開の場で議論し、README にも残します。

## コード

`runner/` と `tools/` へのプルリクエストは大歓迎です。公開済みの結果の点数が変わる場合は、理由も書いてください。
