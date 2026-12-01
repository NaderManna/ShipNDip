using Microsoft.AspNetCore.Mvc;
using ShipNDip.Web.Services;

namespace ShipNDip.Web.Extensions;

public static class WebServiceCollectionExtensions
{
    /// <summary>Registers MVC and the services that belong to the presentation layer.</summary>
    public static IServiceCollection AddWeb(this IServiceCollection services)
    {
        services.AddControllersWithViews(options =>
        {
            // Every POST/PUT/DELETE must carry a valid anti-forgery token (CSRF protection).
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        });

        services.AddHttpContextAccessor();
        services.AddScoped<IBuyerIdProvider, CookieBuyerIdProvider>();

        services.ConfigureApplicationCookie(options =>
        {
            options.LoginPath = "/account/login";
            options.LogoutPath = "/account/logout";
            options.AccessDeniedPath = "/account/access-denied";
            options.Cookie.Name = "shipndip_auth";
            options.Cookie.HttpOnly = true;
            options.SlidingExpiration = true;
            options.ExpireTimeSpan = TimeSpan.FromDays(7);
        });

        services.AddRouting(options => options.LowercaseUrls = true);
        return services;
    }
}
