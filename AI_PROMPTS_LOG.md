# CS-575: Modelling and Simulation — AI-Assisted Development & Prompt Log

**Project Title:** QueueSim Studio (Operations Research & Queuing Simulation Suite)  
**Academic Course:** (CS-575) Modelling and Simulation  
**Course Incharge:** Dr. Shaista Rais  
**Technology Stack:** C# .NET 8, Blazor WebAssembly, HTML5, CSS3, GitHub Pages CI/CD  
**Live Application URL:** https://ahsanhassan999.github.io/simulation-modelling-project/  
**GitHub Repository:** https://github.com/ahsanhassan999/simulation-modelling-project.git  

---

## Group Members
1. **Behroz Abid** (EB-24210006001)
2. **Kanza Abbas** (EB-24210006033)
3. **Sami Ur Rehman** (EB-24210006086)
4. **Shahrukh Khan** (EB-24210006088)
5. **Syed Ahsan Hassan Rizvi** (EB-24210006096)
6. **Syeda Dua-e-Zainab** (EB-24210006120)
7. **Zainab** (EB-24210006132)

---

## Executive Summary
This document provides a chronological record of the human-AI collaborative development lifecycle used to construct **QueueSim Studio**. It details the precise user requirements (with corrected grammar), the engineering context at each phase, and the technical solutions, architectural decisions, and mathematical implementations produced by the AI assistant.

---

# Chronological Prompt & Development Log

### Prompt 1: Project Scoping, Language Selection & Free Cloud Hosting Feasibility

- **Development Phase:** Architecture & Feasibility Analysis
- **Context:**  
  The project group needed to build an Operations Research suite featuring a Discrete-Event Simulator and a Queuing Theory Calculator using C#. A primary project requirement was finding a way to host the C# program in the cloud completely free of cost for academic evaluation, without paying for expensive virtual servers.

> **User Prompt (Corrected):**  
> *"Basically, I have to make a program in C# that contains a discrete-event Simulator and a Queuing Calculator. We are currently working on the simulator separately, so we will integrate that later. First, we will start with the Queuing Calculator, focusing initially on single-server models.*  
>  
> *My main concern is whether we can host this C# application on the cloud. Since it is written in C#, is there any platform that provides free hosting for it?"*

- **AI Response & Architecture Recommendation:**  
  The AI evaluated deployment paradigms for C# applications and recommended **Blazor WebAssembly (.NET 8)**. Unlike traditional ASP.NET Core server-hosted apps, Blazor WebAssembly compiles C# code directly into WebAssembly (`.wasm`) binaries that run natively inside the client's browser. This eliminated the need for ongoing server infrastructure and allowed the entire application to be hosted for 100% free with SSL on static cloud providers (GitHub Pages, Cloudflare Pages, Netlify, or Vercel).

---

### Prompt 2: Architectural Decision & Project Setup

- **Development Phase:** Solution Initialization
- **Context:**  
  Confirming the recommended Blazor WebAssembly architecture and initializing the .NET 8 codebase.

> **User Prompt (Corrected):**  
> *"Option 1 is the best. Let's proceed with that."*

- **AI Response & Implementation:**  
  The AI initialized the solution structure using the .NET 8 CLI:
  1. Created `SimulationApp` (a modern client-side Blazor WebAssembly project).
  2. Created `SimulationApp.Tests` (an xUnit test suite for validating queuing formulas).
  3. Established the project dependencies, styling foundation with Bootstrap 5, and Google Fonts typography (`Inter` and `JetBrains Mono`).

---

### Prompt 3: Detailed Queuing Calculator Specifications & Models

- **Development Phase:** Mathematical Modeling & Core Logic
- **Context:**  
  Defining the technical specifications for single-server queuing systems ($M/M/1$, $M/G/1$, and $G/G/1$), multi-distribution comparisons, Kendall's notation input, and customizable metric visibility.

