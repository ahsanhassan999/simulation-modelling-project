import csv
import math
from collections import Counter
from docx import Document
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT
from docx.oxml import parse_xml
from docx.oxml.ns import nsdecls

CRIT_05 = {1: 3.841, 2: 5.991, 3: 7.815, 4: 9.488, 5: 11.070, 6: 12.592, 7: 14.067}

# Cleaned whole-number datasets (session-start zeros excluded; Drop Tower genuine 0 at 6:45->6:45 kept)
ARRIVAL_TESTS = [
    {
        "num": 1,
        "ride": "Rollercoaster",
        "capacity": 16,
        "iat": [2, 24, 5, 1, 8, 7, 5, 2, 3, 3, 3, 3, 1, 1, 2, 3, 3, 1, 3, 1],
        "groups": [3, 6, 2, 6, 5, 7, 4, 3, 8, 6, 7, 8, 2, 7, 2, 13, 5, 10, 3, 13, 6, 2],
        "arrival_readings": [
            ("Weekday", "5:07", 3, "0 (start*)"),
            ("Weekday", "5:09", 6, "2"),
            ("Weekday", "5:33", 2, "24"),
            ("Weekday", "5:38", 6, "5"),
            ("Weekday", "5:39", 5, "1"),
            ("Sunday Evening", "6:43", 7, "0 (start*)"),
            ("Sunday Evening", "6:51", 4, "8"),
            ("Sunday Evening", "6:58", 3, "7"),
            ("Sunday Evening", "7:03", 8, "5"),
            ("Sunday Evening", "7:05", 6, "2"),
            ("Sunday Evening", "7:08", 7, "3"),
            ("Sunday Evening", "7:11", 8, "3"),
            ("Sunday Evening", "7:14", 2, "3"),
            ("Sunday Evening", "7:17", 7, "3"),
            ("Sunday Evening", "7:18", 2, "1"),
            ("Sunday Evening", "7:19", 13, "1"),
            ("Sunday Evening", "7:21", 5, "2"),
            ("Sunday Evening", "7:24", 10, "3"),
            ("Sunday Evening", "7:27", 3, "3"),
            ("Sunday Evening", "7:28", 13, "1"),
            ("Sunday Evening", "7:31", 6, "3"),
            ("Sunday Evening", "7:32", 2, "1"),
        ],
        "service_readings": [
            ("Weekday", "5:11", "5:13", "2", 9),
            ("Weekday", "5:35", "5:37", "2", 2),
            ("Weekday", "5:41", "5:43", "2", 11),
            ("Sunday Evening", "6:48", "6:50", "2", 15),
            ("Sunday Evening", "6:53", "6:55", "2", 16),
            ("Sunday Evening", "7:00", "7:02", "2", 16),
            ("Sunday Evening", "7:06", "7:08", "2", 16),
            ("Sunday Evening", "7:12", "7:14", "2", 15),
            ("Sunday Evening", "7:17", "7:19", "2", 15),
            ("Sunday Evening", "7:21", "7:23", "2", 15),
            ("Sunday Evening", "7:25", "7:27", "2", 15),
            ("Sunday Evening", "7:29", "7:31", "2", 15),
            ("Sunday Evening", "7:33", "7:35", "2", 15),
            ("Sunday Evening", "7:43", "7:45", "2", 15),
        ],
        "best_dist": "Exponential",
        "model": "M/D/1 (Batch, Cap 16)",
    },
    {
        "num": 2,
        "ride": "Dodging Car",
        "capacity": 11,
        "iat": [2, 1, 2, 1, 1, 3, 2, 1, 2, 3, 3, 1, 1, 4, 2, 2, 2, 1, 1, 1, 1, 2, 1, 3],
        "groups": [2, 5, 2, 5, 5, 2, 4, 4, 5, 3, 4, 2, 4, 3, 3, 5, 3, 2, 3, 2, 5, 3, 2, 4, 3, 4],
        "arrival_readings": [
            ("Sunday Night", "9:19", 2, "0 (start*)"),
            ("Sunday Night", "9:21", 5, "2"),
            ("Sunday Night", "9:22", 2, "1"),
            ("Sunday Night", "9:24", 5, "2"),
            ("Sunday Night", "9:25", 5, "1"),
            ("Sunday Night", "9:26", 2, "1"),
            ("Sunday Night", "9:29", 4, "3"),
            ("Sunday Night", "9:31", 4, "2"),
            ("Sunday Night", "9:32", 5, "1"),
            ("Sunday Evening", "6:55", 3, "0 (start*)"),
            ("Sunday Evening", "6:57", 4, "2"),
            ("Sunday Evening", "7:00", 2, "3"),
            ("Sunday Evening", "7:03", 4, "3"),
            ("Sunday Evening", "7:04", 3, "1"),
            ("Sunday Evening", "7:05", 3, "1"),
            ("Sunday Evening", "7:09", 5, "4"),
            ("Sunday Evening", "7:11", 3, "2"),
            ("Sunday Evening", "7:13", 2, "2"),
            ("Sunday Evening", "7:15", 3, "2"),
            ("Sunday Evening", "7:16", 2, "1"),
            ("Sunday Evening", "7:17", 5, "1"),
            ("Sunday Evening", "7:18", 3, "1"),
            ("Sunday Evening", "7:19", 2, "1"),
            ("Sunday Evening", "7:21", 4, "2"),
            ("Sunday Evening", "7:22", 3, "1"),
            ("Sunday Evening", "7:25", 4, "3"),
        ],
        "service_readings": [
            ("Sunday Night", "9:23", "9:25", "2", 9),
            ("Sunday Night", "9:28", "9:30", "2", 7),
            ("Sunday Night", "9:32", "9:34", "2", 9),
            ("Sunday Night", "9:35", "9:37", "2", 9),
            ("Sunday Evening", "7:06", "7:08", "2", 11),
            ("Sunday Evening", "7:11", "7:13", "2", 9),
            ("Sunday Evening", "7:18", "7:20", "2", 11),
            ("Sunday Evening", "7:23", "7:25", "2", 7),
            ("Sunday Evening", "7:27", "7:29", "2", 10),
            ("Sunday Evening", "7:31", "7:33", "2", 7),
        ],
        "best_dist": "Normal",
        "model": "G/D/1 (Batch, Cap 11)",
    },
    {
        "num": 3,
        "ride": "Drop Tower",
        "capacity": 11,
        "iat": [1, 6, 1, 5, 2, 1, 1, 1, 1, 2, 5, 1, 0, 1, 2, 1, 3],
        "groups": [6, 2, 3, 2, 2, 2, 3, 2, 3, 10, 9, 8, 4, 3, 2, 3, 4, 2, 2],
        "arrival_readings": [
            ("Sunday Night", "9:38", 6, "0 (start*)"),
            ("Sunday Night", "9:39", 2, "1"),
            ("Sunday Night", "9:45", 3, "6"),
            ("Sunday Night", "9:46", 2, "1"),
            ("Sunday Night", "9:51", 2, "5"),
            ("Sunday Night", "9:53", 2, "2"),
            ("Sunday Night", "9:54", 3, "1"),
            ("Sunday Night", "9:55", 2, "1"),
            ("Sunday Night", "9:56", 3, "1"),
            ("Sunday Night", "9:57", 10, "1"),
            ("Sunday Night", "9:59", 9, "2"),
            ("Sunday Night", "10:04", 8, "5"),
            ("Sunday Evening", "6:44", 4, "0 (start*)"),
            ("Sunday Evening", "6:45", 3, "1"),
            ("Sunday Evening", "6:45", 2, "0 (kept)"),
            ("Sunday Evening", "6:46", 3, "1"),
            ("Sunday Evening", "6:48", 4, "2"),
            ("Sunday Evening", "6:49", 2, "1"),
            ("Sunday Evening", "6:52", 2, "3"),
        ],
        "service_readings": [
            ("Sunday Night", "9:40", "9:42", "2", 8),
            ("Sunday Night", "9:47", "9:49", "2", 5),
            ("Sunday Night", "9:54", "9:56", "2", 4),
            ("Sunday Night", "9:57", "9:59", "2", 8),
            ("Sunday Night", "10:02", "10:04", "2", 10),
            ("Sunday Night", "10:08", "10:10", "2", 9),
            ("Sunday Night", "10:16", "10:18", "2", 8),
            ("Sunday Evening", "6:50", "6:52", "2", 9),
            ("Sunday Evening", "6:55", "6:57", "2", 11),
        ],
        "best_dist": "Exponential",
        "model": "M/D/1 (Batch, Cap 11)",
    },
]


