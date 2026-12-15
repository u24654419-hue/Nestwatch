using BlazorApp1.Components;
using Microsoft.AspNetCore.DataProtection;
using NestWatch.Models;
using NestWatch.Services;

var builder = WebApplication.CreateBuilder(args);

if (CloudDb.IsConfigured)
{
    builder.Services.AddDataProtection()
        .SetApplicationName("NestWatch")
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