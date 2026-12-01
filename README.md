# DS4Windows

Like those other DS4 tools, but sexier.

DS4Windows is an extract anywhere program that allows you to get the best
DualShock 4 experience on your PC. By emulating an Xbox 360 controller, many
more games are accessible. Other input controllers are also supported including the
DualSense, Switch Pro, and Xbox controllers (**first party hardware only**; Xbox input is off by default and can be turned on in Settings). DS3 and Joy-Con support was removed in 4.3.x.

This project is a fork of the work of Jays2Kings and Ryochan7. It adds various new features like switch 
[debouncing](https://www.ganssle.com/debouncing.pdf), and a tool that helps to fix stick drift. (The DS3 pitch and roll simulation, a work of [sunnyqeen](https://github.com/sunnyqeen), was removed together with DS3 support.)

![DS4Windows Preview](https://raw.githubusercontent.com/Ryochan7/DS4Windows/jay/ds4winwpf_screen_20200412.png)

## About this fork

I've made this fork because some of the buttons on my controller started bouncing. Normally I would just add a
feature that would fix my problem, make a pull request to the original repo and forget about the project. 
The issue here is that Ryochan7 stopped maintaining the original project, so I decided to make slight 
modifications to the code that detects if the installed version is up-to-date, so it now pulls version info from my 
repo. This way if you install my version, you don't get the annoying popup saying your version is outdated. If there 
are any feature requests, I'm more than happy to at least look at them and assess whether I could add them.

## License

DS4Windows is licensed under the terms of the GNU General Public License version 3.
You can find a copy of the terms and conditions of that license at
[https://www.gnu.org/licenses/gpl-3.0.txt](https://www.gnu.org/licenses/gpl-3.0.txt). The license is also
available in this source code from the COPYING file.

## Downloads

- **[Main builds of DS4Windows](https://github.com/gwin7ok/DS4Windows/releases)**

## Install

You can install DS4Windows by downloading it from [releases](https://github.com/gwin7ok/DS4Windows/releases) and place it to your preferred place.

Alternatively, you can install [`ds4windows`](https://scoop.sh/#/apps?q=ds4windows&o=true&id=c8b519fcb06da6bb014569fd0a07521839ec5425) via [Scoop](https://scoop.sh/).

Alternatively, you can download [`ds4w.bat`](https://raw.githubusercontent.com/gwin7ok/DS4Windows/refs/heads/master/ds4w.bat) file and execute it. It will open a window that downloads and places the program in `%LOCALAPPDATA%\DS4Windows` and creates a desktop shortcut to the executable.

## Requirements

- Windows 10 or newer (Thanks Microsoft)
- Microsoft .NET 8.0 Desktop Runtime (x64). Download the x64 runtime from Microsoft's site.
- Visual C++ 2015-2022 Redistributable (x64). Download the x64 redistributable from Microsoft.
- [ViGEmBus](https://vigem.org/) driver (DS4Windows will install it for you)
- **Sony** DualShock 4 or other supported controller
- Connection method:
  - Micro USB cable
  - [Sony Wireless Adapter](https://www.amazon.com/gp/product/B01KYVLKG2)
  - Bluetooth 4.0 (via an
  [adapter like this](https://www.newegg.com/Product/Product.aspx?Item=N82E16833166126)
  or built in pc). Only use of Microsoft BT stack is supported. CSR BT stack is
  confirmed to not work with the DS4 even though some CSR adapters work fine
  using Microsoft BT stack. Toshiba's adapters currently do not work.
  *Disabling 'Enable output data' in the controller profile settings might help with latency issues, but will disable lightbar and rumble support.*
- Disable **PlayStation Configuration Support** and
**Xbox Configuration Support** options in Steam

## Modifications in This Fork (gwin7ok)
This fork's executable is configured to always run with administrator privileges via its application manifest (the manifest requests `requireAdministrator`).

このフォークでは実行ファイルのアプリケーションマニフェストにより、常に管理者権限での起動を前提とする設計に変更されています。インストール、ログ出力、および設定保存は管理者コンテキストを前提とします。

The detailed history of changes for this fork has been moved to `CHANGELOG.md`.

### Version 4.0.0
4.0.0 is a major release: the internal architecture was rebuilt on dependency injection, and the Controls and Special Actions tabs now share one assignment editor (Switch Mode for every assignment, SA Extras, a Duplicate button, and a "Reset all to Default" button). The "360 Steering Wheel" emulation and the XboxGameDVR special action were removed.
**Please back up your profile folder before updating**, because profiles saved by 4.0.0 may not be readable by 3.x. See [CHANGELOG.md](./CHANGELOG.md) for details.

4.0.0 では内部構造を DI（依存性注入）ベースに全面的に作り直し、Controls タブと Special Actions タブの割り当て画面を統一しました。「360 Steering Wheel」と XboxGameDVR は廃止されました。**更新前にプロファイルのバックアップを取ってください**（4.0.0 で保存したプロファイルは 3.x で読めない場合があります）。

Please see [CHANGELOG.md](./CHANGELOG.md) for versioned release notes and details. Visit the Releases page for the latest build.

_This README retains a short pointer — full changelog entries are maintained in `CHANGELOG.md`._

## Installation Guide / 導入ガイド

- See the installation and setup guide: [Installation Guide (Japanese)](導入ガイド.md)
- インストール手順と初回セットアップは次のガイドを参照してください: [導入ガイド](導入ガイド.md)

## Screenshots / スクリーンショット

- See the screenshots of each screen: [Screenshots](docs-forDIMG/imageshot/imageshot.md)
- 各画面のスクリーンショットは次を参照してください: [スクリーンショット](docs-forDIMG/imageshot/imageshot.md)

## About AI-assisted development / AI 支援による開発について

This project is developed with the help of AI coding tools, under human direction. Every change is covered by characterization tests, verified on real hardware, and documented (docs-forDIMG/). Crashes are root-caused from memory dumps, not guessed. Pull requests are welcome, but you are responsible for understanding and testing what you submit.

このプロジェクトは、人の判断のもとで、AI のコーディング支援を使って開発しています。変更ごとに、特性化テスト、実機での確認、文書化を行います。クラッシュは、メモリのダンプから原因を特定します。PR は歓迎しますが、提出する内容を理解して、テストする責任は提出者にあります。

## Code Signing Policy

Free code signing provided by [SignPath.io](https://signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

### Scope
Official release binaries built from this repository via GitHub Actions are signed.

### Team Roles
- **Committers and Reviewers**: [gwin7ok](https://github.com/gwin7ok)
- **Approvers**: [gwin7ok](https://github.com/gwin7ok)

### Privacy Policy
This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it (such as checking for updates on GitHub Releases or enabling the local UDP server).

このリポジトリの GitHub Actions から生成される公式リリースバイナリは、SignPath.io および SignPath Foundation の無償コード署名プログラムを利用して署名する方針です。本アプリは、ユーザーが明示的に操作・有効化した場合（GitHub Releases での更新確認や UDP サーバー機能の有効化など）を除き、外部ネットワークへ情報を送信しません。
