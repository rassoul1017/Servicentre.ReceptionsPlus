using MudBlazor;

namespace Servicentre.ReceptionsPlus.App.Components;
public partial class App {
    private bool _isDarkMode;
    private MudThemeProvider _mudThemeProvider;
    MudTheme NexrunTheme = new MudTheme() {
        PaletteLight = new PaletteLight() {
            Primary = Colors.Indigo.Accent2,
            Secondary = Colors.Orange.Accent4
        },
        PaletteDark = new PaletteDark() {
            Primary = Colors.Indigo.Accent2,
            Secondary = Colors.Orange.Accent4,
        },
        LayoutProperties = new LayoutProperties() {
            DrawerWidthLeft = "260px",
            DrawerWidthRight = "300px"
        }
    };

    protected override async Task OnAfterRenderAsync(bool firstRender) {
        if (firstRender) {
            _isDarkMode = false; // Could be changed to make the Themeing work, but the colors are broken right now and I wouldnt recommend using it without modifying the CSS.
            await _mudThemeProvider.WatchSystemPreference(OnSystemPreferenceChanged);
            StateHasChanged();
        }
    }

    private Task OnSystemPreferenceChanged(bool newValue) {
        _isDarkMode = newValue;
        StateHasChanged();
        return Task.CompletedTask;
    }
}
