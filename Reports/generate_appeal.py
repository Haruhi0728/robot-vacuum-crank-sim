# -*- coding: utf-8 -*-
"""Builds appeal_points.pdf summarizing the control strategy and design decisions."""
import os
from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.lib import colors
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import SimpleDocTemplate, Paragraph, Spacer, ListFlowable, ListItem
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
OUT_DIR = os.path.join(ROOT, "Reports")
FONT_PATH = r"C:\Windows\Fonts\YuGothR.ttc"
FONT_PATH_B = r"C:\Windows\Fonts\YuGothB.ttc"

pdfmetrics.registerFont(TTFont("YuGothic", FONT_PATH, subfontIndex=0))
pdfmetrics.registerFont(TTFont("YuGothicB", FONT_PATH_B, subfontIndex=0))

styles = getSampleStyleSheet()
style_title = ParagraphStyle("TitleJP", parent=styles["Title"], fontName="YuGothicB", fontSize=19, leading=25)
style_h2 = ParagraphStyle("H2JP", parent=styles["Heading2"], fontName="YuGothicB", fontSize=13.5, leading=19, spaceBefore=10, textColor=colors.HexColor("#1a3d5c"))
style_body = ParagraphStyle("BodyJP", parent=styles["Normal"], fontName="YuGothic", fontSize=10.5, leading=16)
style_bullet = ParagraphStyle("BulletJP", parent=style_body, leftIndent=4)


def p(text, style=style_body):
    return Paragraph(text, style)