> **User Prompt (Corrected):**  
> *"There should be three single-server models:*  
> *1. **M/M/1**: The user provides the arrival rate ($\lambda$) and service rate ($\mu$).*  
> *2. **M/G/1**: Similar to M/M/1, with the addition of selecting the service time distribution.*  
> *3. **G/G/1**: The user can select probability distributions for both arrival and service processes.*  
>  
> *Users should also have the option to checkmark multiple distributions to compare them side-by-side.*  
>  
> *Furthermore, before displaying the results, provide checkboxes allowing users to choose which performance metrics to calculate and display.*  
>  
> *Additionally, allow users to type Kendall's notation directly (e.g., typing 'M', then 'M', then '1') to automatically switch to the corresponding model. The program must be interactive and update in real time."*

- **AI Response & Implementation:**  
  The AI engineered `QueuingCalculatorService.cs` and `QueuingModels.cs`, implementing:
  - **M/M/1 Model:** Exact steady-state formulas for traffic intensity $\rho = \lambda/\mu$, system idle probability $P_0 = 1 - \rho$, average customers in system $L = \lambda/(\mu - \lambda)$, customers in queue $L_q = \lambda^2 / (\mu(\mu - \lambda))$, time in system $W = 1/(\mu - \lambda)$, and waiting time in queue $W_q = \lambda / (\mu(\mu - \lambda))$.
  - **M/G/1 Model:** Implemented the **Pollaczek–Khinchine (P–K) formula**:
    $$L_q = \frac{\lambda^2 \sigma_S^2 + \rho^2}{2(1 - \rho)}, \quad W_q = \frac{L_q}{\lambda}, \quad W = W_q + \frac{1}{\mu}, \quad L = \lambda W$$
  - **G/G/1 Model:** Implemented **Kingman's Heavy-Traffic Approximation** and **Marchal's Approximation**:
    $$W_q \approx \left(\frac{\rho}{1 - \rho}\right) \left(\frac{C_A^2 + C_S^2}{2}\right) \left(\frac{1}{\mu}\right)$$
  - **Distribution Engine:** Mathematical variance and mean calculations for Exponential, Deterministic ($D$), Uniform ($U(a,b)$), and Normal ($\mathcal{N}(\mu, \sigma^2)$) distributions.
  - **User Experience:** Implemented Kendall's notation parser with auto-switching, distribution comparison checkmarks, and metric display toggles.

---

### Prompt 4: Real-Time Input Validation & Pre-Calculation Stability Warning

- **Development Phase:** Defensive UI & Real-Time Validation
- **Context:**  
  Testing showed that invalid inputs (where arrival rate $\lambda \ge \mu$, causing infinite queue build-up) only surfaced after calculation. The user requested proactive real-time detection before calculation.

> **User Prompt (Corrected):**  
> *"Why is raw code appearing on the frontend? Also, if there is a condition such as 'System unstable ($\lambda \ge \mu$). Traffic intensity $\rho = 30.000$. The queue will grow indefinitely,' can the system detect and display this warning immediately in real time, even before pressing the Calculate button?"*

- **AI Response & Implementation:**  
  1. Cleaned up Razor template rendering to ensure mathematical notation and formulas render cleanly without unparsed tags.
  2. Implemented dynamic stability detection functions (`IsLiveUnstable()` and `GetLiveRho()`). As the user adjusts parameters, the system dynamically calculates $\rho = \lambda/\mu$ on every keystroke or slider movement. If $\lambda \ge \mu$, it displays an immediate visual alert: *"Unstable ($\lambda \ge \mu$) — Traffic intensity $\rho \ge 1.00$ (queue will grow indefinitely)"*, preventing runtime errors.

---

### Prompt 5: Interactive Split-Screen Real-Time Workbench

- **Development Phase:** UI/UX Redesign & Live Reactivity
- **Context:**  
  The user requested a productivity-oriented split-screen layout where inputs and outputs coexist on the same screen, allowing immediate visual feedback when modifying variables.

