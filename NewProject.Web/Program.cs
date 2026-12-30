
using NewProject.UI.Services;


var builder = WebApplication.CreateBuilder(args);


builder.Services.AddRazorPages();

var apiBaseUrl = builder.Configuration["ApiSettings:BaseUrl"]
    ?? throw new InvalidOperationException(
        "ApiSettings:BaseUrl is missing.");

// AUTH API
builder.Services.AddHttpClient<AuthApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

// PRODUCT API
builder.Services.AddHttpClient<ProductApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

// ADMIN DASHBOARD API
builder.Services.AddHttpClient<AdminDashboardApiClient>(
    client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    });

// NOTIFICATION API
builder.Services.AddHttpClient<NotificationApiClient>(
    client =>
    {
        client.BaseAddress = new Uri(apiBaseUrl);
    });
// SESSION

builder.Services.AddSession(options =>
{
    options.Cookie.Name = ".NewProject.Session";

    options.Cookie.HttpOnly = true;

    options.Cookie.IsEssential = true;

    options.Cookie.SameSite = SameSiteMode.Lax;

    // HTTPS required in production.
    // Supports HTTP localhost during development.
    options.Cookie.SecurePolicy =
        builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;

    options.IdleTimeout = TimeSpan.FromMinutes(60);
});


builder.Services.AddHttpClient<ShoppingApiClient>(client =>
{
    client.BaseAddress = new Uri(
        builder.Configuration["ApiSettings:BaseUrl"]!);
});


builder.Services.AddHttpClient<AdminManagementApiClient>(client =>
{
    client.BaseAddress = new Uri(apiBaseUrl);
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.UseStaticFiles();

app.UseRouting();

app.UseSession();

app.MapRazorPages();

app.Run();
