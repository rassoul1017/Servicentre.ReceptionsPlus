using Microsoft.AspNetCore.Authentication.Cookies;
using MudBlazor.Services;
using NReco.Logging.File;
using Servicentre.ReceptionsPlus.App.Acomba;
using Servicentre.ReceptionsPlus.App.Services;
using Servicentre.ReceptionsPlus.App.Utilities;
using Servicentre.ReceptionsPlus.App.LDAP;
using Servicentre.Database;
using Microsoft.EntityFrameworkCore;
using Servicentre.ReceptionsPlus.App.Database;
using Servicentre.ReceptionsPlus.App.Options;
using Microsoft.AspNetCore.Components;
using Servicentre.ReceptionsPlus.App.Models;

var builder = WebApplication.CreateBuilder(args);
builder.Host.UseRequestOrLocalhostServerAddresses();
builder.Services.AddLogging(loggingBuilder => {
    var loggingSection = builder.Configuration.GetSection("Logging");
    loggingBuilder.AddFile(loggingSection, opts => {
        opts.FormatLogFileName = fName => {
            return string.Format(fName, DateTime.Now);
        };
    });
});
builder.Services.AddMudServices(config => {
    config.SnackbarConfiguration.ShowTransitionDuration = 100;
    config.SnackbarConfiguration.HideTransitionDuration = 500;
});
builder.Services.AddMudBlazorDialog();
builder.Services.AddHttpContextAccessor();
builder.Services.AddHostedService<AcombaConnectionInitializer>();
builder.Services.AddSingleton<AcombaService>();
builder.Services.AddSingleton<LdapAuthService>();
builder.Services.AddDbContext<ServicentreContext>(opts => opts
    .UseSqlServer(builder.Configuration.GetConnectionString("Servicentre"))
);
builder.Services.AddDbContext<ReceptionContext>(opts =>
    opts.UseSqlServer(builder.Configuration.GetConnectionString("Reception"))
);
builder.Services.AddScoped<ServicentreSyncService>();
builder.Services.AddScoped<ChronometerService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<SessionTracker>();
builder.Services.AddScoped<AssemblyOrderService>();
builder.Services.AddScoped<ReprintService>();
builder.Services.AddScoped<WarehouseService>();
builder.Services.AddScoped<ReceptionService>();
builder.Services.AddScoped<TimesheetService>();
builder.Services.AddScoped<CollectService>();
builder.Services.AddScoped<RestockService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped<UserService>();
builder.Services.AddScoped(sp => new CascadingValueSource<TrackingInfo>(new TrackingInfo(), isFixed: false));
builder.Services.AddCascadingValue(sp => sp.GetRequiredService<CascadingValueSource<TrackingInfo>>());
builder.Services.AddHttpClient("Internal", x => {
    var token = builder.Configuration.GetValue<string>("ASPNETCORE_TOKEN", null);
    if (token is not null) {
        x.DefaultRequestHeaders.Add("MS-ASPNETCORE-TOKEN", token);
    }
});
builder.Services.Configure<AuthOptions>(builder.Configuration.GetRequiredSection(nameof(AuthOptions)));
builder.Services.Configure<LdapOptions>(builder.Configuration.GetRequiredSection(nameof(LdapOptions)));
builder.Services.Configure<AcoSdkSettings>(builder.Configuration.GetRequiredSection(nameof(AcoSdkSettings)));
builder.Services.Configure<TimeSheetOptions>(builder.Configuration.GetRequiredSection("Timesheets"));
builder.Services.Configure<PrinterOptions>(builder.Configuration.GetRequiredSection("Printers"));
builder.Services.AddRazorPages();
builder.Services.AddServerSideBlazor();
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(x => {
        x.LoginPath = "/login";
        x.LogoutPath = "/logout";
    });
builder.Services.AddAuthorization(options => {
    options.AddPolicy("UsersOnly", policy => policy.RequireRole("User"));
    options.DefaultPolicy = options.GetPolicy("UsersOnly");
    // Note:
    // We can't require all requests to authenticate,
    // as we are rendering reports using Razor pages without authentication.
    // options.FallbackPolicy = options.GetPolicy("UsersOnly");
});
builder.Services.AddScoped<LdapAuthService>();
builder.Services.AddCascadingAuthenticationState();
var app = builder.Build();
if (!app.Environment.IsDevelopment()) {
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}
// app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapBlazorHub();
app.MapControllers();
app.MapRazorPages();
app.MapFallbackToPage("/_Host");
app.Run();
