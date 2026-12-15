using BlazorApp1.Components;
using Microsoft.AspNetCore.DataProtection;
using The Household Au Pair.Models;
using The Household Au Pair.Services;

var builder = WebApplication.CreateBuilder(args);

if (CloudDb.IsConfigured)
{
    builder.Services.AddDataProtection()
        .SetApplicationName("The Household Au Pair")
        .AddKeyManagementOptions(options =>
        {
            options.XmlRepository = new CloudXmlKeyRepository();
        });
}

builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

builder.Services.AddScoped<UserSessionService>();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();