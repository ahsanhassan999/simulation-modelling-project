using System.Diagnostics;
using System.Net;
using System.Runtime.InteropServices;

const int port = 5058;
string baseDir = AppContext.BaseDirectory;
string wwwroot = Path.Combine(baseDir, "wwwroot");

if (!Directory.Exists(wwwroot))
{
    Console.WriteLine($"ERROR: wwwroot folder not found at: {wwwroot}");
    Console.WriteLine("Keep QueueSimStudio.exe in the same folder as the wwwroot directory.");
    Console.WriteLine("Press any key to exit...");
    Console.ReadKey();
    return;
}

string url = $"http://localhost:{port}/";
using var listener = new HttpListener();
listener.Prefixes.Add(url);

try
{
    listener.Start();
}
catch (Exception ex)
{
    Console.WriteLine($"Could not start server on {url}: {ex.Message}");
    Console.WriteLine("Press any key to exit...");
    Console.ReadKey();
    return;
}

Console.WriteLine("=================================================");
Console.WriteLine("   QueueSim Studio — Onederland Ride Simulator   ");
Console.WriteLine("=================================================");
Console.WriteLine($"Running locally at: {url}");
Console.WriteLine("Close this window to stop the application.");
Console.WriteLine();

TryOpenBrowser(url);

var mimeTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
{
    [".html"] = "text/html; charset=utf-8",
    [".css"] = "text/css; charset=utf-8",
    [".js"] = "application/javascript; charset=utf-8",
    [".json"] = "application/json; charset=utf-8",
    [".wasm"] = "application/wasm",
    [".dll"] = "application/octet-stream",
    [".dat"] = "application/octet-stream",
    [".blat"] = "application/octet-stream",
    [".png"] = "image/png",
    [".jpg"] = "image/jpeg",
    [".jpeg"] = "image/jpeg",
    [".svg"] = "image/svg+xml",
    [".ico"] = "image/x-icon",
    [".woff"] = "font/woff",
    [".woff2"] = "font/woff2",
    [".ttf"] = "font/ttf",
    [".map"] = "application/json"
};

while (listener.IsListening)
{
    HttpListenerContext ctx;
    try
    {
        ctx = await listener.GetContextAsync();
    }
    catch
    {
        break;
    }

    _ = Task.Run(async () =>
    {
        try
        {
            string relPath = Uri.UnescapeDataString(ctx.Request.Url?.AbsolutePath ?? "/").TrimStart('/');
            if (string.IsNullOrWhiteSpace(relPath)) relPath = "index.html";

            string fullPath = Path.GetFullPath(Path.Combine(wwwroot, relPath));
            if (!fullPath.StartsWith(Path.GetFullPath(wwwroot), StringComparison.OrdinalIgnoreCase))
            {
                ctx.Response.StatusCode = 403;
                ctx.Response.Close();
                return;
            }

            if (!File.Exists(fullPath))
            {
                // Do not SPA-fallback missing _framework / static assets; return 404 so browser logs clearly.
                if (relPath.StartsWith("_framework/", StringComparison.OrdinalIgnoreCase)
                    || relPath.StartsWith("css/", StringComparison.OrdinalIgnoreCase)
                    || relPath.StartsWith("js/", StringComparison.OrdinalIgnoreCase)
                    || Path.HasExtension(relPath))
                {
                    Console.WriteLine($"[404] Missing file: {relPath}");
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                    return;
                }

                // SPA fallback for Blazor client-side routes (/calculator, /simulator, etc.)
                fullPath = Path.Combine(wwwroot, "index.html");
            }

            string ext = Path.GetExtension(fullPath);
            ctx.Response.ContentType = mimeTypes.TryGetValue(ext, out var ct) ? ct : "application/octet-stream";

            byte[] bytes = await File.ReadAllBytesAsync(fullPath);
            ctx.Response.ContentLength64 = bytes.Length;
            await ctx.Response.OutputStream.WriteAsync(bytes);
            ctx.Response.Close();
        }
        catch
        {
            try { ctx.Response.StatusCode = 500; ctx.Response.Close(); } catch { }
        }
    });
}

static void TryOpenBrowser(string url)
{
    try
    {
        if (RuntimeInformation.IsOSPlatform(OSPlatform.Windows))
            Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
        else if (RuntimeInformation.IsOSPlatform(OSPlatform.OSX))
            Process.Start("open", url);
        else
            Process.Start("xdg-open", url);
    }
    catch
    {
        Console.WriteLine($"Open your browser and go to: {url}");
    }
}
