---
description: Unity プロジェクトの名前（productName・ソリューション名・README など）を変更し、フォルダ名の変更手順を案内する
---

# rename-project: プロジェクト名の変更

すでに作業中のプロジェクトの名前を変える。テンプレートからの初期化は `/new-project` を使う。

## 手順

1. 現在の名前を `ProjectSettings/ProjectSettings.asset` の `productName:` から読み取る（以下 `<旧名>`）

2. ユーザーに聞く（引数で新しい名前が渡されていれば 1 つ目は聞かない）:
   - **新しいプロジェクト名**（以下 `<新名>`）。フォルダ名・`.slnx` 名にもなるため、空白や日本語を含まない英数字の PascalCase を勧める（例: `GoblinDefense`）
   - **アプリケーション ID（`applicationIdentifier`）も変えるか**。テンプレートの既定値（`com.Unity-Technologies.com.unity.template...`）のままなら `com.<会社名>.<新名>` に変えることを勧める。ストア公開済みのアプリでは変えると別アプリ扱いになるので変えない

3. `<旧名>` が出てくる箇所を洗い出す。`Library/` `Temp/` `Logs/` `obj/` `UserSettings/` `Packages/` と `*.csproj` `*.slnx` は Unity の生成物なので対象外:

   ```bash
   git grep -n "<旧名>"
   ```

   代表的な箇所と変更内容:

   | ファイル | 変更内容 |
   |---|---|
   | `ProjectSettings/ProjectSettings.asset` | `productName` / `metroPackageName` / `metroApplicationDescription` を `<新名>` に。2 で決めた場合は `applicationIdentifier` の Android / Standalone / iPhone も |
   | `.vscode/settings.json` | `dotnet.defaultSolution` を `<新名>.slnx` に |
   | `README.md` | 1 行目の `# <旧名>` を `# <新名>` に |
   | `Assets/Scripts/**` | `[CreateAssetMenu(menuName = "<旧名>/...")]` などのメニュー名 |
   | `docs/**` | メニュー名など、コードの変更に合わせた記述 |
   | `CLAUDE.md` と `AGENTS.md` | プロジェクト名や `<旧名>.slnx` への言及（2 つは同じ内容に保つ） |

   上の表にない箇所が見つかったら、意味を確認してから変える（キャラクター名など、たまたま同じ語が使われているだけの箇所は変えない）

4. `.cs` を変えた場合は `dotnet format <csproj> --verify-no-changes --no-restore` で規約を確認する

5. 変更をコミットする（メッセージ例: `プロジェクト名を <旧名> から <新名> に変更する`）

6. Claude Code のメモリを引き継ぐ。メモリはプロジェクトのフォルダのパスごとに `~/.claude/projects/<パスを変換した名前>/memory/` に保存されるので、フォルダ名を変えると読まれなくなる。今のメモリのディレクトリ名の `<旧名>` を `<新名>` に置き換えた名前のディレクトリへコピーしておく（旧ディレクトリは残す）:

   ```bash
   ls ~/.claude/projects | grep "<旧名>"
   cp -r ~/.claude/projects/<旧ディレクトリ名> ~/.claude/projects/<新ディレクトリ名>
   ```

   フォルダ名を変えない（7 をやらない）とユーザーが答えた場合はこの手順は不要

7. ユーザーに手作業でやってもらうことを伝える（Claude Code が動いているフォルダ自体は変えられないため）:
   1. Unity Editor・Unity Hub・VS Code（Claude Code を含む）をすべて閉じる
   2. プロジェクトのフォルダ名を `<旧名>` から `<新名>` に変える（OneDrive 配下では同期が終わってから）
   3. Unity Hub の Projects で旧パスの項目を一覧から外し、Add → Add project from disk で新しいフォルダを追加する
   4. Unity でプロジェクトを開くと `<新名>.slnx` と csproj が作り直される。フォルダに `<旧名>.slnx` が残っていれば削除してよい
   5. Project ウィンドウで `Assets/Scripts` を右クリック → **Reimport** する。フォルダを移した後は Library 内のスクリプトとクラスの対応が切れることがあり、コンパイルは通っているのにシーン上のスクリプトが Missing になる（コンソールに `The referenced script (Unknown) on this Behaviour is missing!` が出て、Main を Play してもユニットが出ない）。再インポートで直る
   6. Test Runner で PlayMode テストを Run All し、全件通ることを確かめる（Missing が残っていると Main 系のテストが失敗する）
   7. 新しいフォルダを VS Code で開き直す

   Claude がフォルダ名の変更後のセッションで Editor に接続できる場合は、5・6 を代わりに行ってよい（`AssetDatabase.ImportAsset("Assets/Scripts", ImportAssetOptions.ForceUpdate | ImportAssetOptions.ImportRecursive)` を eval で実行し、`MonoScript.GetClass()` が null でないことを確かめてから PlayMode テストを実行する）

8. 完了後、ユーザーに以下を伝える:
   - 変更したファイルの一覧
   - `productName` を変えたため、PlayerPrefs（オプションの音量設定）と `Application.persistentDataPath` の保存先が変わり、エディタ・ビルドとも保存済みの設定は初期値に戻る
   - Git のリモートリポジトリ名も合わせたい場合は GitHub 側でリネームし、`git remote set-url origin <新URL>` を実行する（リモートが無ければ不要）
