# robot-vacuum-crank-sim

ロボット掃除機+見守りカメラのS字クランクコース走破シミュレーション（Unity 2022.3.62f1）。
CG&ゲーム開発概論 期末レポート課題。

- コース・装置・制御器はすべて `Assets/Scripts/Bootstrap.cs` から実行時に手続き的に生成される（シーンファイルは空）。Unityで `Assets/Scenes/SimulationScene.unity` を開いてPlayすれば再現できる。
- 走行結果（CSV/JSON）は `SimResults/` に出力される。
- レポート（数値・グラフPDF、アピールポイントPDF）は `Reports/` にあり、`Reports/generate_report.py` / `generate_appeal.py` で再生成できる。
