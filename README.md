# Local Cloud Lab - C# ASP.NET Core MVP

AWS-inspired local cloud learning simulator, rebuilt in C# / ASP.NET Core MVC (.NET 8).

[拡張機能の操作・バックアップ手順](docs/stages-04-15.md)
[取扱・起動ガイド](取扱説明書.md) | [SSHの操作方法](操作説明書.md#ssh接続) | [クラス構成図](クラス構成図.md) | [SSH実装の作業引き継ぎ](docs/ssh-host-key-implementation-handoff.md)

## Included
- Demo login/logout and session guard
- AWS-style cloud console layout
- Dashboard
- VPC / Subnet / Security Group creation
- Instance launch, details, Start / Stop / Reboot / Terminate
- Localhost-only SSH connection with per-Instance persistent host keys
- Simulated private/public IPs
- Browser simulated CLI
- Package/service/file simulations
- Activity log
- Learning challenge

## Run on Windows
1. Install .NET 8 SDK.
2. Open the `LocalCloudLab` folder in Visual Studio / VS Code.
3. Run `dotnet restore`.
4. Run `dotnet run`.
5. Open the localhost URL shown in the terminal.
6. Login: `admin` / `admin` (MVP accepts any non-empty values).

## Windows x64 配布版

配布用フォルダーを作成するには、.NET 8 SDK がある開発PCでリポジトリのルートから実行します。

```powershell
dotnet publish .\LocalCloudLab.csproj -c Release -r win-x64 --self-contained true -p:PublishProfile=FolderProfile
```

出力先は `artifacts\publish\win-x64` です。単一EXEではなく、`LocalCloudLab.exe` と依存ファイルを含むフォルダー形式です。配布先PCには.NET Runtimeの別途インストールは不要です。フォルダー全体を配布し、`Start-LocalCloudLab.ps1` を実行してください。PowerShellの実行ポリシーによりスクリプトを起動できない場合は、PowerShellから `powershell -ExecutionPolicy Bypass -File .\Start-LocalCloudLab.ps1` を実行します。Web画面は `http://127.0.0.1:51920` で開き、HTTPSや外部ネットワーク向け待受は使用しません。SSHも従来どおり127.0.0.1限定です。

起動スクリプトは配布フォルダー内に `App_Data` と `App_Data\ssh-host-keys` を作ります。SQLite DBは `App_Data\localcloudlab.db`、Instance別SSHホスト秘密鍵は `App_Data\ssh-host-keys` に保存されます。DB Migrationは通常の初回起動時に適用されます。既存の開発用DBや秘密鍵はpublish出力へ同梱されません。配布後は `App_Data` をInstance情報・CLI履歴・秘密鍵を含む機密データとして扱い、配布フォルダーをアクセス制御されたローカルディスク上に保管してください。配布物の実行中はコンソールウィンドウを閉じず、終了するにはCtrl+Cを押します。

## 仮想 Web サーバーの公開手順
1. VPC、Subnet、Security Group を作成します。ネットワーク画面の **Internet Gateways / Route Tables / Subnet Associations** で IGW を作成して VPC に Attach します。Route Table を作成（または VPC の `main` を選択）し、`0.0.0.0/0` → その IGW の Route を追加して Subnet を Associate します。ここで初めて Subnet 表示が Public に変わります。各テーブルの VPC CIDR → `local` は削除できません。
2. Instances で同じ VPC の Subnet と Security Group を選び、Public IP を Auto にして起動します。Private IP は Subnet 内の未使用アドレスから割り当てられます。Private Subnet または Public IP が None の場合、外部からは接続できません。
3. Instance 詳細の Connect CLI で、順に `sudo dnf install httpd`、`sudo systemctl start httpd`、`echo '<h1>Hello Cloud</h1>' > /var/www/html/index.html` を実行します。`curl localhost` は Instance 内部の確認で、外部からの到達性には依存しません。
4. Open Web Page を押すと、まだ拒否されている条件と理由が表示されます。Security Groups → 対象グループの Inbound Rules で、HTTP と Source `203.0.113.10/32` を追加してください。これはブラウザーの仮想接続元だけを許可する設定です。`0.0.0.0/0` は仮想 IPv4 の全接続元を許可します。
5. 再度 Open Web Page を開くと見出しが表示されます。ルールを削除したり httpd を停止したりして、結果の変化を確認できます。SSH・HTTPS・Custom TCP も登録できますが、このボタンは TCP/80 だけを使用します。Browser CLI は SSH ではなく管理コンソールです。

公開はローカルアプリ内のシミュレーションです。HTML は静的プレビュー（基本的な見出し・段落・表など）として表示し、スクリプト、外部リソース、リンク、属性は有効化しません。実 PC のポートは開放しません。

## SQLite への保存と再起動
Stage 3: **Load Balancing** で公開経路のある Subnet とクライアント `203.0.113.10` の TCP/80 を許可する SG を選び、ALB を作成します。同じ VPC に HTTP/80 Target Group を作成し、Web サーバーを登録して Listener の既定グループに指定します。Target の SG では ALB Subnet の仮想送信元（ネットワークアドレス + 1）を許可してください。Target は Public IP 不要ですが、local Route のあるテーブルへの Association が必要です。Health Check の Path は仮想 `/var/www/html` 配下、`/` は `index.html` です。画面は指定間隔で状態を更新し、**Send HTTP request** は最新状態で Healthy な Target だけを巡回します。応答元と直近100件の Access Log を確認できます。DNS名は仮想識別名で、外部の名前解決は行いません。

Stage 2: Routing → **NAT Gateways / Elastic IPs / Network ACLs** で Elastic IP を確保し、IGW 経路のある Subnet に NAT を作成します。Private Subnet の Route Table に `0.0.0.0/0 → nat-…` を追加すると、Browser CLI の `curl internet.test` が変換後の EIP を返します。外部への実通信は行いません。NAT 経路だけでは Private Instance の Web は公開されません。EIP は単一の NAT または Instance のみが使用できます。Instance から解除すると Public IP は未割当になります。

ACL は Subnet ごと・方向ごとに小さい番号から最初の一致を適用します。ルールがない方向は従来どおり許可、設定済み方向の不一致は拒否です。HTTP は TCP/80、応答先は仮想クライアントポート49152として往復を評価します。
旧 DB は追加 Migration `VpcInternetRouting` で更新されます。旧 Public Subnet には IGW と経路・Association を補い、旧 Private Subnet は外部到達不可のままです。新規 Subnet は関連付けなしで開始します。Association の変更は前の関連付けを置き換えます。IGW を削除するには参照する Route をすべて削除してから Detach してください。
`dotnet run` の初回起動で `App_Data/localcloudlab.db`（アプリのコンテンツルート基準）を作成し、Migration と初期 VPC・Subnet・Security Group を適用します。以後は同じファイルを開きます。構成・Instance・仮想ファイル・CLI 履歴・ログは操作ごとに保存されるため、終了前の保存操作は不要です。再起動後は再ログインしてください。ユーザー名は保存しますが、デモ認証のパスワードやログインセッションは保存しません。旧メモリ版ですでに消失した状態は復元できません。

別の DB を使用するには起動前に PowerShell で `$env:Lab__DatabasePath = 'C:\Labs\private.db'` を設定します。バックアップ時はアプリを停止して DB と同じディレクトリの付随ファイルごとコピーしてください。DB には仮想ファイルや入力したコマンドも含まれるため共有しないでください。

開発時は `dotnet tool restore` で Migration ツールを復元できます。`dotnet test` は一時 SQLite DB で制約・再オープンを検証します。さらに `dotnet build` の後に `node tests/restart-smoke.mjs`（Node 22 以上）を実行すると、一時 DB と独立したアプリプロセスで停止・再起動を検証します。通常の DB は変更しません。
