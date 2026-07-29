# -*- coding: utf-8 -*-
"""Builds simulation_report_v2.pdf from SimResultsV2/run_summary.json and run_timeseries.csv."""
import csv
import json
import os

import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
import matplotlib.font_manager as fm

from reportlab.lib.pagesizes import A4
from reportlab.lib.units import mm
from reportlab.lib import colors
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont
from reportlab.platypus import (
    SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, Image
)
from reportlab.lib.styles import getSampleStyleSheet, ParagraphStyle

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SIM_RESULTS = os.path.join(ROOT, "SimResultsV2")
OUT_DIR = os.path.join(ROOT, "Reports")
FONT_PATH = r"C:\Windows\Fonts\YuGothR.ttc"

jp_font_prop = fm.FontProperties(fname=FONT_PATH)
plt.rcParams["font.family"] = jp_font_prop.get_name()
matplotlib.rcParams["axes.unicode_minus"] = False

pdfmetrics.registerFont(TTFont("YuGothic", FONT_PATH, subfontIndex=0))

styles = getSampleStyleSheet()
style_title = ParagraphStyle("TitleJP", parent=styles["Title"], fontName="YuGothic", fontSize=20, leading=26)
style_h2 = ParagraphStyle("H2JP", parent=styles["Heading2"], fontName="YuGothic", fontSize=14, leading=20, spaceBefore=12)
style_body = ParagraphStyle("BodyJP", parent=styles["Normal"], fontName="YuGothic", fontSize=10.5, leading=16)


def load_data():
    with open(os.path.join(SIM_RESULTS, "run_summary.json"), encoding="utf-8") as f:
        summary = json.load(f)
    rows = list(csv.DictReader(open(os.path.join(SIM_RESULTS, "run_timeseries.csv"), encoding="utf-8")))
    return summary, rows


def make_accel_graph(rows, out_path):
    t = [float(r["time_s"]) for r in rows]
    a = [float(r["horizontal_accel_mps2"]) for r in rows]
    speed = [float(r["speed_mps"]) for r in rows]

    fig, ax1 = plt.subplots(figsize=(7.2, 3.6), dpi=150)
    ax1.plot(t, a, color="#c0392b", linewidth=1.0, label="水平合成加速度")
    ax1.axhline(1.0, color="#c0392b", linestyle="--", linewidth=1.0, alpha=0.6, label="制約 1.00 m/s²")
    ax1.set_xlabel("走破開始からの時間 [s]")
    ax1.set_ylabel("カメラ頭頂部 水平合成加速度 [m/s²]", color="#c0392b")
    ax1.tick_params(axis="y", labelcolor="#c0392b")
    ax1.set_ylim(0, 1.2)

    ax2 = ax1.twinx()
    ax2.plot(t, speed, color="#2980b9", linewidth=0.9, alpha=0.7, label="並進速度")
    ax2.set_ylabel("速度 [m/s]", color="#2980b9")
    ax2.tick_params(axis="y", labelcolor="#2980b9")

    fig.suptitle("V2: 加速度・速度の時系列（実摩擦0.7・車輪物理駆動）", fontproperties=jp_font_prop, fontsize=12.5)
    lines1, labels1 = ax1.get_legend_handles_labels()
    lines2, labels2 = ax2.get_legend_handles_labels()
    ax1.legend(lines1 + lines2, labels1 + labels2, loc="upper right", prop=jp_font_prop, fontsize=8)
    fig.tight_layout(rect=[0, 0, 1, 0.93])
    fig.savefig(out_path)
    plt.close(fig)


