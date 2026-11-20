using BlazorDemos.Pages;
using BlazorDemos.Components;
using Syncfusion.Blazor;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using BlazorDemos.Shared;
using Syncfusion.Blazor.Popups;
using Syncfusion.Licensing;
using System;
using System.Net.Http;
using Microsoft.AspNetCore.Components;

var licenseKey = "";

var builder = WebApplication.CreateBuilder(args);

SyncfusionLicenseProvider.RegisterLicense(licenseKey);
Syncfusion.Telemetry.Telemetry.Disable();
builder.Services.AddControllers();
builder.Services.AddHttpClient();
builder.Services.AddSyncfusionBlazor(); 
builder.Services.AddScoped<SfDialogService>();
builder.Services.AddScoped<SampleService>();
builder.Services.AddSingleton<DeviceMode>();
builder.Services.AddMemoryCache();
builder.Services.AddSignalR(e => e.MaximumReceiveMessageSize = 102400000);
builder.Services.AddScoped(sp => new HttpClient
{
    BaseAddress = new Uri(sp.GetRequiredService<NavigationManager>().BaseUri)
});
builder.Services.Configure<CookiePolicyOptions>(options =>
{
    options.MinimumSameSitePolicy = SameSiteMode.Strict;
});

// Set HSTS value is 1 year. see https://aka.ms/aspnetcore-hsts.
builder.Services.AddHsts(options =>
{
    options.IncludeSubDomains = true;
    options.MaxAge = TimeSpan.FromDays(730);
});

#region Localization
// Set the resx file folder path to access
builder.Services.AddLocalization(options => options.ResourcesPath = "Resources");

// Register the Syncfusion locale service to customize the  SyncfusionBlazor component locale culture
builder.Services.AddSingleton<ISyncfusionStringLocalizer, SyncfusionLocalizer>();

var supportedCultures = new[] { "en-US", "de-DE", "fr-CH", "zh-CN" };
var localizationOptions = new RequestLocalizationOptions()
            .SetDefaultCulture("en-US")
            .AddSupportedCultures(supportedCultures)
            .AddSupportedUICultures(supportedCultures);
#endregion

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveWebAssemblyComponents();

var app = builder.Build();

#region Localization
app.UseRequestLocalization(localizationOptions);
#endregion

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseWebAssemblyDebugging();
}
else
{
    app.UseExceptionHandler("/", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseCookiePolicy(
    new CookiePolicyOptions
    {
        Secure = CookieSecurePolicy.Always
    });

#if NET9_0_OR_GREATER
app.MapStaticAssets();
#else
app.UseStaticFiles();
#endif
app.UseAntiforgery();

// Redirect /favicon.ico to the actual static asset served from Common so the browser
// does not receive a 404 for the favicon on every page load / refresh.
#if NET11_0
app.MapGet("/favicon.ico", () =>
    Results.Redirect("/_content/Blazor_WASM_Common_NET11/favicon.ico", permanent: true));
#elif NET10_0
app.MapGet("/favicon.ico", () =>
    Results.Redirect("/_content/Blazor_WASM_Common_NET10/favicon.ico", permanent: true));
#elif NET9_0
app.MapGet("/favicon.ico", () =>
    Results.Redirect("/_content/Blazor_WASM_Common_NET9/favicon.ico", permanent: true));
#else
app.MapGet("/favicon.ico", () =>
    Results.Redirect("/_content/Blazor_WASM_Common_NET8/favicon.ico", permanent: true));
#endif

app.MapRazorComponents<App>()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(BlazorDemos.Pages.Index).Assembly);
app.MapControllers();
app.Run();
