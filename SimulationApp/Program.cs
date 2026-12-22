using Microsoft.AspNetCore.Components.Web;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using SimulationApp;

var builder = WebAssemblyHostBuilder.CreateDefault(args);
builder.RootComponents.Add<App>("#app");
builder.RootComponents.Add<HeadOutlet>("head::after");

builder.Services.AddScoped(sp => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddSingleton<SimulationApp.Services.QueuingCalculatorService>();
builder.Services.AddSingleton<SimulationApp.Services.DiscreteEventSimulatorService>();
builder.Services.AddSingleton<SimulationApp.Services.SimulationStateService>();
builder.Services.AddSingleton<SimulationApp.Services.OnederlandSimulatorService>();

await builder.Build().RunAsync();
