using ISPSN.Infrastructure;
using ISPSN.Infrastructure.Identity;
using ISPSN.Infrastructure.Persistence;
using ISPSN.Web.Setup;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
if (string.IsNullOrEmpty(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is not configured. Set it with dotnet user-secrets in src/ISPSN.Web.");
}

// Add services to the container.
builder.Services.AddIspsnMvc();
builder.Services.AddInfrastructure(connectionString);
builder.Services.AddIspsnApplication();
builder.Services.AddIspsnIdentity();

var app = builder.Build();

// Apply migrations and seed roles, system categories and the first PlatformAdmin (idempotent).
using (var scope = app.Services.CreateScope())
{
    var initializer = scope.ServiceProvider.GetRequiredService<StartupDataInitializer>();
    await initializer.InitializeAsync(new FirstAdminOptions(
        builder.Configuration["FirstAdmin:Email"],
        builder.Configuration["FirstAdmin:Password"]));
}

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
