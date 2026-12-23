# QueueSim Studio — Queuing Theory Calculator & Simulator (C# / .NET 8)

A high-performance C# web application built with **Blazor WebAssembly (.NET 8)** for Queuing Theory Analysis and Discrete-Event Simulation.

Runs 100% client-side in the browser using compiled WebAssembly. Can be hosted **100% free forever** on **GitHub Pages**, **Cloudflare Pages**, or **Vercel** with zero backend infrastructure costs and no cold-start timeouts.

---

## Features

### 1. Queuing Theory Calculator (Single & Multi-Server Models)
- **Single-Server Models**:
  - **$M/M/1$**: Exact Poisson arrivals, Exponential service, infinite buffer.
  - **$M/G/1$**: **Pollaczek–Khinchine (P-K)** formula supporting Exponential, Deterministic, Uniform, Normal, and Gamma/Erlang service times.
  - **$G/G/1$**: **Kingman** heavy-traffic approximation with arrival and service squared coefficients of variation ($C_a^2, C_s^2$).
- **Multi-Server Models ($c \ge 2$)**:
  - **$M/M/c$**: Exact **Erlang-C** delay probability $C(c, r)$, $P_0$, $L$, $L_q$, $W$, $W_q$, and state probabilities.
  - **$M/G/c$**: **Lee–Longton** approximation with service variability adjustment.
  - **$G/G/c$**: **Whitt / Köllerström** approximation combining arrival and service variance.
- **Interactive UI & Analytics**: Live split-screen recalculations, stability warnings when $\lambda \ge c\mu$, multi-distribution comparison table, state probability distribution chart, and step-by-step derivations.

### 2. Discrete-Event Queue Simulator (DES)
- **Next-Event Time Advance Engine**: PriorityQueue-backed Future Event List (FEL) handling Arrival and Departure events across single or parallel servers (`S1..Sc`).
- **Seeded Random Variate Generators**: Exponential (inverse transform), Deterministic, Uniform, Normal (Box-Muller), and Gamma/Erlang (Marsaglia–Tsang).
- **Batch Monte Carlo & 95% CI**: Multi-replication runs with optional warm-up period and side-by-side **Empirical vs. Analytical** comparison using Student-$t$ 95% confidence intervals.
- **Interactive Playback & Visuals**: Play/Pause/Step/Speed controls, live queue & server visualization, pure SVG time-series charts ($Q(t)$, $L(t)$, running $W_q(t)$ vs. analytical target), event trace log, and **CSV export**.
- **Seamless Hand-off**: Jump directly from the Calculator results view to the Simulator with your current parameters via **Simulate This Setup**.

---

## Windows Executable (`.exe`)

A self-contained Windows build (`QueueSimStudio.exe` + `wwwroot/`) is available at [`releases/QueueSimStudio-Windows-x64.zip`](releases/QueueSimStudio-Windows-x64.zip). See [`HOW_TO_RUN_EXE.md`](HOW_TO_RUN_EXE.md) for step-by-step instructions.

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
