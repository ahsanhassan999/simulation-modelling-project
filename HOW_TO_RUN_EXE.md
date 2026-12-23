# How to Run QueueSim Studio (`.exe`) on Windows

Download the packaged Windows build from this repository:

- **File:** [`releases/QueueSimStudio-Windows-x64.zip`](releases/QueueSimStudio-Windows-x64.zip) *(37 MB — self-contained, no .NET installation required)*

---

## Quick Start (3 Steps)

1. **Download** `QueueSimStudio-Windows-x64.zip` from GitHub.
   - Click the file in the `releases/` folder → click **Download raw file** (the download icon).
2. **Extract the entire zip file** to a folder (e.g., `Desktop\QueueSimStudio`).
   - Do **not** run the `.exe` directly from inside the zip viewer.
   - Keep `QueueSimStudio.exe` and the `wwwroot` folder **together in the same folder**.
3. **Double-click `QueueSimStudio.exe`**.
   - A console window will open showing:
     `Running locally at: http://localhost:5058/`
   - Your default web browser will open automatically to QueueSim Studio.
   - **To stop the app:** simply close the console window.

---

## Troubleshooting

- **Windows Defender SmartScreen popup ("Windows protected your PC"):**
  - Click **More info** → **Run anyway**. *(This happens because the academic project `.exe` is unsigned.)*
- **Browser did not open automatically:**
  - Open Chrome, Edge, or Firefox manually and go to `http://localhost:5058/`.
- **`ERROR: wwwroot folder not found`:**
  - Make sure you extracted the **whole zip** and did not move `QueueSimStudio.exe` away from the `wwwroot` folder.
- **Port `5058` already in use:**
  - Close any other running instance of `QueueSimStudio.exe` (or `dotnet run`) and try again.

---

## Running from Source (Optional — macOS / Linux / Windows)

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0):

```bash
dotnet run --project SimulationApp/SimulationApp.csproj
```

Then open `http://localhost:5058/` in your browser.