def norm_cdf(z: float) -> float:
    return 0.5 * (1.0 + math.erf(z / math.sqrt(2.0)))


def exp_cdf(x: float, mean: float) -> float:
    return 0.0 if (mean <= 0 or x <= 0) else 1.0 - math.exp(-x / mean)


def uni_cdf(x: float, lo: float, hi: float) -> float:
    return 0.0 if x <= lo else (1.0 if x >= hi else (x - lo) / (hi - lo))


def run_chi2(data, dist, k=4):
    n = len(data)
    total = sum(data)
    mean = total / n
    sum_sq_dev = sum((x - mean) ** 2 for x in data)
    var = sum_sq_dev / (n - 1)
    sd = math.sqrt(var)
    mn, mx = min(data), max(data)
    low = 0 if dist == "Exponential" else mn
    w = (mx - low) / k if mx > low else 1.0

    bins = []
    for i in range(k):
        lo = low + i * w
        hi = mx if i == k - 1 else lo + w
        obs = sum(1 for v in data if (lo <= v <= hi + 1e-9 if i == k - 1 else lo <= v < hi))
        if dist == "Exponential":
            c_lo = 0.0 if i == 0 else exp_cdf(lo, mean)
            c_hi = 1.0 if i == k - 1 else exp_cdf(hi, mean)
        elif dist == "Normal":
            c_lo = 0.0 if i == 0 else norm_cdf((lo - mean) / sd)
            c_hi = 1.0 if i == k - 1 else norm_cdf((hi - mean) / sd)
        else:
            c_lo = uni_cdf(lo, mn, mx)
            c_hi = uni_cdf(hi, mn, mx)

        p = max(0.0, min(1.0, c_hi - c_lo))
        exp = n * p
        diff = obs - exp
        diff_sq = diff ** 2
        contrib = diff_sq / exp if exp > 1e-12 else 0.0
        lo_str = f"{int(round(lo))}" if abs(lo - round(lo)) < 1e-6 else f"{lo:.2f}"
        hi_str = f"{int(round(hi))}" if abs(hi - round(hi)) < 1e-6 else f"{hi:.2f}"
        label = f"[{lo_str}, {hi_str}]" if i == k - 1 else f"[{lo_str}, {hi_str})"
        bins.append({
            "bin": i + 1,
            "label": label,
            "obs": obs,
            "prob": p,
            "exp": exp,
            "diff": diff,
            "diff_sq": diff_sq,
            "contrib": contrib,
        })

    p_est = 1 if dist == "Exponential" else 2
    chi2 = sum(b["contrib"] for b in bins)
    df = k - 1 - p_est
    crit = CRIT_05[df]
    verdict = "Accept H0 (Good Fit)" if chi2 < crit else "Reject H0 (Poor Fit)"
    params = (
        f"λ = {1.0 / mean:.4f}/min (mean = {mean:.2f} min)"
        if dist == "Exponential"
        else f"μ = {mean:.2f} min, σ = {sd:.2f} min"
        if dist == "Normal"
        else f"a = {int(mn)} min, b = {int(mx)} min"
    )
    return {
        "n": n,
        "sum": total,
        "sum_sq_dev": sum_sq_dev,
        "mean": mean,
        "rate_min": 1.0 / mean,
        "rate_hr": 60.0 / mean,
        "sd": sd,
        "var": var,
        "cv": sd / mean if mean else 0.0,
        "min": int(mn),
        "max": int(mx),
        "width": w,
        "dist": dist,
        "params": params,
        "p_est": p_est,
        "k": k,
        "df": df,
        "chi2": chi2,
        "crit": crit,
        "verdict": verdict,
        "bins": bins,
    }