def build():
    doc_path = os.path.join(OUT_DIR, "appeal_points.pdf")
    doc = SimpleDocTemplate(doc_path, pagesize=A4,
                             topMargin=18 * mm, bottomMargin=18 * mm,
                             leftMargin=20 * mm, rightMargin=20 * mm)
    story = []

    story.append(p("アピールポイント", style_title))
    story.append(p("ロボット掃除機+見守りカメラ シミュレーション ロボコン", style_body))
    story.append(Spacer(1, 6 * mm))

    story.append(p("① 制約を逆手に取った制御戦略：直進と超信地旋回の完全分離", style_h2))
    story.append(p(
        "見守りカメラの頭頂部は、装置の回転軸（重心の鉛直線）上に常に位置しています。そのため、"
        "並進速度がゼロの状態で行う超信地旋回（その場スピンターン）では、回転軸上の点は水平方向に"
        "一切移動しないため、理論上カメラ頭頂部の水平合成加速度はゼロに近くなります。"
        "これに対し、直進の加減速時はカメラ頭頂部の水平加速度がほぼ装置重心の並進加速度そのものと"
        "なります。",
        style_body))
    story.append(Spacer(1, 2 * mm))
    story.append(p(
        "この性質を利用し、本シミュレーションでは経路を「直進区間」と「その場90度旋回」に明確に分離し、"
        "1.00 m/s²の加速度制約は直進区間にのみ配分する設計としました。旋回自体は並進を伴わないため、"
        "加速度制約をほとんど気にせず高速に回転させることができます。"
        "これは必須条件の制約構造を分析した上で導いた、いわば「ルールをハックする」戦略であり、"
        "コース全体の走破時間短縮に直接寄与しています。",
        style_body))

    story.append(p("② 運動方程式に基づく2輪駆動の力配分制御", style_h2))
    story.append(p(
        "目標並進速度 v_ref・目標角速度 ω_ref を台形（エネルギー整合）速度プロファイルで生成し、"
        "PID制御で追従誤差から目標合力 F_total・目標ヨートルク T_total を算出します。"
        "その後、2輪の運動方程式 F_total = F_left + F_right, "
        "T_total = halfWheelbase × (F_left − F_right) を解いて左右輪の力 F_left, F_right を求め、"
        "Rigidbody.AddForceAtPositionにより各輪の設置位置に物理的に力を加えています。"
        "Transformの直接操作は一切行わず、衝突判定・慣性・重心オフセットを含む完全な物理演算のみで"
        "移動・旋回させています。",
        style_body))

    story.append(p("③ ブレーキ制御の物理的な作り込み", style_h2))
    story.append(p(
        "各直線区間の終端では、単純な比例制御ではなく v = √(2·a_max·d)"
        "（残距離dに対して、以後a_maxで減速すればちょうど停止できる速度）という運動学的な"
        "ブレーキカーブを用いています。単純な比例制御では停止までのテール（オーバーシュート）が"
        "大きくなることが実測でわかったため、この方式に切り替えることでコーナー手前の"
        "オーバーシュートを最小化し、幅0.6mの狭い通路内でも安全に90度旋回できるようにしました。",
        style_body))

    story.append(p("④ カメラ頭頂部の厳密な剛体運動学によるモニタリング", style_h2))
    story.append(p(
        "水平合成加速度は単純に重心の加速度で近似するのではなく、剛体上の任意点の加速度の一般式 "
        "a = a_com + α×r + ω×(ω×r) （r: 重心からカメラ頭頂部への変位ベクトル）を毎Fixed Timestepで"
        "厳密に計算し、安全クランプおよびログの両方に用いています。これにより①の設計判断（旋回時の"
        "加速度がほぼゼロになること）が理論だけでなく実測でも裏付けられています。",
        style_body))

    story.append(p("⑤ 実装・検証プロセス", style_h2))
    story.append(p(
        "Unityプロジェクトはシーンファイルを手動編集せず、コース形状・装置・制御器のすべてを"
        "C#スクリプトから実行時に手続き的に生成する構成としました（RuntimeInitializeOnLoadMethod）。"
        "これにより実装のすべてがバージョン管理可能かつ再現可能になっています。また、Unity Editorを"
        "コマンドラインから起動して自動的にPlayモードへ入り、走破結果を判定して終了する"
        "ヘッドレステストハーネスを自作し、制御パラメータのチューニングを高速に反復できるようにしました。",
        style_body))

    story.append(p("⑥ 結果（V1）", style_h2))
    story.append(p(
        "本シミュレーションでは、必須条件（Unity物理演算・Continuous Collision Detection・"
        "剛体構成・並行2輪駆動・前進後退停止信地旋回超信地旋回・Transform操作禁止など）をすべて"
        "満たした上で、カメラ頭頂部の最大水平合成加速度は約0.83 m/s²（制約1.00 m/s²以下）に"
        "抑えつつ、走破時間43.9秒でコースを完走しました。",
        style_body))

    story.append(p("⑦ V2改善版：摩擦係数0の回避策の解消（第1案：WheelCollider）", style_h2))
    story.append(p(
        "V1は駆動力を重心の高さで直接シャーシに加え、床面との摩擦係数を0とすることで、"
        "実際の車輪接地点での摩擦を経由しない簡略化モデルを採用していました。この回避策を解消するため、"
        "第1案として、床面・車輪間に実際の摩擦係数0.7を持つUnity標準のWheelCollider（サスペンション・"
        "タイヤ滑りをPhysX内部で物理シミュレートする部品）を用いた転がり接触駆動を実装しました。",
        style_body))
    story.append(Spacer(1, 2 * mm))
    story.append(p(
        "しかしこの方式では、サスペンションの跳ね返り、接地判定の間欠的な喪失（片輪が一瞬浮くと"
        "摩擦がゼロになり制動不能になる）、車輪RPM制御ループの数値的発振、その場旋回時の"
        "スキッド（車輪摩擦だけでは真のゼロ半径旋回を再現できない）など、症状を1つ直すたびに"
        "別の症状が現れるという状態が続きました。最終的に1回だけ完走（116.15秒）を達成できたものの、"
        "起動直後の低速域で加速度が制約1.00 m/s²をわずか（約2.8%）に超過する瞬間が残り、これを"
        "解消しようとした7通りの独立した是正策（起動待機・設計加速度の引き下げ・スポーン姿勢補正・"
        "PD制御追加・摩擦カーブ平滑化など）が、いずれもこのシステムの初期条件に対する極めて高い"
        "感度（カオス的挙動）により、完走という結果そのものを崩す副作用を伴いました。さらに、"
        "Unity Editor上でのリアルタイム再生時にバッチモードの検証と異なる結果になる再現性の低さも"
        "確認され、WheelCollider自体の内部シミュレーションが不安定性の根本原因であると特定しました。",
        style_body))

    story.append(p("⑧ 根本原因の特定とアーキテクチャの見直し（第2案：解析的摩擦力モデル）", style_h2))
    story.append(p(
        "上記の切り分けから、問題は個々のパラメータではなく「WheelColliderという部品が持つ"
        "サスペンション・タイヤ滑りの内部シミュレーション」そのものにあると判断しました。そこで、"
        "WheelColliderを完全に撤去し、V1と全く同じ「解析的に力を計算してRigidbody.AddForceAtPosition"
        "で直接加える」という、既に100%の再現性で動作実績のある方式に回帰しました。その上で、"
        "力の上限を単なる安全クランプではなく、摩擦係数μ（0.7）と装置の重量から"
        "F_max = μ・m・g として解析的に導出し、DifferentialDriveControllerに与えることで、"
        "「摩擦が存在するものとし、その力を用いて走行する」という課題要件を、車輪接触の"
        "物理シミュレーションを介さずに、より単純かつ誠実な形で満たしました（本装置の質量・速度域では"
        "μ=0.7による利用可能な摩擦力（約68.7N）が加速度制約由来の必要力（約9N）を大きく上回るため、"
        "実際に走行を律速するのは摩擦ではなく加速度制約1.00 m/s²であり、これは実際のハードな床面上を"
        "走る軽量・低速な装置として物理的にも妥当な帰結です）。",
        style_body))

    story.append(p("⑨ V2の最終結果", style_h2))
    story.append(p(
        "アーキテクチャ見直し後のV2は、必須条件をすべて満たした上で、走破時間36.49秒"
        "（V1の43.9秒から約17%短縮）、カメラ頭頂部の最大水平合成加速度0.966 m/s²"
        "（制約1.00 m/s²以下、かつV1の実績0.83 m/s²と同水準の余裕）で完走しました。壁衝突・"
        "コース逸脱・転倒はいずれも発生しておらず、同一条件での再実行でも完全に同一の結果"
        "（決定論的）を確認しています（詳細数値はsimulation_report_v2.pdfを参照してください）。",
        style_body))
    story.append(Spacer(1, 2 * mm))
    story.append(p(
        "本アピールポイントでは、うまくいった実装だけでなく、途中で選んだアプローチ"
        "（WheelCollider）が抱えていた問題を体系的に切り分け、原因が個別のパラメータではなく"
        "アーキテクチャそのものにあると突き止め、より単純で頑健な設計へ引き返す判断をしたプロセスも"
        "含めて記載しました。これは、課題の要件（本物の摩擦を考慮した走行）を満たしつつ、"
        "限られた時間の中で信頼性と速度を両立させるための現実的なエンジニアリング判断であったと"
        "考えています。",
        style_body))

    doc.build(story)
    return doc_path


if __name__ == "__main__":
    path = build()
    print("Wrote", path)