> **User Prompt (Corrected):**  
> *"When the Calculate button is pressed, the screen should display a split view: the selected input variables on the left side and the calculated results on the right side. If we modify any variable on the left, the results on the right should update automatically in real time."*

- **AI Response & Implementation:**  
  The AI structured `QueuingCalculator.razor` into a responsive two-column analytical workbench:
  - **Left Panel (Inputs & Parameter Controls):** Arrival/service rate adjusters, unit converters (/min, /hr, /sec), distribution selectors, side-by-side distribution checkboxes, and metric filters.
  - **Right Panel (Dynamic Results Dashboard):** Real-time KPI summary cards ($\rho, P_0, L, L_q, W, W_q$), multi-distribution comparison table, state probability distribution chart ($P_0$ through $P_n$), and LaTeX step-by-step formula derivations. Every left-panel change triggers immediate reactive recomputation without page reload.

---

### Prompt 6: Academic Branding, Course Details & Group Member Attribution

- **Development Phase:** Academic Presentation & Metadata
- **Context:**  
  Formatting the application specifically for course evaluation under supervisor Dr. Shaista Rais, displaying all seven group members and their student registration IDs.

> **User Prompt (Corrected):**  
> *"Great. Now, redesign the home page to look distinct and professional. Also, include the course details and all group members:*  
>  
> ***Course Name:** (CS-575) Modelling and Simulation*  
> ***Course Incharge:** Dr. Shaista Rais*  
> ***Group Members:***  
> *1. Behroz Abid (EB-24210006001)*  
> *2. Kanza Abbas (EB-24210006033)*  
> *3. Sami Ur Rehman (EB-24210006086)*  
> *4. Shahrukh Khan (EB-24210006088)*  
> *5. Syed Ahsan Hassan Rizvi (EB-24210006096)*  
> *6. Syeda Dua-e-Zainab (EB-24210006120)*  
> *7. Zainab (EB-24210006132)"*

- **AI Response & Implementation:**  
  - Overhauled `Home.razor` into a dedicated academic project portal featuring course identifiers, supervisor attribution, and descriptive overview cards for both the Queuing Calculator and Discrete Event Simulator.
  - Built an interactive student roster with individual cards, student roll numbers, and distinct gradient avatar badges.
  - Added a persistent academic footer across all views in `MainLayout.razor`.

---

### Prompt 7: Frontend Bug Diagnostics & High-Contrast Badges

- **Development Phase:** Bug Fixing & CSS Diagnostics
- **Context:**  
  During testing, an unhandled error notification appeared at the bottom of the page, and badge elements appeared as blank, solid-colored rectangles.

> **User Prompt (Corrected):**  
> *"Why is the message 'An unhandled error has occurred' showing at the bottom of the page? What are these empty colored boxes? Also, please revamp the color scheme to use Material Black."*

- **AI Response & Implementation:**  
  - **Root Cause & Fix for Unhandled Error UI:** In Blazor WebAssembly, `<div id="blazor-error-ui">` in `index.html` was missing `#blazor-error-ui { display: none; }` in CSS, causing the browser to render it statically at the bottom of the page. The AI suppressed it and styled it into a floating error toast.
  - **Root Cause & Fix for Empty Color Boxes:** In Bootstrap v5.1.0, utility classes like `bg-opacity-*` are unsupported. When applying `.bg-info` with `.text-info`, the background and text colors both defaulted to solid cyan (`#0dcaf0`), rendering text invisible. The AI created custom `.tag-badge`, `.stability-badge-danger`, and `.stability-badge-success` classes with semi-transparent backgrounds and high-contrast text.
  - **Theme Update:** Applied a sleek Material Black palette across the UI.

---

### Prompt 8: Theme Preference & Aesthetic Fine-Tuning

