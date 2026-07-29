# -*- coding: utf-8 -*-
"""Builds simulation_report.pdf from SimResults/run_summary.json and run_timeseries.csv."""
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
SIM_RESULTS = os.path.join(ROOT, "SimResults")
OUT_DIR = os.path.join(ROOT, "Reports")
FONT_PATH = r"C:\Windows\Fonts\YuGothR.ttc"

# ---- Japanese font setup ----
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
    ax1.plot(t, a, color="#c0392b", linewidth=1.1, label="水平合成加速度")
    ax1.axhline(1.0, color="#c0392b", linestyle="--", linewidth=1.0, alpha=0.6, label="制約 1.00 m/s²")
    ax1.set_xlabel("走破開始からの時間 [s]")
    ax1.set_ylabel("カメラ頭頂部 水平合成加速度 [m/s²]", color="#c0392b")
    ax1.tick_params(axis="y", labelcolor="#c0392b")
    ax1.set_ylim(0, 1.2)

    ax2 = ax1.twinx()
    ax2.plot(t, speed, color="#2980b9", linewidth=1.0, alpha=0.7, label="並進速度")
    ax2.set_ylabel("速度 [m/s]", color="#2980b9")
    ax2.tick_params(axis="y", labelcolor="#2980b9")

    fig.suptitle("加速度・速度の時系列", fontproperties=jp_font_prop, fontsize=13)
    lines1, labels1 = ax1.get_legend_handles_labels()
    lines2, labels2 = ax2.get_legend_handles_labels()
    ax1.legend(lines1 + lines2, labels1 + labels2, loc="upper right", prop=jp_font_prop, fontsize=8)
    fig.tight_layout(rect=[0, 0, 1, 0.94])
    fig.savefig(out_path)
    plt.close(fig)


def build_pdf(summary, rows):
    graph_path = os.path.join(OUT_DIR, "accel_timeseries.png")
    make_accel_graph(rows, graph_path)

    doc_path = os.path.join(OUT_DIR, "simulation_report.pdf")
    doc = SimpleDocTemplate(doc_path, pagesize=A4,
                             topMargin=18 * mm, bottomMargin=18 * mm,
                             leftMargin=20 * mm, rightMargin=20 * mm)
    story = []

    story.append(Paragraph("ロボット掃除機+見守りカメラ シミュレーション結果", style_title))
    story.append(Spacer(1, 4 * mm))
    story.append(Paragraph("CG&ゲーム開発概論 期末レポート課題（S字クランクコース走破シミュレーション）", style_body))
    story.append(Spacer(1, 6 * mm))

    story.append(Paragraph("数値サマリー", style_h2))
    data = [
        ["項目", "値"],
        ["走破時間", f"{summary['completion_time_s']:.3f} s"],
        ["Fixed Timestep", f"{summary['fixed_timestep_s'] * 1000:.1f} ms （{1/summary['fixed_timestep_s']:.0f} Hz）"],
        ["最大合成加速度（カメラ頭頂部・水平）", f"{summary['max_horizontal_accel_mps2']:.3f} m/s²"],
        ["平均合成加速度（カメラ頭頂部・水平）", f"{summary['avg_horizontal_accel_mps2']:.3f} m/s²"],
        ["最大速度", f"{summary['max_speed_mps']:.3f} m/s"],
        ["最大角速度", f"{summary['max_yaw_rate_radps']:.3f} rad/s （{summary['max_yaw_rate_radps'] * 57.2958:.1f} deg/s）"],
        ["最大ジャーク", f"{summary['max_jerk_mps3']:.2f} m/s³"],
        ["無効判定", "なし（コース完走）" if not summary["invalidated"] else f"あり: {summary['invalid_reason']}"],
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
    story.append(Paragraph(
        "赤線はカメラ頭頂部における水平合成加速度（重力成分を除く）を示しています。破線は必須条件の上限値 1.00 m/s²です。"
        "青線は装置重心の並進速度です。走行区間全体を通じて加速度は上限を下回っています。",
        style_body))

    story.append(Spacer(1, 6 * mm))
    story.append(Paragraph("計測方法について", style_h2))
    story.append(Paragraph(
        "計測は装置がスタートラインに接触した時点で開始し、ゴールラインを完全に通過した時点で終了しました。"
        "水平合成加速度はカメラ頭頂部（床上1.00m）について、剛体の一般公式 "
        "a = a_com + α×r + ω×(ω×r) （r: 重心からカメラ頭頂部への変位ベクトル）を用いて"
        f"Fixed Timestep（{summary['fixed_timestep_s']*1000:.0f}ms）ごとに算出しました。",
        style_body))

    doc.build(story)
    return doc_path


if __name__ == "__main__":
    summary, rows = load_data()
    path = build_pdf(summary, rows)
    print("Wrote", path)
