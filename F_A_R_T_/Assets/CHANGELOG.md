# Changelog

## 1.1.0
- Added Fart Dash: a fart gives you thrust upward, leaning toward the way you are moving (straight up when you are not moving). Sprint only pushes you the way you are going. Each action has its own FartDash switch, all on by default
- Sprint farts are now enabled by default
- Higher default fart chances: Tumble 30%, Jump 15%, Sliding 25%, Sprint 20% (Crouch stays at 10%). Dash defaults: rate 70%, strength 5 - 10, jackpot 5%
- A tumble dash is a smaller hop when you are standing still
- Dash settings are per player, with dash rate, strength range and jackpot rate
- Updated for the latest game version and the new MenuLib / REPOConfig packages

- ガス噴射ダッシュを追加：ガスが噴射されると、上向きの推力がかかり、移動中は移動方向へ傾きます（移動がなければ真上）。ダッシュ（走り）は進行方向への加速だけです。アクションごとにFartDashで選べます（初期値はすべてオン）
- ダッシュ時のガス噴射音を初期値で有効に変更
- 発生率の初期値を引き上げ：タンブル30%、ジャンプ15%、スライディング25%、ダッシュ（走り）20%（しゃがみは10%のまま）。ダッシュの初期値は発動率70%、推力5～10、強い噴射5%
- 停止中のタンブルは、浮き方が小さめになります
- 推進の設定はプレイヤーごとです。ダッシュの発動率、推力の幅、強い噴射の発生率を設定できます
- 最新版の本体と、新しいMenuLib / REPOConfigに対応

## 1.0.3
- Internal refactoring: Unified solution, project, and DLL names to 'F_A_R_T_'
- Moved repository to GitHub (Public Open Source)
- *Note: Your config file will be recreated due to the GUID update.*

- 内部リファクタリング：ソリューション、プロジェクト、DLL名を「F_A_R_T_」に統一
- GitHubリポジトリを公開（オープンソース化）
- ※注意：GUID変更に伴い、設定ファイル（.cfg）が新しく再生成されます。

## 1.0.2
- Fixed Harmony patch ID to match plugin GUID

- HarmonyパッチIDをプラグインGUIDに合わせて修正

## 1.0.1
- Adjusted default fart trigger rates for better multiplayer balance
- Updated default volume to 100%

- マルチプレイ向けに、ガス噴射音の発生率の初期値を調整
- 音量の初期値を100%に変更

## 1.0.0
- Initial release
- Added multiplayer fart synchronization
- Added configurable fart settings
- Added custom MP3 support
- Added Hunter investigation support
- Added REPOLib integration

- 初回リリース
- マルチプレイでの音の同期に対応
- ガス噴射音の設定機能を追加
- MP3の差し替え機能を追加
- Hunterの調査行動に対応
- REPOLibに対応