- **Development Phase:** Design Polish
- **Context:**  
  The user evaluated the flat pitch-black palette and preferred the depth and visual hierarchy of the previous glassmorphic dark navy theme.

> **User Prompt (Corrected):**  
> *"The previous theme was good. Please revert to that."*

- **AI Response & Implementation:**  
  The AI restored the deep space navy glassmorphic design system (`#0b0f19` background, `rgba(18, 26, 43, 0.75)` frosted glass panels with `backdrop-filter: blur(12px)`, and electric cyan/purple glow accents), while preserving all previous bug fixes.

---

### Prompt 9: Cloud Deployment Strategy & CI/CD Pipeline

- **Development Phase:** Cloud Architecture & DevOps
- **Context:**  
  Preparing the production build for live cloud hosting with automated updates and SSL security.

> **User Prompt (Corrected):**  
> *"How can we deploy this application live to the cloud?"*

- **AI Response & Implementation:**  
  The AI architected an automated deployment strategy using **GitHub Pages** powered by **GitHub Actions**:
  - Authored [.github/workflows/deploy.yml](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/.github/workflows/deploy.yml) to automatically compile .NET 8 Blazor WASM code upon every `git push`.
  - Added dynamic `<base href>` rewriting based on repository name.
  - Configured Single Page Application (SPA) routing fallback (`404.html`) and `.nojekyll` bypass for the `_framework` WebAssembly directory.
  - Provided auxiliary `_redirects` and `vercel.json` configurations for alternative static hosts (Netlify / Vercel).

---

### Prompt 10: Git Repository Setup & Push Execution

- **Development Phase:** Source Control & Remote Synchronization
- **Context:**  
  Connecting the local project to the official group GitHub repository: `https://github.com/ahsanhassan999/simulation-modelling-project.git`.

> **User Prompt (Corrected):**  
> *"Here is our repository: https://github.com/ahsanhassan999/simulation-modelling-project.git  
> Can you set up Git, commit the project, and push it to this repository?"*

- **AI Response & Implementation:**  
  - Initialized Git repository, staged all 29 solution files, verified `.gitignore`, and committed to branch `main`.
  - Configured remote origin URL.
  - Diagnosed a local macOS keychain credential conflict (`hmurtaza720` vs. `ahsanhassan999`) and guided the user through seamless browser authentication via GitHub CLI (`gh auth login`), successfully pushing the code.

---

### Prompt 11: GitHub Pages Activation & Live Production Verification

- **Development Phase:** Production Deployment & Verification
- **Context:**  
  The user provided a screenshot of the GitHub Pages repository settings showing the build source was set to 'Deploy from a branch' instead of 'GitHub Actions', preventing the custom WebAssembly pipeline from executing.

> **User Prompt (Corrected):**  
> *(User provided a screenshot of the GitHub Pages settings page showing 'Build and deployment source' set to 'Deploy from a branch'.)*

- **AI Response & Implementation:**  
  - The AI updated the repository's Pages build type to `workflow` (GitHub Actions) via the GitHub API.
  - Triggered and monitored workflow run `35534668570`. The pipeline compiled .NET 8 WebAssembly binaries and deployed the site in 58 seconds.
  - Verified live deployment using HTTP/2 requests, confirming HTTP `200 OK` on both the main application entry point and the WebAssembly runtime:  
    👉 **Live URL:** https://ahsanhassan999.github.io/simulation-modelling-project/

---

### Prompt 12: Codebase Audit & Discrete-Event Simulator Architectural Planning

- **Development Phase:** Phase 2 Architecture & Technical Design
- **Context:**  
  After completing the analytical Queuing Theory Calculator, the team initiated Phase 2 to design and integrate a full Discrete-Event Simulation (DES) engine capable of validating theoretical queuing metrics through stochastic experimentation.

