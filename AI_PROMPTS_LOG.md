# CS-575: Modelling and Simulation — Project Development Prompt Log
**Project Title:** QueueSim Studio (Operations Research & Queuing Simulation Suite)  
**Technology Stack:** C# .NET 8, Blazor WebAssembly, HTML5, CSS3, GitHub Pages CI/CD  
**Live Application URL:** https://ahsanhassan999.github.io/simulation-modelling-project/  
**GitHub Repository:** https://github.com/ahsanhassan999/simulation-modelling-project.git  

---

## Academic Details
- **Course Name:** (CS-575) Modelling and Simulation
- **Course Incharge:** Dr. Shaista Rais

### Group Members:
1. **Behroz Abid** (EB-24210006001)
2. **Kanza Abbas** (EB-24210006033)
3. **Sami Ur Rehman** (EB-24210006086)
4. **Shahrukh Khan** (EB-24210006088)
5. **Syed Ahsan Hassan Rizvi** (EB-24210006096)
6. **Syeda Dua-e-Zainab** (EB-24210006120)
7. **Zainab** (EB-24210006132)

---

# Chronological Prompt Log

### Prompt 1: Project Scoping, Language Selection & Free Cloud Hosting Feasibility
> **User Prompt:**
> "Basically I have to make a program on c sharp, which would contain the Simulator and the queuing calculaor. On the simulator we are working, so that we will work later. First we will start to work on the Queuing calculator in which the starting ones would be the single server. 
> 
> The main concern I have is that. can we host the program on cloud? As it is c sharp is there any platform which provide that service free?"

- **Implementation Outcome:** Evaluated architectures and recommended Blazor WebAssembly (.NET 8), which executes client-side C# via WebAssembly and can be hosted 100% free with SSL on static cloud hosts (GitHub Pages, Vercel, Netlify).

---

### Prompt 2: Architectural Decision
> **User Prompt:**
> "The option one is the best."

- **Implementation Outcome:** Initialized Blazor WebAssembly solution (`SimulationApp`) and unit test suite (`SimulationApp.Tests`).

---

### Prompt 3: Detailed Queuing Calculator Specifications & Models
> **User Prompt:**
> "There should be 3 single server models: 1. M/M/1 where the user will provide the arrival and service input. 2. M/G/1 same as mm1 just addition to chose distribution. 3. G/G/1 can select distribuition in the arrival and the service both. 
> 
> They can also have option to check mark the distribuitions, like if someone want to check for multiple distribuitions then they can. 
> 
> Plus before showing results there should be the checkmarks that what values the user wants to be shown/calculated. 
> 
> Also, you can do like that, user will type "M"/ then "M" and then "1" so it will show accoring to the mm1 model and same as others. 
> 
> The program should be interactive and realtime changing."

- **Implementation Outcome:**
  - Implemented mathematical models for $M/M/1$, $M/G/1$ (Pollaczek–Khinchine formula), and $G/G/1$ (Kingman & Marchal heavy-traffic approximations).
  - Added support for Exponential, Deterministic, Uniform, and Normal distributions.
  - Added Kendall notation text input (`M/M/1`, `M/G/1`, `G/G/1`) with auto-switch.
  - Implemented metric toggle checkmarks ($\rho, P_0, L, L_q, W, W_q, P_n$ chart, formulas).

---

### Prompt 4: UI/UX Flow & Layout Reference
> **User Prompt:**
> "check this repo, I wan like this "https://github.com/FatimaAli9/Operations-Research-Studio.git" 
> 
> The selection page is different and then the results page show."

- **Implementation Outcome:** Designed distinct two-stage flow: a separate configuration/setup screen with model cards, followed by a transition into the results and workbench interface.

---

### Prompt 5: Frontend Clean-up & Pre-Calculate Stability Validation
> **User Prompt:**
> "what is the code coming in the fronent. Plus if there is the error like this "System unstable (λ ≥ μ). Traffic intensity ρ = 30.000. The queue will grow indefinitely.
> 
> " you can tell initially without even pressing the calculate button"

