using ShipNDip.Application;
using ShipNDip.Infrastructure;
using ShipNDip.Infrastructure.Persistence.Seed;
using ShipNDip.Web.Extensions;
using ShipNDip.Web.Middleware;

var builder = WebApplication.CreateBuilder(args);

// Each layer registers its own services (Dependency Injection, composed here at the "composition root").
builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration, builder.Environment.WebRootPath)
    .AddWeb();

var app = builder.Build();

// Create / migrate the database and add sample data on startup.
using (var scope = app.Services.CreateScope())
{
    await scope.ServiceProvider.GetRequiredService<DbSeeder>().SeedAsync();
}

// HTTP pipeline
app.UseMiddleware<ExceptionHandlingMiddleware>();       // global error handling + logging
app.UseStatusCodePagesWithReExecute("/error/{0}");       // friendly 404 / 403 pages

if (!app.Environment.IsDevelopment())
    app.UseHsts();

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