> **User Prompt (Refined Technical Formulation):**  
> *"Perform a comprehensive architectural audit of the existing solution and formulate a phased engineering plan for integrating the Discrete-Event Simulator module, reusing existing domain models where appropriate."*

- **AI Response & Technical Implementation:**  
  - Audited `QueuingModels.cs`, `QueuingCalculatorService.cs`, `QueuingCalculator.razor`, and the CI/CD workflow.
  - Resolved a string interpolation defect in `CalculateMGC`, removed unused Blazor template artifacts (`NavMenu.razor`, `weather.json`), and added automated `dotnet test` execution to [.github/workflows/deploy.yml](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/.github/workflows/deploy.yml).
  - Designed and implemented the modular DES engine using **Next-Event Time Advance** with a `PriorityQueue`-backed Future Event List (FEL), seeded `RandomVariateGenerator` (Exponential, Deterministic, Uniform, Normal, Gamma), multi-replication Monte Carlo execution with **95% Student-$t$ confidence intervals**, and pure SVG time-series charts (`SimulationModels.cs`, `RandomVariateGenerator.cs`, `DiscreteEventSimulatorService.cs`, `SimulationStateService.cs`).

---

### Prompt 13: Onederland Field Data Modeling & Chi-Square (χ²) Goodness-of-Fit Reporting

- **Development Phase:** Statistical Validation & Empirical Input Modeling
- **Context:**  
  Field observations were collected across three Onederland amusement park rides (**Rollercoaster**, **Dodging Car**, and **Drop Tower**), capturing bulk group arrivals, batch capacities (`16`, `11`, and `11` riders respectively), and a fixed deterministic ride duration of `2.0 minutes`.

> **User Prompt (Refined Technical Formulation):**  
> *"Analyze the collected Onederland field dataset across Rollercoaster, Dodging Car, and Drop Tower. Clean placeholder session-start zeros, account for the fixed 2-minute deterministic service time, and generate a printable Chi-Square ($\chi^2$) goodness-of-fit report with complete raw reading tables, worked step-by-step calculations, and empirical group-size PMFs for viva verification."*

- **AI Response & Technical Implementation:**  
  - Documented the physical **Bulk-Arrival, Batch-Server** workflow where batches share a common Start Time, run for exactly `2.0 minutes` (Deterministic `D`, folding negligible load/unload time into the fixed service duration), and remain idle when demand is insufficient.
  - Cleaned all arrival datasets into whole-number minutes, excluding session-start marker zeros while retaining Drop Tower's genuine same-minute arrival (`0 min` gap).
  - Authored `generate_chisquare_report.py` to generate [Onederland_ChiSquare_Report.docx](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/Onederland_ChiSquare_Report.docx) and [Onederland_ChiSquare_Report.csv](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/Onederland_ChiSquare_Report.csv) containing raw Arrival & Service readings (Arrival, Start, End, Service Time, Batch Size), candidate comparisons (`Exponential`, `Normal`, `Uniform`), worked bin-by-bin $\chi^2$ tables ($\alpha = 0.05$, $k = 4$ bins), and empirical Group Size PMFs.

---

### Prompt 14: Multi-Class Priority Queuing Support (FIFO, Non-Preemptive & Preemptive)

- **Development Phase:** Queuing Discipline Enhancement
- **Context:**  
  Course evaluation guidelines required both the analytical calculator and the discrete-event simulator to support queue disciplines both **without priority (FIFO)** and **with priority**.

> **User Prompt (Refined Technical Formulation):**  
> *"Extend both the analytical Queuing Calculator and the Discrete-Event Simulator to support selectable queue disciplines: Without Priority (FIFO), With Priority (Non-Preemptive), and With Priority (Preemptive-Resume), displaying per-class performance metrics and empirical-versus-analytical validation."*

