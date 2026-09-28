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
