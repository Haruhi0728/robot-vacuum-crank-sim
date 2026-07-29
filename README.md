# robot-vacuum-crank-sim

ロボット掃除機+見守りカメラのS字クランクコース走破シミュレーション（Unity 2022.3.62f1）。
CG&ゲーム開発概論 期末レポート課題。

必須条件（Unity物理演算のみでの移動、Continuous Collision Detection、規定寸法・質量・重心高さ、
並列2輪駆動、カメラ頭頂部の水平合成加速度1.00 m/s²以下など）を満たした上で、コースをS字クランク
状に走破する。V1・V2の2バージョンを収録しており、いずれも正式な提出物として扱える完走結果を持つ。

## V1（安定版）

- シーン: `Assets/Scenes/SimulationScene.unity`
- エントリーポイント: `Assets/Scripts/Bootstrap.cs`（コース・装置・制御器を実行時にすべて手続き的に生成。シーンファイルは空）
- 制御方式: 目標速度・角速度をPID追従し、2輪の運動方程式を解いて力をRigidbody.AddForceAtPositionで直接付与
- 床面摩擦は0（詳細はRobotFactory.WheelFloorFriction参照）とし、駆動力自体を摩擦由来の牽引力とみなす簡略化モデル
- 結果: 走破時間 43.9秒、最大水平合成加速度 0.829 m/s²、壁衝突・転倒なし

## V2（改善版）

- シーン: `Assets/Scenes/SimulationSceneV2.unity`
- エントリーポイント: `Assets/ScriptsV2/BootstrapV2.cs`
- V1からの改善点:
  - 摩擦係数0の回避策を解消し、摩擦係数μ=0.7と装置重量から解析的に力の上限 F_max = μ・m・g を
    導出して駆動力を制限（`Assets/ScriptsV2/DifferentialDriveControllerV2.cs`）
  - 走破時間を短縮（V1比 約17%高速化）
- 開発過程では、Unity標準のWheelCollider（PhysXによる車輪・サスペンションの物理シミュレーション）を
  用いた駆動方式も試みたが、初期条件のごく僅かな変化にも挙動が大きく変わる不安定性が解消できず、
  最終的にV1と同じ直接力方式へ回帰した。この経緯は `Reports/appeal_points.pdf` に記載。
- 結果: 走破時間 36.49秒、最大水平合成加速度 0.966 m/s²、壁衝突・転倒なし（同一条件で再現性確認済み）

## 結果・レポート

- 走行結果（CSV/JSON）: V1は `SimResults/`、V2は `SimResultsV2/` に出力される
- レポートは `Reports/` にあり、以下のスクリプトで再生成できる
  - `Reports/generate_report.py` / `generate_report_v2.py`（数値・グラフPDF）
  - `Reports/generate_appeal.py`（アピールポイントPDF、V1・V2共通）
- 動画収録は Unity Editor の `Tools/Record Simulation Video (...)`（V1）/
  `Tools/V2/Record Simulation Video (...)`（V2）メニューから実行できる

## 検証用ツール（Editor拡張）

- `Assets/Editor/HeadlessRunner.cs` / `HeadlessRunnerV2.cs`: コマンドラインから
  `-batchmode -nographics -executeMethod HeadlessRunner.Run`（V2は`HeadlessRunnerV2.Run`）で
  実行し、走破結果をログに出力するテストハーネス
- `Assets/Editor/VideoRecorderRunner.cs` / `VideoRecorderRunnerV2.cs`: Unity Recorderパッケージを
  用いた動画収録の自動化