- **Implementation Outcome:**
  - Cleaned up rendered markup and formula blocks.
  - Added live stability detection: instantly flags $\lambda \ge \mu$ and computes $\rho$ in real time as inputs change, alerting the user immediately before pressing calculate.

---

### Prompt 6: Split-Screen Interactive Real-Time Workbench
> **User Prompt:**
> "When the calculate is pressed then the screen should show the input variables we chose of the left side of the screen and the results on the right side. And if we want we can change the vairiables and the changes will happen in the real time."

- **Implementation Outcome:** Built a 2-column real-time split workbench:
  - Left panel: live interactive parameter controls (arrival/service rates, distributions, multi-distribution comparison toggles, metric filters).
  - Right panel: real-time computed KPI cards ($\rho, P_0, L, L_q, W, W_q$), comparative distribution tables, probability distribution charts, and step-by-step derivations.

---

### Prompt 7: Academic Branding, Course Information & Group Members
> **User Prompt:**
> "Good. Now make the home page different. And also mention the group name and the course details. 
> 
> Course name: (CS-575) Modelling and Simulation
> Course Incharge: Dr. Shaista Rais
> Group Members: 
> 1. Behroz Abid (EB-24210006001)
> 2. Kanza Abbas (EB-24210006033)
> 3. Sami Ur Rehman (EB-24210006086)
> 4. Shahrukh Khan (EB-24210006088)
> 5. Syed Ahsan Hassan Rizvi (EB-24210006096)
> 6. Syeda Dua-e-Zainab (EB-24210006120)
> 7. Zainab (EB-24210006132)"

- **Implementation Outcome:**
  - Redesigned Home page into an academic project portal.
  - Added hero banner with Course Title and Incharge.
  - Created dedicated student cards for all 7 group members with roll numbers and color-coded avatar badges.
  - Embedded persistent footer across all pages.

---

### Prompt 8: UI Bug Diagnostics & Contrast Fixes
> **User Prompt:**
> "what is the An unhandled error has occurred. 
> 
> what are these empty color boxes. 
> 
> Also rewampp the color scheme. Use material black"

- **Implementation Outcome:**
  - Resolved "unhandled error" message by hiding `#blazor-error-ui` by default in CSS.
  - Fixed solid colored boxes caused by Bootstrap 5.1 lack of `bg-opacity` support (text matching background color). Created custom `.tag-badge` classes with high-contrast text and luminous borders.

---

### Prompt 9: Aesthetic Theme Preference
> **User Prompt:**
> "the previous theme was good."

- **Implementation Outcome:** Reverted back to the preferred dark glassmorphic navy theme (`#0b0f19` deep space navy, `rgba(18, 26, 43, 0.75)` frosted glass panels, glowing borders), while keeping all badge visibility and error UI bug fixes intact.

---

### Prompt 10: Cloud Deployment Inquiry
> **User Prompt:**
> "Now how to make it live on the cloud."

- **Implementation Outcome:** Provided comprehensive guide for zero-cost cloud hosting via GitHub Pages (with automated GitHub Actions CI/CD) and Vercel/Netlify. Pre-built `.github/workflows/deploy.yml` with SPA fallback.

---

### Prompt 11: Repository Link & Deployment Execution
> **User Prompt:**
> "https://github.com/ahsanhassan999/simulation-modelling-project.git 
> 
> can you do that."

- **Implementation Outcome:**
  - Initialized Git repository, staged all project files and automated GitHub Actions workflow, and created initial commit on branch `main`.
  - Configured remote origin to `https://github.com/ahsanhassan999/simulation-modelling-project.git`.
  - Assisted user with `gh auth login` authentication to push to GitHub.

---

### Prompt 12: GitHub Pages Workflow Configuration
> **User Prompt:**
> *(User provided screenshot of GitHub Pages settings showing "Deploy from a branch" source)*

- **Implementation Outcome:**
  - Configured GitHub Pages build type to `workflow` (GitHub Actions).
  - Triggered and successfully completed workflow `35534668570`.
  - Deployed compiled Blazor WebAssembly application live at:  
    **https://ahsanhassan999.github.io/simulation-modelling-project/**