- **AI Response & Technical Implementation:**  
  - Added `QueueDiscipline`, `PriorityClassConfig` (`P1 High / VIP`, `P2 Medium`, `P3 Low / Regular`), and `PriorityClassMetrics` to [QueuingModels.cs](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Models/QueuingModels.cs).
  - Implemented **Cobham's Non-Preemptive Priority** and **Preemptive-Resume Priority** formulas across all six queuing models in [QueuingCalculatorService.cs](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Services/QueuingCalculatorService.cs), validated against the queuing conservation law.
  - Upgraded [DiscreteEventSimulatorService.cs](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Services/DiscreteEventSimulatorService.cs) with priority-ordered queue insertion, departure cancellation for preempted customers, remaining service-time resumption, color-coded `P1/P2/P3` badges, and dedicated xUnit tests in `PriorityQueuingTests.cs`.

---

### Prompt 15: Unified Onederland Ride Simulator & Multi-Ride Comparison Workflow

- **Development Phase:** Architectural Consolidation & UX Refinement
- **Context:**  
  Having separate pages for the generic DES engine and the Onederland ride simulator introduced redundant workflows. The team consolidated both into a single unified simulation studio.

> **User Prompt (Refined Technical Formulation):**  
> *"Consolidate the separate Onederland and Discrete-Event simulators into a single unified Onederland Ride Simulator featuring a multi-step setup wizard: multi-ride selection for side-by-side comparison, general and batch-processing parameters, and interactive arrival and service distribution configuration cards. Ensure multi-ride comparison renders complete per-ride report sections rather than only a summary row."*

- **AI Response & Technical Implementation:**  
  - Removed duplicate `OnederlandSimulator.razor` and unified routing (`/simulator` and `/onederland`) in [Simulator.razor](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Pages/Simulator.razor).
  - Designed a 4-step configuration wizard covering: (1) multi-select ride cards (`Rollercoaster`, `Dodging Car`, `Drop Tower`), (2) general, batch-processing, and priority discipline settings, (3) interactive arrival distribution cards, and (4) interactive service distribution cards.
  - Updated multi-ride execution to run independent full simulations per selected ride, honoring the selected service distribution, with an **All Rides** stacked toggle, individual ride switchers, and per-ride CSV exports.

---

### Prompt 16: Customer-Level Simulation Report & Analytics Tables

- **Development Phase:** Reporting & Viva Transparency
- **Context:**  
  To support manual step-by-step auditing during the viva examination, the team required textbook-style tabular outputs exposing every customer's random numbers, event timestamps, waiting-time distribution, and hourly metrics.

> **User Prompt (Refined Technical Formulation):**  
> *"Add a comprehensive customer-level Simulation Report view displaying: (1) the independent random number table, (2) a per-customer event table with generated interarrival, arrival, service, start, end, waiting, response, turnaround times, and queue length, (3) computed performance measures, (4) waiting-time distribution histogram, and (5) hourly period breakdown with CSV export."*

- **AI Response & Technical Implementation:**  
  - Extended `RandomVariateGenerator` and `SimulationSession` to capture `RandomArrival`, `RandomService`, `InterArrivalTime`, `ResponseTime`, and `QueueLengthAtArrival` per served customer.
  - Built [FullSimulationReport.razor](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Components/Simulator/FullSimulationReport.razor) presenting all five structured analytical sections alongside one-click CSV export via `download.js`.

---

### Prompt 17: UI Consolidation, Default Configuration & Branding Standardization

- **Development Phase:** Presentation Polish
- **Context:**  
  Streamlining labels and removing redundant badges/cards from the landing page and navigation bar prior to final submission.

> **User Prompt (Refined Technical Formulation):**  
> *"Standardize the arrival distribution default for all three rides to Exponential, rename 'Discrete Event Simulator' to 'Onederland Ride Simulator' across navigation and cards, and remove redundant buttons and live-status badges from the home page for a cleaner academic presentation."*

