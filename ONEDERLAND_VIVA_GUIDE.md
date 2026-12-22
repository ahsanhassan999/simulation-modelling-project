# Onederland Ride Simulation & Chi-Square Viva Guide

**Course:** (CS-575) Modelling and Simulation — University of Karachi  
**Project:** Onederland Amusement Park Batch-Server Queue Simulation  
**Rides Studied:** Rollercoaster, Dodging Car, Drop Tower

---

## 1. What Kind of System Is Onederland?

A standard textbook queue (`M/M/1`) assumes:
- **1 person arrives** at a time.
- **1 person is served** at a time.

Your Onederland data is different — it is a **Bulk-Arrival, Batch-Server Queue**:
- **Bulk Arrivals:** Visitors arrive in **groups** (`Group Size`, e.g. 2–13 people together) separated by an `Inter-Arrival Gap (Min)`.
- **Batch Service:** Each ride waits/loads a **batch of riders** up to its **max capacity**, then runs a **Cycle Gap (Min)**.

That is why we built two dedicated pages in QueueSim Studio:
1. **`/distribution-fit`** — **Chi-Square ($\chi^2$) Goodness-of-Fit Tester** (matches manual calculations row-for-row).
2. **`/onederland`** — **Onederland Batch-Server Ride Simulator** (models group arrivals, capacity-limited batch loading, dispatch wait limits, and multi-replication stats).

---

## 2. How We Cleaned the Field Data (Important for Viva!)

Every ride has **2 separate observation sessions**. The first row of each session in Excel shows `Gap = 0` — that `0` simply means *"we started our stopwatch here"*, **not** that two groups arrived 0 minutes apart.

### Excluded Session-Start Placeholder Zeros
- **Rollercoaster:** Row 16 (`5:07`) & Row 21 (`6:43`) for Inter-Arrival; Row 16 (`5:11`) & Row 19 (`6:48`) for Cycle.
- **Dodging Car:** Row 44 (`9:19`) & Row 53 (`6:55`) for Inter-Arrival; Row 44 (`9:23`) & Row 48 (`7:06`) for Cycle.
- **Drop Tower:** Row 78 (`9:38`) & Row 90 (`6:44`) for Inter-Arrival; Row 78 (`9:40`) & Row 85 (`6:50`) for Cycle.

### Kept Genuine Zero
- **Drop Tower Row 92 (`6:45 → 6:45`, gap = `0`):** Two different groups genuinely arrived in the same minute, so this `0` **is kept**.

### Rollercoaster: All Sessions vs. Sunday Evening Only (The Toggle)
On the **Weekday** session, Rollercoaster had a **24-minute arrival gap** and a **24-minute cycle gap** because the park was quiet.

| Rollercoaster Metric | All Sessions Combined | Sunday Evening Only |
| :--- | :---: | :---: |
| **Inter-Arrival Gap** | `n = 20`, mean = **4.05**, SD = **5.08**, CV = **1.26** | `n = 16`, mean = **3.06**, SD = **2.05**, CV = **0.67** |
| **Cycle Gap** | `n = 12`, mean = **7.08**, SD = **5.60**, CV = **0.79** | `n = 10`, mean = **5.50**, SD = **1.90**, CV = **0.35** |

- **Default in the app:** **All Sessions Combined** — keeps 100% of your raw field data (no cherry-picking) and larger sample size `n`.
- **Switch toggle to Sunday Evening Only** — shows peak-hour behavior without the quiet Weekday 24-minute outlier.

---

## 3. Ride Max Capacities (From Max Observed Batch Size)

| Ride | Observed Batch Sizes | Max Capacity Used |
| :--- | :--- | :---: |
| **Rollercoaster** | 2 to 16 | **16 riders / cycle** |
| **Dodging Car** | 7 to 11 | **11 riders / cycle** |
| **Drop Tower** | 4 to 11 | **11 riders / cycle** |

---

## 4. Cleaned Baseline Statistics Summary

| Ride | Variable | `n` | Mean | Std Dev | CV ($s/\bar{x}$) | Min–Max |
| :--- | :--- | :---: | :---: | :---: | :---: | :---: |
| **Rollercoaster** | Inter-Arrival (min) | 20 | 4.050 | 5.083 | 1.255 | 1–24 |
| | Group Size | 22 | 5.818 | 3.246 | 0.558 | 2–13 |
| | Cycle Gap (min) | 12 | 7.083 | 5.600 | 0.791 | 4–24 |
| | Batch Size | 14 | 13.571 | 3.877 | 0.286 | 2–16 |
| **Dodging Car** | Inter-Arrival (min) | 24 | 1.792 | 0.884 | 0.493 | 1–4 |
| | Group Size | 26 | 3.423 | 1.137 | 0.332 | 2–5 |
| | Cycle Gap (min) | 8 | 4.613 | 1.260 | 0.273 | 3–6.9 |
| | Batch Size | 10 | 8.900 | 1.524 | 0.171 | 7–11 |
| **Drop Tower** | Inter-Arrival (min) | 17 | 2.000 | 1.732 | 0.866 | 0–6 |
| | Group Size | 19 | 3.789 | 2.551 | 0.673 | 2–10 |
| | Cycle Gap (min) | 7 | 5.786 | 1.729 | 0.299 | 3–8 |
| | Batch Size | 9 | 8.000 | 2.236 | 0.280 | 4–11 |

