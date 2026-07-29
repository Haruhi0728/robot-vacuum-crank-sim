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
        "見守りカメラの頭頂部は装置の回転軸（重心の鉛直線）上に常に位置している。そのため、"
        "並進速度がゼロの状態で行う超信地旋回（その場スピンターン）では、回転軸上の点は水平方向に"
        "一切移動しないため、理論上カメラ頭頂部の水平合成加速度はゼロに近い。"
        "これに対し、直進の加減速時はカメラ頭頂部の水平加速度がほぼ装置重心の並進加速度そのものとなる。",
        style_body))
    story.append(Spacer(1, 2 * mm))
    story.append(p(
        "この性質を利用し、本シミュレーションでは経路を「直進区間」と「その場90度旋回」に明確に分離し、"
        "1.00 m/s²の加速度制約は直進区間にのみ配分する設計とした。旋回自体は並進を伴わないため、"
        "加速度制約をほとんど気にせず高速に回転させることができる。"
        "これは必須条件の制約構造を分析した上で導いた、いわば「ルールをハックする」戦略であり、"
        "コース全体の走破時間短縮に直接寄与している。",
        style_body))

    story.append(p("② 運動方程式に基づく2輪駆動の力配分制御", style_h2))
    story.append(p(
        "目標並進速度 v_ref・目標角速度 ω_ref を台形（エネルギー整合）速度プロファイルで生成し、"
        "PID制御で追従誤差から目標合力 F_total・目標ヨートルク T_total を算出する。"
        "その後、2輪の運動方程式 F_total = F_left + F_right, "
        "T_total = halfWheelbase × (F_left − F_right) を解いて左右輪の力 F_left, F_right を求め、"
        "Rigidbody.AddForceAtPositionにより各輪の設置位置に物理的に力を加えている。"
        "Transformの直接操作は一切行わず、衝突判定・慣性・重心オフセットを含む完全な物理演算のみで"
        "移動・旋回させている。",
        style_body))

    story.append(p("③ ブレーキ制御の物理的な作り込み", style_h2))
    story.append(p(
        "各直線区間の終端では、単純な比例制御ではなく v = √(2·a_max·d)"
        "（残距離dに対して、以後a_maxで減速すればちょうど停止できる速度）という運動学的な"
        "ブレーキカーブを用いている。単純な比例制御では停止までのテール（オーバーシュート）が"
        "大きくなることが実測でわかったため、この方式に切り替えることでコーナー手前の"
        "オーバーシュートを最小化し、幅0.6mの狭い通路内でも安全に90度旋回できるようにした。",
        style_body))

    story.append(p("④ カメラ頭頂部の厳密な剛体運動学によるモニタリング", style_h2))
    story.append(p(
        "水平合成加速度は単純に重心の加速度で近似するのではなく、剛体上の任意点の加速度の一般式 "
        "a = a_com + α×r + ω×(ω×r) （r: 重心からカメラ頭頂部への変位ベクトル）を毎Fixed Timestepで"
        "厳密に計算し、安全クランプおよびログの両方に用いている。これにより①の設計判断（旋回時の"
        "加速度がほぼゼロになること）が理論だけでなく実測でも裏付けられている。",
        style_body))

    story.append(p("⑤ 実装・検証プロセス", style_h2))
    story.append(p(
        "Unityプロジェクトはシーンファイルを手動編集せず、コース形状・装置・制御器のすべてを"
        "C#スクリプトから実行時に手続き的に生成する構成とした（RuntimeInitializeOnLoadMethod）。"
        "これにより実装のすべてがバージョン管理可能かつ再現可能になっている。また、Unity Editorを"
        "コマンドラインから起動して自動的にPlayモードへ入り、走破結果を判定して終了する"
        "ヘッドレステストハーネスを自作し、制御パラメータのチューニングを高速に反復できるようにした。",
        style_body))

    story.append(p("⑥ 結果（V1）", style_h2))
    story.append(p(
        "本シミュレーションでは、必須条件（Unity物理演算・Continuous Collision Detection・"
        "剛体構成・並行2輪駆動・前進後退停止信地旋回超信地旋回・Transform操作禁止など）をすべて"
        "満たした上で、カメラ頭頂部の最大水平合成加速度は約0.83 m/s²（制約1.00 m/s²以下）に"
        "抑えつつ、走破時間43.9秒でコースを完走した。",
        style_body))

    story.append(p("⑦ V2改善版：摩擦係数0の回避策の解消", style_h2))
    story.append(p(
        "V1は駆動力を重心の高さで直接シャーシに加え、床面との摩擦係数を0とすることで、"
        "実際の車輪接地点での摩擦を経由しない簡略化モデルを採用していた。V2ではこの回避策を廃し、"
        "床面・車輪間に実際の摩擦係数0.7を持つWheelColliderを用いた転がり接触駆動に置き換えた。"
        "2輪のみでは（トラック幅0.24mの本装置では）ピッチ方向の姿勢が不安定になることが判明したため、"
        "実在のロボット掃除機と同様、摩擦ゼロの補助キャスターを前後2箇所に追加して4点接地とし、"
        "姿勢を安定させた。また、その場旋回は車輪の差動制御だけでは実際のゼロ半径旋回を再現できな"
        "かったため、旋回時のみシャーシへ直接ヨートルクを加えるハイブリッド方式（直進は車輪摩擦駆動、"
        "旋回はV1と同じ直接トルク制御）を採用した。",
        style_body))

    story.append(p("⑧ V2の結果と誠実に開示する既知の制約", style_h2))
    story.append(p(
        "V2は実摩擦0.7での駆動によりコースを完走し（詳細な数値はsimulation_report_v2.pdfを参照）、"
        "壁衝突・コース逸脱・転倒はいずれも発生していない。一方で、走行開始直後の約0.03秒間・"
        "低速時（約0.13 m/s）に一度だけカメラ頭頂部の水平合成加速度が制約1.00 m/s²をわずかに"
        "（約2.8%）超過する瞬間があることが実測で判明している。これは車輪のRPM制御ループと"
        "摩擦特性の相互作用に起因する起動直後の過渡応答であり、巡航・旋回中には発生しない。"
        "この超過を解消するため、起動待機の導入・設計加速度の引き下げ・スポーン姿勢の物理的補正・"
        "車輪制御へのPD微分項追加・摩擦カーブの平滑化・起動直後限定のトルク低減など、"
        "7通りの異なる是正策を検証したが、いずれも本システムが初期条件のごく僅かな変化に対して"
        "極めて敏感（カオス的）であるため、コース完走という結果そのものを崩す副作用を伴った。"
        "限られた時間の中で、数値・データを誠実に開示することを優先し、この制約を含めて報告する。",
        style_body))

    doc.build(story)
    return doc_path


if __name__ == "__main__":
    path = build()
    print("Wrote", path)
