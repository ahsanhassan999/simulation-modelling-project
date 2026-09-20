# QueueSim Studio — Queuing Theory Calculator & Simulator (C# / .NET 8)

A high-performance C# web application built with **Blazor WebAssembly (.NET 8)** for Queuing Theory Analysis and Discrete-Event Simulation.

Runs 100% client-side in the browser using compiled WebAssembly. Can be hosted **100% free forever** on **GitHub Pages**, **Cloudflare Pages**, or **Vercel** with zero backend infrastructure costs and no cold-start timeouts.

---

## Features

### 1. Queuing Theory Calculator (Single Server Models)
- **$M/M/1$ Model** (Poisson arrivals, Exponential service, Infinite buffer):
  - Calculates Server Utilization ($\rho$), Empty probability ($P_0$), Expected customers in system ($L$), Expected customers in queue ($L_q$), Turnaround time ($W$), Wait time in queue ($W_q$).
  - Built-in stability detector alerting when $\lambda \ge \mu$.
- **$M/M/1/K$ Model** (Finite Capacity / Buffer $K$):
  - Calculates Blocking/Loss probability ($P_K$), Effective arrival rate ($\lambda_e$), and accurate state metrics under capacity constraints.
  - Automatically handles both $\lambda = \mu$ and $\lambda \ne \mu$ cases.
- **$M/G/1$ Model** (General Service Time Distribution):
  - Employs the **Pollaczek–Khinchine (P-K)** formula with custom standard deviation ($\sigma$).
- **$M/D/1$ Model** (Deterministic / Constant Service Times):
  - Demonstrates how eliminating service time variance cuts average queue delays in half ($L_q = \rho^2 / [2(1-\rho)]$).

### 2. Interactive UI & Analytics
- **Live Sliders & Numeric Inputs**: Modify $\lambda$, $\mu$, $K$, and $\sigma$ with real-time reactive recalculation.
- **State Probability Bar Chart**: Interactive distribution graph displaying $P_0, P_1, \dots, P_n$ with hover tooltips and cumulative probabilities.
- **Formula Derivations & Step-by-Step Breakdown**: Transparent mathematical explanations with formula symbols, substituted values, and interpretations.
- **Quick Presets**: Instant configuration for typical real-world scenarios (Balanced load, High saturation, Buffer overflow, Deterministic toll booths).

### 3. Discrete-Event Simulator (Phase 2 Ready)
- Clean architectural tab and model stubs ready for discrete-event engine integration (Future Event List, empirical vs. analytical comparison, and queue animation).

---

## Running Locally

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

### 1. Start the Development Server
```bash
dotnet run --project SimulationApp/SimulationApp.csproj
```
Open [http://localhost:5058](http://localhost:5058) in your web browser.

### 2. Run the Unit Test Suite
```bash
dotnet test SimulationApp.Tests/SimulationApp.Tests.csproj
```
Validates mathematical calculations across all 4 single-server models.

---

## 100% Free Cloud Deployment (GitHub Pages)

This repository includes a preconfigured GitHub Actions workflow at [`.github/workflows/deploy.yml`](.github/workflows/deploy.yml).

### How to Deploy Live in 3 Steps:
1. **Push your code to GitHub**:
   ```bash
   git init
   git add .
   git commit -m "Initial commit: Queuing Calculator Blazor WASM"
   git branch -M main
   git remote add origin https://github.com/<your-username>/<your-repo-name>.git
   git push -u origin main
   ```
2. **Enable GitHub Pages**:
   - Go to your GitHub repository -> **Settings** -> **Pages**.
   - Under **Build and deployment** -> **Source**, select **GitHub Actions**.
3. **Done!**
   - The workflow will automatically test, build, and publish the WebAssembly app to `https://<your-username>.github.io/<your-repo-name>/`.
   - Free forever, unlimited bandwidth, automatic HTTPS, and zero server sleep.