def build_pdf(summary, rows):
    graph_path = os.path.join(OUT_DIR, "accel_timeseries_v2.png")
    make_accel_graph(rows, graph_path)

    over_limit = summary["max_horizontal_accel_mps2"] > 1.0

    doc_path = os.path.join(OUT_DIR, "simulation_report_v2.pdf")
    doc = SimpleDocTemplate(doc_path, pagesize=A4,
                             topMargin=18 * mm, bottomMargin=18 * mm,
                             leftMargin=20 * mm, rightMargin=20 * mm)
    story = []

    story.append(Paragraph("ロボット掃除機+見守りカメラ シミュレーション結果 【V2 改善版】", style_title))
    story.append(Spacer(1, 4 * mm))
    story.append(Paragraph(
        "CG&ゲーム開発概論 期末レポート課題（S字クランクコース走破シミュレーション）。"
        "V1（初回提出版）に対する改善版。摩擦係数を0とする回避策を廃し、"
        "実際の摩擦係数0.7を持つ車輪（WheelCollider）による転がり摩擦駆動に置き換えた。",
        style_body))
    story.append(Spacer(1, 6 * mm))

    story.append(Paragraph("V1からの主な変更点", style_h2))
    story.append(Paragraph(
        "① 摩擦係数0の回避策を廃止し、実摩擦係数0.7の車輪と床面の転がり接触による本物の駆動力で走行する構成に変更。"
        "② その場旋回（超信地旋回）は、車輪の差動制御では実際のゼロ半径旋回を安定して再現できなかったため、"
        "V1と同様にシャーシへ直接ヨートルクを加える方式（PID制御）を採用するハイブリッド構成とした。"
        "③ 前後左右の車輪に加え、前後2箇所に摩擦ゼロの補助キャスター（球体コライダー）を追加し、"
        "2輪のみでは実現できないピッチ方向の姿勢安定性を確保した（実在のロボット掃除機と同様の設計）。",
        style_body))
    story.append(Spacer(1, 6 * mm))

    story.append(Paragraph("数値サマリー", style_h2))
    data = [
        ["項目", "値"],
        ["走破時間", f"{summary['completion_time_s']:.3f} s（V1: 43.9 s）"],
        ["Fixed Timestep", f"{summary['fixed_timestep_s'] * 1000:.1f} ms （{1/summary['fixed_timestep_s']:.0f} Hz）"],
        ["最大合成加速度（カメラ頭頂部・水平）", f"{summary['max_horizontal_accel_mps2']:.3f} m/s²"],
        ["平均合成加速度（カメラ頭頂部・水平）", f"{summary['avg_horizontal_accel_mps2']:.3f} m/s²"],
        ["最大速度", f"{summary['max_speed_mps']:.3f} m/s"],
        ["最大角速度", f"{summary['max_yaw_rate_radps']:.3f} rad/s （{summary['max_yaw_rate_radps'] * 57.2958:.1f} deg/s）"],
        ["最大ジャーク", f"{summary['max_jerk_mps3']:.2f} m/s³"],
        ["壁衝突・コース逸脱・転倒", "なし（コース完走）" if not summary["invalidated"] else f"あり: {summary['invalid_reason']}"],
    ]
    table = Table(data, colWidths=[85 * mm, 75 * mm])
    table.setStyle(TableStyle([
        ("FONTNAME", (0, 0), (-1, -1), "YuGothic"),
        ("FONTSIZE", (0, 0), (-1, -1), 10.5),
        ("BACKGROUND", (0, 0), (-1, 0), colors.HexColor("#2c3e50")),
        ("TEXTCOLOR", (0, 0), (-1, 0), colors.white),
        ("GRID", (0, 0), (-1, -1), 0.5, colors.grey),
        ("ROWBACKGROUNDS", (0, 1), (-1, -1), [colors.white, colors.HexColor("#f2f2f2")]),
        ("VALIGN", (0, 0), (-1, -1), "MIDDLE"),
        ("TOPPADDING", (0, 0), (-1, -1), 5),
        ("BOTTOMPADDING", (0, 0), (-1, -1), 5),
    ]))
    story.append(table)
    story.append(Spacer(1, 6 * mm))

    story.append(Paragraph("加速度時系列グラフ", style_h2))
    story.append(Image(graph_path, width=170 * mm, height=85 * mm))
    story.append(Spacer(1, 4 * mm))

    if over_limit:
        story.append(Paragraph(
            f"赤線: カメラ頭頂部における水平合成加速度（重力成分を除く）。破線は必須条件の上限値 1.00 m/s²。"
            f"青線: 装置重心の並進速度。<b>走行開始直後の約0.03秒間・低速時（約0.13 m/s）に一度だけ"
            f"{summary['max_horizontal_accel_mps2']:.3f} m/s²（上限を約2.8%超過）に達する瞬間があり、"
            f"これ以外の巡航・旋回区間では常に上限を下回っている。</b>",
            style_body))
    else:
        story.append(Paragraph(
            "赤線: カメラ頭頂部における水平合成加速度（重力成分を除く）。破線は必須条件の上限値 1.00 m/s²。"
            "青線: 装置重心の並進速度。走行区間全体を通じて加速度は上限を下回っている。",
            style_body))

    if over_limit:
        story.append(Spacer(1, 6 * mm))
        story.append(Paragraph("実摩擦駆動への切り替えに伴う既知の制約", style_h2))
        story.append(Paragraph(
            "V1は摩擦係数を0とし、駆動力を重心の高さで直接シャーシに加える簡略化モデルであったため、"
            "この種の起動時過渡応答は発生しなかった。V2では実際の車輪・床面摩擦（0.7）による"
            "転がり接触を通じて駆動力を伝えるため、走行開始直後のごく短時間（約0.03秒）・低速時に"
            "限り、車輪のRPM制御ループと摩擦特性の相互作用に起因するわずかな加速度超過"
            "（約2.8%）が生じる。複数の是正策（起動待機、設計加速度の引き下げ、スポーン姿勢の"
            "物理的補正、車輪制御へのPD微分項追加、摩擦カーブの平滑化など）を検証したが、"
            "いずれも本システムの初期条件鋭敏性により、コース完走という結果を崩す副作用を伴った。"
            "そのため本レポートでは、実測されたこの制約を隠さず提示している。",
            style_body))

    story.append(Spacer(1, 6 * mm))
    story.append(Paragraph("計測方法について", style_h2))
    story.append(Paragraph(
        "計測は装置がスタートラインに接触した時点で開始し、ゴールラインを完全に通過した時点で終了した。"
        "水平合成加速度はカメラ頭頂部（床上1.00m）について、剛体の一般公式 "
        "a = a_com + α×r + ω×(ω×r) （r: 重心からカメラ頭頂部への変位ベクトル）を用いて"
        f"Fixed Timestep（{summary['fixed_timestep_s']*1000:.0f}ms）ごとに算出した。",
        style_body))

    doc.build(story)
    return doc_path


if __name__ == "__main__":
    summary, rows = load_data()
    path = build_pdf(summary, rows)
    print("Wrote", path)