---

## 5. How the Chi-Square ($\chi^2$) Goodness-of-Fit Test Works

Every step shown on **`/distribution-fit`** follows the exact textbook formula:

1. **Null Hypothesis ($H_0$):** The observed data follows the tested distribution (Exponential, Normal, Uniform, or Poisson).
2. **Divide data into $k$ bins** (intervals or discrete values).
3. **Count Observed frequency ($O_i$)** in each bin.
4. **Calculate probability ($p_i$)** using the distribution's CDF/PMF with estimated parameters:
   - Exponential: $F(x) = 1 - e^{-x/\bar{x}}$ ($p = 1$ parameter: $\lambda = 1/\bar{x}$)
   - Normal: $F(x) = \Phi\!\left(\frac{x - \bar{x}}{s}\right)$ ($p = 2$ parameters: $\mu, \sigma$)
   - Uniform: $F(x) = \frac{x - a}{b - a}$ ($p = 2$ parameters: $a, b$)
   - Poisson: $P(X = x) = \frac{e^{-\lambda}\lambda^x}{x!}$ ($p = 1$ parameter: $\lambda = \bar{x}$)
5. **Compute Expected frequency:** $E_i = n \times p_i$.
6. **Merge adjacent bins if $E_i < 5$** (standard Chi-Square rule). You can toggle this ON/OFF on the page to match your teacher's exact bin layout!
7. **Sum the Chi-Square statistic:**
   $$\chi^2_{\text{calc}} = \sum_{i=1}^{k} \frac{(O_i - E_i)^2}{E_i}$$
8. **Degrees of freedom:** $df = k - 1 - p$.
9. **Decision rule (usually $\alpha = 0.05$):**
   - Look up $\chi^2_{\text{crit}}(df, \alpha)$.
   - If $\chi^2_{\text{calc}} < \chi^2_{\text{crit}}$ → **Accept $H_0$ (Good Fit)**.
   - If $\chi^2_{\text{calc}} \ge \chi^2_{\text{crit}}$ → **Reject $H_0$ (Poor Fit)**.

---

## 6. How to Demo the App on Viva / Checking Day

1. Start the app (`dotnet run --project SimulationApp/SimulationApp.csproj`) and open **`http://localhost:5058`**.
2. **Open `Chi-Square Fit` (`/distribution-fit`):**
   - Select **Rollercoaster**, **Dodging Car**, or **Drop Tower**.
   - Select the variable (**Inter-Arrival Gap**, **Group Size**, **Cycle Gap**, or **Batch Size**).
   - Compare **Exponential**, **Normal**, **Uniform**, and **Poisson** in the ranking table.
   - Click any distribution to show its **Observed vs Expected bar chart** and **step-by-step $\chi^2$ table**.
   - If the teacher gives new numbers, paste them straight into the **Raw Values** box — everything recalculates instantly.
   - Click **Export CSV** to save the table for your report.
3. **Open `Onederland Sim` (`/onederland`):**
   - Click **Simulate Rollercoaster**, or **Compare All 3 Rides** to show wait times, queue lengths, batch fill %, utilization %, and throughput (`riders/hr`) side by side.
   - Toggle **All Sessions** vs **Sunday Evening** to explain how peak load affects waiting time.
   - Show the **Queue Length $Q(t)$ chart** and **Ride Cycle Dispatch Log**.
   - Click **Export CSV** to export the cycle log.
4. **Optional Bonus:** Open **Queuing Calculator (`/calculator`)** and **Discrete Simulator (`/simulator`)** to show the general theoretical framework (`M/M/1`–`G/G/c`, Erlang-C, Pollaczek–Khinchine, Kingman, and empirical vs. analytical 95% CI validation).

---

## 7. Quick Viva Q&A Cheat Sheet

**Q: Why didn't you just use `M/M/1` for Onederland?**  
A: Because riders arrive in **groups** (bulk arrivals) and rides board **multiple people per cycle** (batch service). A single-customer `M/M/1` model would misrepresent both waiting times and ride utilization.

**Q: Why did you remove the `0` values at the start of each session?**  
A: They are stopwatch start markers, not real zero-minute gaps. Keeping them would artificially pull the mean down and distort the Chi-Square test. We *did* keep Drop Tower's `6:45 → 6:45` zero because two groups genuinely arrived in the same minute.

**Q: Why does Rollercoaster have such high standard deviation in All Sessions mode?**  
A: The quiet Weekday session had a 24-minute arrival gap and 24-minute cycle gap. When we toggle to Sunday Evening (peak) only, the cycle SD drops from **5.60 min to 1.90 min**.

**Q: What does it mean when the app says "Low df / Insufficient df" after merging?**  
A: For small samples (like Cycle Gaps with `n = 7..12`), enforcing the $E_i \ge 5$ rule leaves too few bins for $df = k - 1 - p \ge 1$. Collecting more cycles (ideally $n \ge 30$) fixes this; you can also toggle merging off to inspect raw bin contributions.

**Q: What is the difference between a fixed seed and random seed?**  
A: A fixed seed (default `42`) guarantees **reproducible results** so the teacher gets the exact same simulation numbers every time she clicks Run. Changing the seed generates a different random sample path.