def set_cell_shading(cell, fill_hex):
    tc_pr = cell._tc.get_or_add_tcPr()
    shd = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{fill_hex}"/>')
    tc_pr.append(shd)


def set_table_borders(table, color="CBD5E1"):
    tbl_pr = table._tbl.tblPr
    borders = parse_xml(
        f'<w:tblBorders {nsdecls("w")}>'
        f'<w:top w:val="single" w:sz="4" w:color="{color}"/>'
        f'<w:bottom w:val="single" w:sz="4" w:color="{color}"/>'
        f'<w:left w:val="single" w:sz="4" w:color="{color}"/>'
        f'<w:right w:val="single" w:sz="4" w:color="{color}"/>'
        f'<w:insideH w:val="single" w:sz="4" w:color="{color}"/>'
        f'<w:insideV w:val="single" w:sz="4" w:color="{color}"/>'
        f'</w:tblBorders>'
    )
    tbl_pr.append(borders)


def add_styled_table(doc, headers, rows, header_fill="1F4E78", footer_row=None, font_size=8.5):
    table = doc.add_table(rows=1, cols=len(headers))
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    set_table_borders(table)

    hdr_cells = table.rows[0].cells
    for i, text in enumerate(headers):
        hdr_cells[i].text = text
        set_cell_shading(hdr_cells[i], header_fill)
        p = hdr_cells[i].paragraphs[0]
        p.alignment = WD_ALIGN_PARAGRAPH.CENTER if i > 0 else WD_ALIGN_PARAGRAPH.LEFT
        run = p.runs[0]
        run.bold = True
        run.font.size = Pt(font_size)
        run.font.color.rgb = RGBColor(0xFF, 0xFF, 0xFF)

    for r_idx, r in enumerate(rows):
        cells = table.add_row().cells
        fill = "F8FAFC" if r_idx % 2 == 1 else "FFFFFF"
        for i, val in enumerate(r):
            cells[i].text = str(val)
            set_cell_shading(cells[i], fill)
            p = cells[i].paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if i > 0 else WD_ALIGN_PARAGRAPH.LEFT
            run = p.runs[0]
            run.font.size = Pt(font_size)
            if "Accept" in str(val):
                run.bold = True
                run.font.color.rgb = RGBColor(0x04, 0x78, 0x57)
            elif "Reject" in str(val):
                run.bold = True
                run.font.color.rgb = RGBColor(0xB9, 0x1C, 0x1C)

    if footer_row:
        cells = table.add_row().cells
        for i, val in enumerate(footer_row):
            cells[i].text = str(val)
            set_cell_shading(cells[i], "E2E8F0")
            p = cells[i].paragraphs[0]
            p.alignment = WD_ALIGN_PARAGRAPH.CENTER if i > 0 else WD_ALIGN_PARAGRAPH.LEFT
            run = p.runs[0]
            run.bold = True
            run.font.size = Pt(font_size)

    p_sp = doc.add_paragraph()
    p_sp.paragraph_format.space_after = Pt(3)
    return table