- **AI Response & Technical Implementation:**  
  - Standardized all three ride presets to default to `Exponential` interarrival times (`M/D/1 Batch`).
  - Removed duplicate quick-launch panels and extraneous status badges from [Home.razor](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Pages/Home.razor), [MainLayout.razor](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Layout/MainLayout.razor), and [QueuingCalculator.razor](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Pages/QueuingCalculator.razor).

---

### Prompt 18: Standalone Windows x64 Executable Packaging & Runtime Asset Verification

- **Development Phase:** Cross-Platform Packaging & Distribution
- **Context:**  
  Course submission required a working standalone Windows executable (`.exe`) accompanying the soft-copy project archive and GitHub repository.

> **User Prompt (Refined Technical Formulation):**  
> *"Package the Blazor WebAssembly application as a self-contained Windows x64 executable (`QueueSimStudio.exe`) with a setup guide, push the distribution archive to GitHub, and diagnose why the initial build remained stuck on the WebAssembly loading screen."*

- **AI Response & Technical Implementation:**  
  - Created the `QueueSimLauncher` .NET 8 host serving the compiled `wwwroot/` directory via `HttpListener` with automatic browser launch and SPA route fallback; authored [HOW_TO_RUN_EXE.md](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/HOW_TO_RUN_EXE.md).
  - Diagnosed the loading hang: MSBuild's `<None Include="wwwroot\**\*">` glob silently dropped 57 critical `_framework/` assets (including `dotnet.native.wasm`, `System.Private.CoreLib.wasm`, and `icudt_*.dat`) during single-file publishing.
  - Replaced the glob with a direct full-directory copy post-publish, added explicit 404 logging for missing static assets in [QueueSimLauncher/Program.cs](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/QueueSimLauncher/Program.cs), verified **42/42 `blazor.boot.json` resources present (136 `_framework/` files, 0 missing)**, and pushed [QueueSimStudio-Windows-x64.zip](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/releases/QueueSimStudio-Windows-x64.zip) to `origin/main`.

---

### Prompt 19: Poisson CP Lookup Auto-Stopping & Direct Exponential Formula Alignment

- **Development Phase:** Evaluation Alignment & Formula Verification
- **Context:**  
  During instructor verification, two classroom-convention requirements were identified: (1) customer generation should stop automatically when the Poisson Cumulative Probability (CP) lookup table reaches `1.0000` (eliminating the manual customer-count input), and (2) exponential variate generation in Rate mode must match the instructor's manual calculator formula directly (`-λ ln(R)` and `-μ ln(R)`).

> **User Prompt (Refined Technical Formulation):**  
> *"Replace the manual 'Number of Customers / Groups' input with automatic stopping governed by the Poisson Cumulative Probability (CP) lookup table reaching 1.0000, display the generated CP lookup table in the report, and update Exponential variate generation to match the direct `-λ ln(R)` and `-μ ln(R)` evaluation formula in the simulator's Rate mode."*

- **AI Response & Technical Implementation:**  
  - Implemented `SimulationSession.BuildPoissonCpLookupTable(double lambda)` (recurrence from `k = 0` until `round(CP, 4) == 1.0000`, e.g., yielding **12 customers** for `λ = 2.8`, **10** for `λ = 1.65`, and **13** for `λ = 3.0`).
  - Replaced the manual customer-count input in [Simulator.razor](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Pages/Simulator.razor) with a live read-only readout and rendered the full **CP Lookup Table** at the top of [FullSimulationReport.razor](file:///Users/hassanrizvi/Simulation%20&%20Modulling%20Project/SimulationApp/Components/Simulator/FullSimulationReport.razor).
  - Updated `SampleExponential` to use `-ln(R) / rate` and added `SampleExponentialDirect` (`-multiplier × ln(R)`) controlled via `UseDirectRateFormula = true` in the simulator's Rate mode.
  - Verified with **37/37 passing xUnit tests**, rebuilt and re-verified the Windows `.exe` package, and pushed to `origin/main`.
