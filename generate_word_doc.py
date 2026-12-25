import docx
from docx.shared import Inches, Pt, RGBColor
from docx.enum.text import WD_ALIGN_PARAGRAPH
from docx.enum.table import WD_TABLE_ALIGNMENT, WD_ALIGN_VERTICAL
from docx.oxml import OxmlElement, parse_xml
from docx.oxml.ns import nsdecls, qn

def set_cell_shading(cell, color_hex):
    shading_elm = parse_xml(f'<w:shd {nsdecls("w")} w:fill="{color_hex}"/>')
    cell._tc.get_or_add_tcPr().append(shading_elm)

def set_cell_margins(cell, top=140, bottom=140, left=180, right=180):
    tcPr = cell._tc.get_or_add_tcPr()
    tcMar = OxmlElement('w:tcMar')
    for margin_name, val in [('top', top), ('bottom', bottom), ('left', left), ('right', right)]:
        node = OxmlElement(f'w:{margin_name}')
        node.set(qn('w:w'), str(val))
        node.set(qn('w:type'), 'dxa')
        tcMar.append(node)
    tcPr.append(tcMar)

def create_document():
    doc = docx.Document()
    
    # Page setup - 1 inch margins
    sections = doc.sections
    for section in sections:
        section.top_margin = Inches(1.0)
        section.bottom_margin = Inches(1.0)
        section.left_margin = Inches(1.0)
        section.right_margin = Inches(1.0)
        
    # Styles
    normal_style = doc.styles['Normal']
    normal_font = normal_style.font
    normal_font.name = 'Calibri'
    normal_font.size = Pt(11)
    normal_font.color.rgb = RGBColor(33, 37, 41)
    
    # Title
    title_p = doc.add_paragraph()
    title_p.paragraph_format.space_before = Pt(0)
    title_p.paragraph_format.space_after = Pt(4)
    run_course = title_p.add_run("CS-575: Modelling and Simulation\n")
    run_course.font.size = Pt(13)
    run_course.font.bold = True
    run_course.font.color.rgb = RGBColor(14, 116, 144) # Deep Cyan
    
    run_title = title_p.add_run("AI-Assisted Development & Prompt Log")
    run_title.font.size = Pt(22)
    run_title.font.bold = True
    run_title.font.color.rgb = RGBColor(15, 23, 42) # Deep Slate
    
    # Subtitle / Metadata
    sub_p = doc.add_paragraph()
    sub_p.paragraph_format.space_before = Pt(0)
    sub_p.paragraph_format.space_after = Pt(14)
    r1 = sub_p.add_run("Project Title: ")
    r1.bold = True
    sub_p.add_run("QueueSim Studio (Operations Research & Queuing Simulation Suite)\n")
    r2 = sub_p.add_run("Course Incharge: ")
    r2.bold = True
    sub_p.add_run("Dr. Shaista Rais\n")
    r3 = sub_p.add_run("Technology Stack: ")
    r3.bold = True
    sub_p.add_run("C# .NET 8, Blazor WebAssembly, HTML5, CSS3, GitHub Pages CI/CD\n")
    r4 = sub_p.add_run("Live URL: ")
    r4.bold = True
    r4_link = sub_p.add_run("https://ahsanhassan999.github.io/simulation-modelling-project/\n")
    r4_link.font.color.rgb = RGBColor(37, 99, 235)
    r4_link.underline = True
    r5 = sub_p.add_run("GitHub Repository: ")
    r5.bold = True
    r5_link = sub_p.add_run("https://github.com/ahsanhassan999/simulation-modelling-project.git")
    r5_link.font.color.rgb = RGBColor(37, 99, 235)
    r5_link.underline = True

    # Divider line
    div_p = doc.add_paragraph()
    div_p.paragraph_format.space_before = Pt(0)
    div_p.paragraph_format.space_after = Pt(12)
    pBdr = parse_xml(r'<w:pBdr xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main"><w:bottom w:val="single" w:sz="12" w:space="1" w:color="0284C7"/></w:pBdr>')
    div_p._p.get_or_add_pPr().append(pBdr)

    # Group Members Table
    h2 = doc.add_heading(level=2)
    h2.paragraph_format.space_before = Pt(12)
    h2.paragraph_format.space_after = Pt(6)
    r_h2 = h2.add_run("Project Group Members")
    r_h2.font.color.rgb = RGBColor(15, 23, 42)

    table = doc.add_table(rows=8, cols=3)
    table.alignment = WD_TABLE_ALIGNMENT.CENTER
    table.autofit = False

    headers = ["Sr.", "Student Name", "Roll / Registration Number"]
    col_widths = [Inches(0.6), Inches(3.2), Inches(2.6)]

    hdr_cells = table.rows[0].cells
    for i, title in enumerate(headers):
        hdr_cells[i].text = title
        set_cell_shading(hdr_cells[i], "1E293B") # Dark slate
        hdr_cells[i].paragraphs[0].runs[0].font.bold = True
        hdr_cells[i].paragraphs[0].runs[0].font.color.rgb = RGBColor(255, 255, 255)
        set_cell_margins(hdr_cells[i], top=120, bottom=120, left=140, right=140)

    members = [
        ("1", "Behroz Abid", "EB-24210006001"),
        ("2", "Kanza Abbas", "EB-24210006033"),
        ("3", "Sami Ur Rehman", "EB-24210006086"),
        ("4", "Shahrukh Khan", "EB-24210006088"),
        ("5", "Syed Ahsan Hassan Rizvi", "EB-24210006096"),
        ("6", "Syeda Dua-e-Zainab", "EB-24210006120"),
        ("7", "Zainab", "EB-24210006132"),
    ]

    for row_idx, data in enumerate(members, start=1):
        row_cells = table.rows[row_idx].cells
        for col_idx, text in enumerate(data):
            row_cells[col_idx].text = text
            set_cell_margins(row_cells[col_idx], top=80, bottom=80, left=140, right=140)
            if row_idx % 2 == 0:
                set_cell_shading(row_cells[col_idx], "F8FAFC")

    for row in table.rows:
        for idx, width in enumerate(col_widths):
            row.cells[idx].width = width

    # Executive Summary
    doc.add_paragraph().paragraph_format.space_after = Pt(6)
    h_exec = doc.add_heading(level=2)
    h_exec.paragraph_format.space_before = Pt(16)
    h_exec.paragraph_format.space_after = Pt(6)
    r_exec = h_exec.add_run("Executive Summary")
    r_exec.font.color.rgb = RGBColor(15, 23, 42)

    p_summary = doc.add_paragraph()
    p_summary.paragraph_format.space_after = Pt(16)
    p_summary.add_run(
        "This document provides a complete, chronological record of the human-AI collaborative "
        "development lifecycle utilized to create QueueSim Studio. It details the precise user prompts "
        "(with grammatical refinement), the contextual engineering problem at each step, and the corresponding "
        "architectural, mathematical, and user-interface solutions generated by the AI assistant."
    )

    # Chronological Prompts Section
    h_prompts = doc.add_heading(level=1)
    h_prompts.paragraph_format.space_before = Pt(18)
    h_prompts.paragraph_format.space_after = Pt(10)
    r_phead = h_prompts.add_run("Chronological Prompt & Implementation Log")
    r_phead.font.color.rgb = RGBColor(14, 116, 144)

    prompts_data = [
        {
            "num": "1",
            "title": "Project Scoping, Language Selection & Free Cloud Hosting Feasibility",
            "phase": "Architecture & Feasibility Analysis",
            "context": "The project group needed to build an Operations Research suite featuring a Discrete-Event Simulator and a Queuing Theory Calculator using C#. A primary requirement was finding a way to host the C# program in the cloud completely free of cost for academic evaluation, without paying for expensive virtual servers.",
            "prompt": "Basically, I have to make a program in C# that contains a discrete-event Simulator and a Queuing Calculator. We are currently working on the simulator separately, so we will integrate that later. First, we will start with the Queuing Calculator, focusing initially on single-server models.\n\nMy main concern is whether we can host this C# application on the cloud. Since it is written in C#, is there any platform that provides free hosting for it?",
            "response": "The AI evaluated deployment paradigms for C# applications and recommended Blazor WebAssembly (.NET 8). Unlike traditional ASP.NET Core server-hosted apps, Blazor WebAssembly compiles C# code directly into WebAssembly (.wasm) binaries that run natively inside the client's browser. This eliminated the need for ongoing server infrastructure and allowed the entire application to be hosted for 100% free with SSL on static cloud providers (GitHub Pages, Cloudflare Pages, Netlify, or Vercel)."
        },
        {
            "num": "2",
            "title": "Architectural Decision & Project Setup",
            "phase": "Solution Initialization",
            "context": "Confirming the recommended Blazor WebAssembly architecture and initializing the .NET 8 codebase.",
            "prompt": "Option 1 is the best. Let's proceed with that.",
            "response": "The AI initialized the solution structure using the .NET 8 CLI:\n1. Created SimulationApp (a modern client-side Blazor WebAssembly project).\n2. Created SimulationApp.Tests (an xUnit test suite for validating queuing formulas).\n3. Established the project dependencies, styling foundation with Bootstrap 5, and Google Fonts typography (Inter and JetBrains Mono)."
        },
        {
            "num": "3",
            "title": "Detailed Queuing Calculator Specifications & Models",
            "phase": "Mathematical Modeling & Core Logic",
            "context": "Defining the technical specifications for single-server queuing systems (M/M/1, M/G/1, and G/G/1), multi-distribution comparisons, Kendall's notation input, and customizable metric visibility.",
            "prompt": "There should be three single-server models:\n1. M/M/1: The user provides the arrival rate (λ) and service rate (μ).\n2. M/G/1: Similar to M/M/1, with the addition of selecting the service time distribution.\n3. G/G/1: The user can select probability distributions for both arrival and service processes.\n\nUsers should also have the option to checkmark multiple distributions to compare them side-by-side.\n\nFurthermore, before displaying the results, provide checkboxes allowing users to choose which performance metrics to calculate and display.\n\nAdditionally, allow users to type Kendall's notation directly (e.g., typing 'M', then 'M', then '1') to automatically switch to the corresponding model. The program must be interactive and update in real time.",
            "response": "The AI engineered QueuingCalculatorService.cs and QueuingModels.cs, implementing:\n• M/M/1 Model: Exact steady-state formulas for traffic intensity ρ = λ/μ, system idle probability P₀ = 1 - ρ, average customers in system L = λ/(μ - λ), customers in queue Lq = λ² / (μ(μ - λ)), time in system W = 1/(μ - λ), and waiting time in queue Wq = λ / (μ(μ - λ)).\n• M/G/1 Model: Implemented the Pollaczek–Khinchine (P–K) formula: Lq = (λ²σ_S² + ρ²) / (2(1 - ρ)), Wq = Lq/λ, W = Wq + 1/μ, L = λW.\n• G/G/1 Model: Implemented Kingman's Heavy-Traffic Approximation and Marchal's Approximation: Wq ≈ [ρ / (1 - ρ)] · [(C_A² + C_S²) / 2] · (1/μ).\n• Distribution Engine: Variance and mean calculations for Exponential, Deterministic (D), Uniform (U(a,b)), and Normal (N(μ, σ²)) distributions.\n• User Experience: Implemented Kendall's notation parser with auto-switching, distribution comparison checkmarks, and metric display toggles."
        },
        {
            "num": "4",
            "title": "Real-Time Input Validation & Pre-Calculation Stability Warning",
            "phase": "Defensive UI & Real-Time Validation",
            "context": "Testing showed that invalid inputs (where arrival rate λ ≥ μ, causing infinite queue build-up) only surfaced after calculation. The user requested proactive real-time detection before calculation.",
            "prompt": "Why is raw code appearing on the frontend? Also, if there is a condition such as 'System unstable (λ ≥ μ). Traffic intensity ρ = 30.000. The queue will grow indefinitely,' can the system detect and display this warning immediately in real time, even before pressing the Calculate button?",
            "response": "1. Cleaned up Razor template rendering to ensure mathematical notation and formulas render cleanly without unparsed tags.\n2. Implemented dynamic stability detection functions (IsLiveUnstable() and GetLiveRho()). As the user adjusts parameters, the system dynamically calculates ρ = λ/μ on every keystroke or slider movement. If λ ≥ μ, it displays an immediate visual alert: 'Unstable (λ ≥ μ) — Traffic intensity ρ ≥ 1.00 (queue will grow indefinitely)', preventing runtime errors."
        },
        {
            "num": "5",
            "title": "Interactive Split-Screen Real-Time Workbench",
            "phase": "UI/UX Redesign & Live Reactivity",
            "context": "The user requested a productivity-oriented split-screen layout where inputs and outputs coexist on the same screen, allowing immediate visual feedback when modifying variables.",
            "prompt": "When the Calculate button is pressed, the screen should display a split view: the selected input variables on the left side and the calculated results on the right side. If we modify any variable on the left, the results on the right should update automatically in real time.",
            "response": "The AI structured QueuingCalculator.razor into a responsive two-column analytical workbench:\n• Left Panel (Inputs & Parameter Controls): Arrival/service rate adjusters, unit converters (/min, /hr, /sec), distribution selectors, side-by-side distribution checkboxes, and metric filters.\n• Right Panel (Dynamic Results Dashboard): Real-time KPI summary cards (ρ, P₀, L, Lq, W, Wq), multi-distribution comparison table, state probability distribution chart (P₀ through Pn), and LaTeX step-by-step formula derivations. Every left-panel change triggers immediate reactive recomputation without page reload."
        },
        {
            "num": "6",
            "title": "Academic Branding, Course Details & Group Member Attribution",
            "phase": "Academic Presentation & Metadata",
            "context": "Formatting the application specifically for course evaluation under supervisor Dr. Shaista Rais, displaying all seven group members and their student registration IDs.",
            "prompt": "Great. Now, redesign the home page to look distinct and professional. Also, include the course details and all group members:\n\nCourse Name: (CS-575) Modelling and Simulation\nCourse Incharge: Dr. Shaista Rais\nGroup Members:\n1. Behroz Abid (EB-24210006001)\n2. Kanza Abbas (EB-24210006033)\n3. Sami Ur Rehman (EB-24210006086)\n4. Shahrukh Khan (EB-24210006088)\n5. Syed Ahsan Hassan Rizvi (EB-24210006096)\n6. Syeda Dua-e-Zainab (EB-24210006120)\n7. Zainab (EB-24210006132)",
            "response": "• Overhauled Home.razor into a dedicated academic project portal featuring course identifiers, supervisor attribution, and descriptive overview cards for both the Queuing Calculator and Discrete Event Simulator.\n• Built an interactive student roster with individual cards, student roll numbers, and distinct gradient avatar badges.\n• Added a persistent academic footer across all views in MainLayout.razor."
        },
        {
            "num": "7",
            "title": "Frontend Bug Diagnostics & High-Contrast Badges",
            "phase": "Bug Fixing & CSS Diagnostics",
            "context": "During testing, an unhandled error notification appeared at the bottom of the page, and badge elements appeared as blank, solid-colored rectangles.",
            "prompt": "Why is the message 'An unhandled error has occurred' showing at the bottom of the page? What are these empty colored boxes? Also, please revamp the color scheme to use Material Black.",
            "response": "• Root Cause & Fix for Unhandled Error UI: In Blazor WebAssembly, <div id=\"blazor-error-ui\"> in index.html was missing #blazor-error-ui { display: none; } in CSS, causing the browser to render it statically at the bottom of the page. The AI suppressed it and styled it into a floating error toast.\n• Root Cause & Fix for Empty Color Boxes: In Bootstrap v5.1.0, utility classes like bg-opacity-* are unsupported. When applying .bg-info with .text-info, the background and text colors both defaulted to solid cyan (#0dcaf0), rendering text invisible. The AI created custom .tag-badge, .stability-badge-danger, and .stability-badge-success classes with semi-transparent backgrounds and high-contrast text.\n• Theme Update: Applied a sleek Material Black palette across the UI."
        },
        {
            "num": "8",
            "title": "Theme Preference & Aesthetic Fine-Tuning",
            "phase": "Design Polish",
            "context": "The user evaluated the flat pitch-black palette and preferred the depth and visual hierarchy of the previous glassmorphic dark navy theme.",
            "prompt": "The previous theme was good. Please revert to that.",
            "response": "The AI restored the deep space navy glassmorphic design system (#0b0f19 background, rgba(18, 26, 43, 0.75) frosted glass panels with backdrop-filter: blur(12px), and electric cyan/purple glow accents), while preserving all previous bug fixes."
        },
        {
            "num": "9",
            "title": "Cloud Deployment Strategy & CI/CD Pipeline",
            "phase": "Cloud Architecture & DevOps",
            "context": "Preparing the production build for live cloud hosting with automated updates and SSL security.",
            "prompt": "How can we deploy this application live to the cloud?",
            "response": "The AI architected an automated deployment strategy using GitHub Pages powered by GitHub Actions:\n• Authored deploy.yml to automatically compile .NET 8 Blazor WASM code upon every git push.\n• Added dynamic <base href> rewriting based on repository name.\n• Configured Single Page Application (SPA) routing fallback (404.html) and .nojekyll bypass for the _framework WebAssembly directory.\n• Provided auxiliary _redirects and vercel.json configurations for alternative static hosts (Netlify / Vercel)."
        },
        {
            "num": "10",
            "title": "Git Repository Setup & Push Execution",
            "phase": "Source Control & Remote Synchronization",
            "context": "Connecting the local project to the official group GitHub repository: https://github.com/ahsanhassan999/simulation-modelling-project.git.",
            "prompt": "Here is our repository: https://github.com/ahsanhassan999/simulation-modelling-project.git\nCan you set up Git, commit the project, and push it to this repository?",
            "response": "• Initialized Git repository, staged all 29 solution files, verified .gitignore, and committed to branch main.\n• Configured remote origin URL.\n• Diagnosed a local macOS keychain credential conflict (hmurtaza720 vs. ahsanhassan999) and guided the user through seamless browser authentication via GitHub CLI (gh auth login), successfully pushing the code."
        },
        {
            "num": "11",
            "title": "GitHub Pages Activation & Live Production Verification",
            "phase": "Production Deployment & Verification",
            "context": "The user provided a screenshot of the GitHub Pages repository settings showing the build source was set to 'Deploy from a branch' instead of 'GitHub Actions', preventing the custom WebAssembly pipeline from executing.",
            "prompt": "(User provided a screenshot of the GitHub Pages settings page showing 'Build and deployment source' set to 'Deploy from a branch'.)",
            "response": "• The AI updated the repository's Pages build type to workflow (GitHub Actions) via the GitHub API.\n• Triggered and monitored workflow run 35534668570. The pipeline compiled .NET 8 WebAssembly binaries and deployed the site in 58 seconds.\n• Verified live deployment using HTTP/2 requests, confirming HTTP 200 OK on both the main application entry point and the WebAssembly runtime:\nLive URL: https://ahsanhassan999.github.io/simulation-modelling-project/"
        },
        {
            "num": "12",
            "title": "Codebase Audit & Discrete-Event Simulator Architectural Planning",
            "phase": "Phase 2 Architecture & Technical Design",
            "context": "After completing the analytical Queuing Theory Calculator, the team initiated Phase 2 to design and integrate a full Discrete-Event Simulation (DES) engine capable of validating theoretical queuing metrics through stochastic experimentation.",
            "prompt": "Perform a comprehensive architectural audit of the existing solution and formulate a phased engineering plan for integrating the Discrete-Event Simulator module, reusing existing domain models where appropriate.",
            "response": "• Audited QueuingModels.cs, QueuingCalculatorService.cs, QueuingCalculator.razor, and the CI/CD workflow.\n• Resolved a string interpolation defect in CalculateMGC, removed unused Blazor template artifacts (NavMenu.razor, weather.json), and added automated dotnet test execution to deploy.yml.\n• Designed and implemented the modular DES engine using Next-Event Time Advance with a PriorityQueue-backed Future Event List (FEL), seeded RandomVariateGenerator (Exponential, Deterministic, Uniform, Normal, Gamma), multi-replication Monte Carlo execution with 95% Student-t confidence intervals, and pure SVG time-series charts."
        },
        {
            "num": "13",
            "title": "Onederland Field Data Modeling & Chi-Square (χ²) Goodness-of-Fit Reporting",
            "phase": "Statistical Validation & Empirical Input Modeling",
            "context": "Field observations were collected across three Onederland amusement park rides (Rollercoaster, Dodging Car, and Drop Tower), capturing bulk group arrivals, batch capacities (16, 11, and 11 riders), and a fixed deterministic ride duration of 2.0 minutes.",
            "prompt": "Analyze the collected Onederland field dataset across Rollercoaster, Dodging Car, and Drop Tower. Clean placeholder session-start zeros, account for the fixed 2-minute deterministic service time, and generate a printable Chi-Square (χ²) goodness-of-fit report with complete raw reading tables, worked step-by-step calculations, and empirical group-size PMFs for viva verification.",
            "response": "• Documented the Bulk-Arrival, Batch-Server workflow where batches share a common Start Time, run for exactly 2.0 minutes (Deterministic D, folding negligible load/unload time into the fixed service duration), and remain idle when demand is insufficient.\n• Cleaned all arrival datasets into whole-number minutes, excluding session-start marker zeros while retaining Drop Tower's genuine same-minute arrival (0 min gap).\n• Authored generate_chisquare_report.py to generate Onederland_ChiSquare_Report.docx and .csv with raw Arrival & Service readings (Arrival, Start, End, Service Time, Batch Size), candidate comparisons (Exponential, Normal, Uniform), worked bin-by-bin χ² tables (α = 0.05, k = 4 bins), and empirical Group Size PMFs."
        },
        {
            "num": "14",
            "title": "Multi-Class Priority Queuing Support (FIFO, Non-Preemptive & Preemptive)",
            "phase": "Queuing Discipline Enhancement",
            "context": "Course evaluation guidelines required both the analytical calculator and the discrete-event simulator to support queue disciplines both without priority (FIFO) and with priority.",
            "prompt": "Extend both the analytical Queuing Calculator and the Discrete-Event Simulator to support selectable queue disciplines: Without Priority (FIFO), With Priority (Non-Preemptive), and With Priority (Preemptive-Resume), displaying per-class performance metrics and empirical-versus-analytical validation.",
            "response": "• Added QueueDiscipline, PriorityClassConfig (P1 High/VIP, P2 Medium, P3 Low/Regular), and PriorityClassMetrics to QueuingModels.cs.\n• Implemented Cobham's Non-Preemptive Priority and Preemptive-Resume Priority formulas across all six queuing models in QueuingCalculatorService.cs, validated against the queuing conservation law.\n• Upgraded DiscreteEventSimulatorService.cs with priority-ordered queue insertion, departure cancellation for preempted customers, remaining service-time resumption, color-coded P1/P2/P3 badges, and dedicated xUnit tests in PriorityQueuingTests.cs."
        },
        {
            "num": "15",
            "title": "Unified Onederland Ride Simulator & Multi-Ride Comparison Workflow",
            "phase": "Architectural Consolidation & UX Refinement",
            "context": "Having separate pages for the generic DES engine and the Onederland ride simulator introduced redundant workflows. The team consolidated both into a single unified simulation studio.",
            "prompt": "Consolidate the separate Onederland and Discrete-Event simulators into a single unified Onederland Ride Simulator featuring a multi-step setup wizard: multi-ride selection for side-by-side comparison, general and batch-processing parameters, and interactive arrival and service distribution configuration cards. Ensure multi-ride comparison renders complete per-ride report sections rather than only a summary row.",
            "response": "• Removed duplicate OnederlandSimulator.razor and unified routing (/simulator and /onederland) in Simulator.razor.\n• Designed a 4-step configuration wizard: (1) multi-select ride cards (Rollercoaster, Dodging Car, Drop Tower), (2) general, batch-processing, and priority discipline settings, (3) interactive arrival distribution cards, and (4) interactive service distribution cards.\n• Updated multi-ride execution to run independent full simulations per selected ride, honoring the selected service distribution, with an All Rides stacked toggle, individual ride switchers, and per-ride CSV exports."
        },
        {
            "num": "16",
            "title": "Customer-Level Simulation Report & Analytics Tables",
            "phase": "Reporting & Viva Transparency",
            "context": "To support manual step-by-step auditing during the viva examination, the team required textbook-style tabular outputs exposing every customer's random numbers, event timestamps, waiting-time distribution, and hourly metrics.",
            "prompt": "Add a comprehensive customer-level Simulation Report view displaying: (1) the independent random number table, (2) a per-customer event table with generated interarrival, arrival, service, start, end, waiting, response, turnaround times, and queue length, (3) computed performance measures, (4) waiting-time distribution histogram, and (5) hourly period breakdown with CSV export.",
            "response": "• Extended RandomVariateGenerator and SimulationSession to capture RandomArrival, RandomService, InterArrivalTime, ResponseTime, and QueueLengthAtArrival per served customer.\n• Built FullSimulationReport.razor presenting all five structured analytical sections alongside one-click CSV export via download.js."
        },
        {
            "num": "17",
            "title": "UI Consolidation, Default Configuration & Branding Standardization",
            "phase": "Presentation Polish",
            "context": "Streamlining labels and removing redundant badges and cards from the landing page and navigation bar prior to final submission.",
            "prompt": "Standardize the arrival distribution default for all three rides to Exponential, rename 'Discrete Event Simulator' to 'Onederland Ride Simulator' across navigation and cards, and remove redundant buttons and live-status badges from the home page for a cleaner academic presentation.",
            "response": "• Standardized all three ride presets to default to Exponential interarrival times (M/D/1 Batch).\n• Removed duplicate quick-launch panels and extraneous status badges from Home.razor, MainLayout.razor, and QueuingCalculator.razor."
        },
        {
            "num": "18",
            "title": "Standalone Windows x64 Executable Packaging & Runtime Asset Verification",
            "phase": "Cross-Platform Packaging & Distribution",
            "context": "Course submission required a working standalone Windows executable (.exe) accompanying the soft-copy project archive and GitHub repository.",
            "prompt": "Package the Blazor WebAssembly application as a self-contained Windows x64 executable (QueueSimStudio.exe) with a setup guide, push the distribution archive to GitHub, and diagnose why the initial build remained stuck on the WebAssembly loading screen.",
            "response": "• Created the QueueSimLauncher .NET 8 host serving the compiled wwwroot/ directory via HttpListener with automatic browser launch and SPA route fallback; authored HOW_TO_RUN_EXE.md.\n• Diagnosed the loading hang: MSBuild's <None Include=\"wwwroot\\**\\*\"> glob silently dropped 57 critical _framework/ assets (including dotnet.native.wasm, System.Private.CoreLib.wasm, and icudt_*.dat) during single-file publishing.\n• Replaced the glob with a direct full-directory copy post-publish, added explicit 404 logging in QueueSimLauncher/Program.cs, verified 42/42 blazor.boot.json resources present (136 _framework/ files, 0 missing), and pushed QueueSimStudio-Windows-x64.zip to origin/main."
        },
        {
            "num": "19",
            "title": "Poisson CP Lookup Auto-Stopping & Direct Exponential Formula Alignment",
            "phase": "Evaluation Alignment & Formula Verification",
            "context": "During instructor verification, two classroom-convention requirements were identified: (1) customer generation should stop automatically when the Poisson Cumulative Probability (CP) lookup table reaches 1.0000 (eliminating the manual customer-count input), and (2) exponential variate generation in Rate mode must match the instructor's manual calculator formula directly (-λ ln(R) and -μ ln(R)).",
            "prompt": "Replace the manual 'Number of Customers / Groups' input with automatic stopping governed by the Poisson Cumulative Probability (CP) lookup table reaching 1.0000, display the generated CP lookup table in the report, and update Exponential variate generation to match the direct -λ ln(R) and -μ ln(R) evaluation formula in the simulator's Rate mode.",
            "response": "• Implemented SimulationSession.BuildPoissonCpLookupTable(double lambda) (recurrence from k = 0 until round(CP, 4) == 1.0000, yielding 12 customers for λ = 2.8, 10 for λ = 1.65, and 13 for λ = 3.0).\n• Replaced the manual customer-count input in Simulator.razor with a live read-only readout and rendered the full CP Lookup Table at the top of FullSimulationReport.razor.\n• Updated SampleExponential to use -ln(R) / rate and added SampleExponentialDirect (-multiplier × ln(R)) controlled via UseDirectRateFormula = true in the simulator's Rate mode.\n• Verified with 37/37 passing xUnit tests, rebuilt and re-verified the Windows .exe package, and pushed to origin/main."
        }
    ]

    for item in prompts_data:
        # Prompt Heading
        h_item = doc.add_heading(level=2)
        h_item.paragraph_format.space_before = Pt(16)
        h_item.paragraph_format.space_after = Pt(4)
        r_item = h_item.add_run(f"Prompt {item['num']}: {item['title']}")
        r_item.font.color.rgb = RGBColor(15, 23, 42)

        # Phase & Context
        p_ctx = doc.add_paragraph()
        p_ctx.paragraph_format.space_after = Pt(6)
        r_p_lbl = p_ctx.add_run("Development Phase: ")
        r_p_lbl.bold = True
        r_p_lbl.font.color.rgb = RGBColor(14, 116, 144)
        p_ctx.add_run(item['phase'] + "\n")
        
        r_c_lbl = p_ctx.add_run("Engineering Context: ")
        r_c_lbl.bold = True
        p_ctx.add_run(item['context'])

        # User Prompt Callout Box (1-cell table with shading and left border)
        callout_tbl = doc.add_table(rows=1, cols=1)
        callout_tbl.alignment = WD_TABLE_ALIGNMENT.CENTER
        callout_tbl.autofit = False
        cell = callout_tbl.rows[0].cells[0]
        cell.width = Inches(6.5)
        set_cell_shading(cell, "F1F5F9") # Soft slate blue/gray
        set_cell_margins(cell, top=140, bottom=140, left=180, right=140)
        
        # Left blue border
        tcPr = cell._tc.get_or_add_tcPr()
        borders = parse_xml(r'''
            <w:tcBorders xmlns:w="http://schemas.openxmlformats.org/wordprocessingml/2006/main">
                <w:top w:val="none"/>
                <w:left w:val="single" w:sz="24" w:space="0" w:color="0284C7"/>
                <w:bottom w:val="none"/>
                <w:right w:val="none"/>
            </w:tcBorders>
        ''')
        tcPr.append(borders)

        cp = cell.paragraphs[0]
        cp.paragraph_format.space_after = Pt(4)
        r_box_hdr = cp.add_run("User Prompt (Grammar-Corrected):")
        r_box_hdr.bold = True
        r_box_hdr.font.size = Pt(9.5)
        r_box_hdr.font.color.rgb = RGBColor(14, 116, 144)
        
        lines = item['prompt'].split('\n')
        for idx, line in enumerate(lines):
            if idx == 0:
                p_line = cell.add_paragraph()
            else:
                p_line = cell.add_paragraph()
            p_line.paragraph_format.space_before = Pt(0)
            p_line.paragraph_format.space_after = Pt(3)
            r_line = p_line.add_run(line)
            r_line.font.italic = True
            r_line.font.size = Pt(10.5)
            r_line.font.color.rgb = RGBColor(30, 41, 59)

        # AI Response
        doc.add_paragraph().paragraph_format.space_after = Pt(2)
        p_resp = doc.add_paragraph()
        p_resp.paragraph_format.space_before = Pt(4)
        p_resp.paragraph_format.space_after = Pt(12)
        r_resp_lbl = p_resp.add_run("AI Response & Technical Implementation:\n")
        r_resp_lbl.bold = True
        r_resp_lbl.font.color.rgb = RGBColor(16, 185, 129) # Emerald Green
        p_resp.add_run(item['response'])

    output_path = "/Users/hassanrizvi/Simulation & Modulling Project/CS575_Modelling_and_Simulation_Prompt_Log.docx"
    doc.save(output_path)
    print(f"Successfully generated Word document at: {output_path}")

if __name__ == '__main__':
    create_document()
