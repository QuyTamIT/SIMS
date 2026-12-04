using SIMS.Persistence;
using SIMS.Web.Security;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;

var builder = WebApplication.CreateBuilder(args);

// Optional local demo credentials. Environment variables and normal .NET configuration take precedence.
if (builder.Environment.IsDevelopment())
{
    builder.Configuration.Sources.Insert(0, new Microsoft.Extensions.Configuration.Json.JsonConfigurationSource
    {
        FileProvider = builder.Environment.ContentRootFileProvider,
        Path = "QuickLogin.Development.user",
        Optional = true,
        ReloadOnChange = true
    });
}

// Add services to the container.
SqlConnectionPolicy.Validate(builder.Configuration, builder.Environment);
builder.Services.AddControllersWithViews();
builder.Services.AddSingleton<SIMS.Web.Models.Workflows.TransferPreviewStore>();
builder.Services.AddPersistence(builder.Configuration, isDevelopment: builder.Environment.IsDevelopment());
builder.Services.AddAccountSecurity(builder.Environment);

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseExceptionHandler("/Home/Error");
if (!app.Environment.IsDevelopment())
{
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseMiddleware<RequestSecurityMiddleware>();
app.UseStaticFiles();

app.UseRouting();
app.UseStatusCodePages(async status =>
{
    if (status.HttpContext.Response.StatusCode != StatusCodes.Status403Forbidden) return;
    var context = status.HttpContext;
    context.Response.Headers.CacheControl = "no-store";
    await new ViewResult { ViewName = "~/Views/Account/AccessDenied.cshtml", StatusCode = 403 }
        .ExecuteResultAsync(new ActionContext(context, context.GetRouteData(), new ActionDescriptor()));
});
app.UseRateLimiter();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