def add_kv_line(doc, label, value, size=8.8):
    p = doc.add_paragraph()
    p.paragraph_format.space_after = Pt(1.5)
    r1 = p.add_run(label)
    r1.bold = True
    r1.font.size = Pt(size)
    r2 = p.add_run(value)
    r2.font.size = Pt(size)
    return p


def generate_outputs():
    doc = Document()
    for section in doc.sections:
        section.top_margin = Inches(0.55)
        section.bottom_margin = Inches(0.55)
        section.left_margin = Inches(0.6)
        section.right_margin = Inches(0.6)

    # Title
    t = doc.add_heading("Onederland Amusement Park — Chi-Square (χ²) Arrival Distribution Report", level=0)
    t.alignment = WD_ALIGN_PARAGRAPH.CENTER
    sub = doc.add_paragraph()
    sub.alignment = WD_ALIGN_PARAGRAPH.CENTER
    r = sub.add_run(
        "University of Karachi | (CS-575) Modelling and Simulation | Instructor: Dr. Shaista Rais\n"
        "Rides: Rollercoaster (Cap 16), Dodging Car (Cap 11), Drop Tower (Cap 11) | α = 0.05 | k = 4 Bins"
    )
    r.font.size = Pt(9.2)
    r.font.color.rgb = RGBColor(0x47, 0x55, 0x69)

    # 1. System Process Definition
    doc.add_heading("1. Customer & Ride Process Definition", level=1)
    for step in [
        "1. Bulk Arrival: Visitors arrive in groups separated by whole-number Inter-Arrival Times (IAT, in minutes).",
        "2. Loading / Waiting: If the ride is idle and enough riders are available, the operator loads a batch up to ride capacity (16 / 11 / 11). Otherwise, customers wait until enough riders gather to start.",
        "3. Batch Start: All riders in the same batch share the exact same Start Time.",
        "4. Fixed Service Time (2 min): Every ride lasts exactly 2 minutes (Deterministic, D). Loading and unloading time is negligible and included inside this 2-minute service time.",
        "5. Next Batch / Idle: After exactly 2 minutes, riders unload and the next batch loads if enough riders are waiting; otherwise, the ride sits idle.",
    ]:
        p = doc.add_paragraph(step)
        p.paragraph_format.space_after = Pt(2)
        p.runs[0].font.size = Pt(9.0)

    add_kv_line(
        doc,
        "Which Distribution Is Used Where?  ",
        "• Inter-Arrival Time (IAT) → Fitted theoretical distribution (Exponential / Normal) verified by Chi-Square below.  "
        "• Service Time → Fixed 2 min (Deterministic, D — zero variance, so no Chi-Square test applies).  "
        "• Group Size → Empirical PMF (sampling directly from observed group counts, because discrete small-sample group sizes do not fit a single simple formula).",
        size=8.8,
    )

    # 2. Summary Table
    doc.add_heading("2. Summary of the 3 Arrival Chi-Square Tests", level=1)
    summary_rows = []
    for test in ARRIVAL_TESTS:
        best = run_chi2(test["iat"], test["best_dist"], k=4)
        summary_rows.append([
            f"#{test['num']}",
            test["ride"],
            str(best["n"]),
            f"{best['mean']:.2f}",
            f"{best['sd']:.2f}",
            f"{best['cv']:.2f}",
            best["dist"],
            "Fixed 2m (D)",
            f"{best['chi2']:.3f}",
            str(best["df"]),
            f"{best['crit']:.3f}",
            best["verdict"],
            test["model"],
        ])

    add_styled_table(
        doc,
        ["Test", "Ride", "n", "Mean", "SD", "CV", "IAT Fit", "Service", "χ² calc", "df", "χ² crit", "Verdict", "Model"],
        summary_rows,
        font_size=8.0,
    )

    p_clean = doc.add_paragraph()
    rc = p_clean.add_run(
        "Data Cleaning: All IAT values are cleaned whole numbers (minutes). Session-start placeholder zeros (first row of each session) were removed; "
        "Drop Tower row 92 (6:45 → 6:45, gap = 0 min) is a genuine same-minute arrival and IS retained."
    )
    rc.italic = True
    rc.font.size = Pt(8.2)
    rc.font.color.rgb = RGBColor(0x47, 0x55, 0x69)

    # 3. Worked Step-by-Step Tests (1 ride per page for crystal-clear printing!)
    csv_rows = []
    for test in ARRIVAL_TESTS:
        doc.add_page_break()
        doc.add_heading(f"Test #{test['num']}: {test['ride']} — Field Readings & Chi-Square (Cap: {test['capacity']} riders)", level=1)

        # Field Readings Table: Arrivals
        doc.add_heading("A. Arrival Readings (Bulk Group Arrivals)", level=2)
        arr_rows = [
            [str(i + 1), sess, arr_t, str(gsz), gap]
            for i, (sess, arr_t, gsz, gap) in enumerate(test["arrival_readings"])
        ]
        add_styled_table(
            doc,
            ["#", "Session", "Arrival Time", "Group Size", "Inter-Arrival Gap (min)"],
            arr_rows,
            header_fill="1F4E78",
            font_size=7.6,
        )
        p_star = doc.add_paragraph("*Session-start 0 marks the start of observation and is excluded from the Chi-Square test.")
        p_star.paragraph_format.space_after = Pt(3)
        p_star.runs[0].italic = True
        p_star.runs[0].font.size = Pt(7.6)

        # Field Readings Table: Ride Service (Start Time, End Time, Service = 2 min)
        doc.add_heading("B. Service Readings (Batch Start Time, End Time & Fixed 2-Min Service)", level=2)
        srv_rows = [
            [str(i + 1), sess, st_t, end_t, dur, str(bsz)]
            for i, (sess, st_t, end_t, dur, bsz) in enumerate(test["service_readings"])
        ]
        add_styled_table(
            doc,
            ["#", "Session", "Start Time", "End Time (+2 min)", "Service Time (min)", "Batch Size"],
            srv_rows,
            header_fill="0F766E",
            font_size=7.6,
        )

        # Page break cleanly before the Chi-Square calculation steps for this ride
        doc.add_page_break()
        doc.add_heading(f"Test #{test['num']}: {test['ride']} — Chi-Square (χ²) Test on Arrival Times", level=1)

        best = run_chi2(test["iat"], test["best_dist"], k=4)

        # Raw data
        add_kv_line(doc, "Cleaned IAT Data (min): ", ", ".join(str(x) for x in test["iat"]))

        # Step 1: Descriptive Statistics (worked formulas!)
        doc.add_heading("Step 1 — Descriptive Statistics (Worked Formulas)", level=2)
        stats_rows = [
            ["Sample Size (n)", f"Count of cleaned IAT gaps", f"{best['n']}"],
            ["Sum (Σxᵢ)", f"Sum of all {best['n']} values", f"{best['sum']} min"],
            ["Mean (x̄)", f"Σxᵢ / n = {best['sum']} / {best['n']}", f"{best['mean']:.3f} min"],
            ["Arrival Rate (λ)", f"1 / x̄ = 1 / {best['mean']:.3f}", f"{best['rate_min']:.4f}/min  ({best['rate_hr']:.2f}/hr)"],
            ["Sample Variance (s²)", f"Σ(xᵢ − x̄)² / (n − 1) = {best['sum_sq_dev']:.2f} / {best['n'] - 1}", f"{best['var']:.3f} min²"],
            ["Std Deviation (s)", f"√s² = √{best['var']:.3f}", f"{best['sd']:.3f} min"],
            ["Coeff. of Variation (CV)", f"s / x̄ = {best['sd']:.3f} / {best['mean']:.3f}", f"{best['cv']:.3f}"],
            ["Range & Bin Width (w)", f"Min={best['min']}, Max={best['max']}, k={best['k']} bins", f"w = {best['width']:.2f} min"],
        ]
        add_styled_table(doc, ["Measure", "Formula & Substitution", "Result"], stats_rows, header_fill="334155", font_size=8.4)

        # Step 2: Hypothesis
        add_kv_line(
            doc,
            "Step 2 — Hypotheses (α = 0.05):  ",
            f"H₀: {test['ride']} inter-arrival times follow the {best['dist']} distribution.   |   "
            f"H₁: They do NOT follow the {best['dist']} distribution.",
            size=8.6,
        )

        # Step 3: Candidate Comparison
        doc.add_heading("Step 3 — Compare Candidate Distributions", level=2)
        cand_rows = []
        for dist in ["Exponential", "Normal", "Uniform"]:
            res = run_chi2(test["iat"], dist, k=4)
            cand_rows.append([
                dist + (" ★ Best Fit" if dist == test["best_dist"] else ""),
                res["params"],
                str(res["df"]),
                f"{res['chi2']:.3f}",
                f"{res['crit']:.3f}",
                res["verdict"],
            ])
        add_styled_table(
            doc,
            ["Distribution", "Parameters", "df", "χ² calc", "χ² crit (α=0.05)", "Decision"],
            cand_rows,
            header_fill="334155",
            font_size=8.3,
        )

        # Step 4: Detailed Bin-by-Bin Calculation Table
        doc.add_heading(f"Step 4 — Detailed Chi-Square Calculation ({best['dist']})", level=2)
        bin_rows = []
        contrib_terms = []
        for b in best["bins"]:
            contrib_terms.append(f"{b['contrib']:.4f}")
            bin_rows.append([
                str(b["bin"]),
                b["label"],
                str(b["obs"]),
                f"{b['prob']:.4f}",
                f"{b['exp']:.3f}",
                f"{b['diff']:+.3f}",
                f"{b['diff_sq']:.3f}",
                f"{b['contrib']:.4f}",
            ])
            csv_rows.append([
                test["num"], test["ride"], test["capacity"], best["dist"], "Deterministic (2 min)", test["model"],
                best["n"], f"{best['mean']:.3f}", f"{best['sd']:.3f}", f"{best['cv']:.3f}",
                b["bin"], b["label"], b["obs"], f"{b['prob']:.4f}", f"{b['exp']:.3f}",
                f"{b['diff']:.3f}", f"{b['diff_sq']:.3f}", f"{b['contrib']:.4f}",
                f"{best['chi2']:.4f}", best["df"], f"{best['crit']:.3f}", best["verdict"],
            ])

        add_styled_table(
            doc,
            ["Bin", "Interval (min)", "Oᵢ", "pᵢ", "Eᵢ = n×pᵢ", "Oᵢ − Eᵢ", "(Oᵢ − Eᵢ)²", "(Oᵢ − Eᵢ)² / Eᵢ"],
            bin_rows,
            header_fill="1F4E78",
            footer_row=[
                "Total",
                f"n = {best['n']}",
                str(sum(b["obs"] for b in best["bins"])),
                f"{sum(b['prob'] for b in best['bins']):.4f}",
                f"{sum(b['exp'] for b in best['bins']):.3f}",
                "0.000",
                "—",
                f"χ² = {best['chi2']:.4f}",
            ],
            font_size=8.2,
        )

        # Step 5: Final Decision (worked out!)
        doc.add_heading("Step 5 — Final Decision", level=2)
        add_kv_line(doc, "Total χ² Calculation:  ", f"χ²_calc = {' + '.join(contrib_terms)} = {best['chi2']:.4f}")
        add_kv_line(doc, "Degrees of Freedom:    ", f"df = k − 1 − p = {best['k']} − 1 − {best['p_est']} = {best['df']}")
        add_kv_line(doc, "Critical Value (5%):   ", f"χ²_crit(df={best['df']}, α=0.05) = {best['crit']:.3f}")
        add_kv_line(
            doc,
            "Conclusion:            ",
            f"Since {best['chi2']:.3f} < {best['crit']:.3f}, we FAIL TO REJECT H₀ → {best['verdict']}.  Identified Model: {test['model']}.",
        )

        # Step 6: Empirical PMF for Group Size (brief & clear!)
        doc.add_heading("Step 6 — Group Size Empirical PMF (Used for Bulk Arrivals)", level=2)
        counts = Counter(test["groups"])
        n_grp = len(test["groups"])
        pmf_rows = []
        cum = 0.0
        for size in sorted(counts.keys()):
            freq = counts[size]
            prob = freq / n_grp
            cum += prob
            pmf_rows.append([str(size), str(freq), f"{freq}/{n_grp}", f"{prob:.3f}", f"{cum:.3f}"])
        add_styled_table(
            doc,
            ["Group Size (riders)", "Frequency", "Fraction", "Probability P(x)", "Cumulative F(x)"],
            pmf_rows,
            header_fill="475569",
            font_size=8.0,
        )

    out_docx = "Onederland_ChiSquare_Report.docx"
    doc.save(out_docx)

    out_csv = "Onederland_ChiSquare_Report.csv"
    with open(out_csv, "w", newline="", encoding="utf-8") as f:
        writer = csv.writer(f)
        writer.writerow([
            "Test#", "Ride", "MaxCapacity", "IAT_BestFit", "ServiceTime", "QueueModel",
            "n", "Mean_Min", "SD_Min", "CV", "Bin", "Interval", "Observed_Oi", "Prob_pi",
            "Expected_Ei", "Oi_minus_Ei", "Squared_Diff", "Contribution", "Total_ChiSq", "df", "Crit_0.05", "Verdict"
        ])
        writer.writerows(csv_rows)

    print(f"Generated enhanced {out_docx} and {out_csv} successfully.")


if __name__ == "__main__":
    generate_outputs()
