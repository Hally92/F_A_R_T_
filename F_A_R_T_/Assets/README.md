# F.A.R.T.
### Flatulence Activated Response Technology

---
## How It Works / 動作概要

This mod adds fart sounds to various player actions.
The sounds are synchronized in multiplayer,
and Huntsmen nearby will investigate them.

プレイヤーの各種アクションに、おなら音（ガス噴射音）を追加するMODです。
音はマルチプレイで同期され、
近くのHuntsman（ハンター）が調べに来ます。

---

## FEATURES / 主な機能

- Adds fart sounds to multiple player actions
- Individual chance settings per action
- Huntsmen investigate the sounds
- Multiplayer compatible
- Randomized pitch variation
- Custom MP3 support (local playback only)

- プレイヤーの各種アクションにガス噴射音を追加
- アクションごとに発生率を設定可能
- 音を聞いたHuntsmanが調べに来る
- マルチプレイ対応
- 音程のランダム変化
- MP3による音声の追加・差し替えに対応（ローカル再生のみ）

---

## SUPPORTED ACTIONS / 対応アクション

- Tumble
- Jump
- Sliding
- Sprint
- Crouch

Each action can be enabled or disabled,
with its own chance setting (0% - 100%).
Each player's own config decides their chance.

- タンブル
- ジャンプ
- スライディング
- ダッシュ
- しゃがみ

アクションごとに有効/無効と発生率（0% - 100%）を設定できます。
発生率は、各プレイヤー自身の設定値が使われます。

---

## FART DASH / ガス噴射ダッシュ

A fart can give you a push of thrust.
For Tumble, Jump, Sliding and Crouch it points upward, and leans toward the way you are moving.
Without horizontal movement, it goes straight up.
Sprint only pushes you the way you are going, without lifting you.
**FartDash** can be switched for each action:
Tumble, Jump, Sliding, Sprint, Crouch.
All of them are on by default.
Tumbling while standing still gives you a smaller hop.
Only your own actions trigger it.
Being knocked down by enemies does not.
Each player chooses their own settings.

ガスが噴射されると、推力がかかります。
タンブル・ジャンプ・スライディング・しゃがみは、基本は上向きで、移動中は移動している方向へ傾きます。
前後左右の移動がないときは、真上だけです。
ダッシュ（走り）は浮かず、進んでいる方向へだけ加速します。
アクション（タンブル・ジャンプ・スライディング・ダッシュ・しゃがみ）ごとに
**FartDash** を切り替えられます。
初期値はすべてオンです。
停止中のタンブルは、浮き方が小さめになります。
発動するのは自分の操作による動作だけです。
敵に倒されたときは発動しません。
設定はプレイヤーごとです。

- FartDash (in each action section, default: on)
Use the dash for that action. The action's fart must also be enabled.
そのアクションでダッシュを使います。そのアクションのガス噴射音も有効にする必要があります。

- Dash Enabled (default: on)
Master switch for all dashes
ダッシュ全体の有効/無効

- DashRate (default: 70%)
Chance that a fart also gives a dash, shared by all actions
ガス噴射のうちダッシュが発動する割合（全アクション共通）

- MinForce / MaxForce (default: 5 / 10)
Random strength range
推力の抽選幅

- JackpotRate (default: 5%)
Chance that a dash is a very strong one (strength 15)
ダッシュのうち強い噴射（推力15）になる割合

---

## CONFIG / 設定

All settings can be configured through the in-game MODS config menu.
各種設定はゲーム内の「MODS」コンフィグから変更できます。

- Volume (0% - 100%)
Fart volume
ガス噴射音の音量

- Enabled
Enable / Disable per action
アクションごとの有効/無効

- FartRate (0% - 100%)
Fart chance per action
アクションごとの発生率

- RandomPitchEnabled
Enable random pitch variation
音程のランダム変化の有効/無効

- PitchVariation (0.0 - 1.0)
Pitch variation range
音程の変化幅

---

## MULTIPLAYER / マルチプレイ

This mod is multiplayer compatible.
Fart events are synchronized through REPOLib.
For consistent audio, installation on both host and clients is recommended.

このMODはマルチプレイに対応しています。
ガス噴射のイベントは、REPOLibを通じて同期されます。
音声をそろえるため、ホストとクライアントの両方への導入を推奨します。

---

## CUSTOM SOUNDS / 音声の追加・差し替え

Place your own .mp3 files next to the DLL
to use custom sounds.
Audio files are played locally only.

DLLと同じ場所にmp3ファイルを置くと、独自の音声を使えます。
音声ファイルはローカル再生です。

### Examples / 配置例

```txt
plugins/HalHally-F_A_R_T_/
    F_A_R_T_.dll
    custom_sound1.mp3
    custom_sound2.mp3
```

---

## NOTES / 注意事項

- The sounds can make stealth play harder
- Your position may be revealed to enemies and other players
- Huntsmen will investigate nearby sounds

- ステルスプレイが難しくなる場合があります
- 音で敵や他のプレイヤーに位置が伝わります
- 近くで音が鳴ると、Huntsmanが調べに来ます

---

### TRANSLATION NOTICE

The author is Japanese and uses machine translation for English text.
Apologies if there are any awkward expressions or translation mistakes.

---

## Source
Created by HalHally.
