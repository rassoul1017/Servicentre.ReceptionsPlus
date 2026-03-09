using Microsoft.AspNetCore.Components;
using System.Reflection;
using Microsoft.AspNetCore.Components.Authorization;

namespace Servicentre.ReceptionsPlus.App.Components;
public partial class MainLayout {
    bool _drawerOpen = true;
    void DrawerToggle() => _drawerOpen = !_drawerOpen;
    string _username = "";

    [Inject] ILogger<MainLayout> Logger { get; set; }
    [CascadingParameter] Task<AuthenticationState>? authenticationState { get; set; }

    MarkupString AppVersion { 
        get {
            var v = Assembly.GetEntryAssembly().GetName().Version;
            return new MarkupString($"<small>v{v.Major}.{v.Minor}.{v.Build}</small>");
        }
    }

    protected override async Task OnParametersSetAsync() {
        await base.OnParametersSetAsync();
        var authState = await authenticationState;
        if (authState.User.Identity.IsAuthenticated) {
            _username = authState.User.Identity.Name;
        }
    }
}
