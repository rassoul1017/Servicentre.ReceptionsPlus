using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Authorization;
using MudBlazor;
using Servicentre.ReceptionsPlus.App.Models;
using Servicentre.ReceptionsPlus.App.Services;

namespace Servicentre.ReceptionsPlus.App.Components; 
public partial class Chrono {
    bool CanStart => !Chronometer.IsRunning;
    bool CanStop => !Chronometer.IsStopped;
    bool CanPause => Chronometer.IsRunning;

    [Inject] ISnackbar Snackbar { get; set; }
    [Inject] ChronometerService Chronometer { get; set; }
    [Inject] SessionTracker SessionTracker { get; set; }
    [Inject] ILogger<Chrono> Logger { get; set; }
    [Inject] IServiceProvider ServiceProvider { get; set; }
    [CascadingParameter] Task<AuthenticationState>? authenticationState { get; set; }
    [CascadingParameter] TrackingInfo TrackingInfo { get; set; }

    protected override async Task OnAfterRenderAsync(bool firstRender) {
        if (firstRender) {
            Chronometer.OnTimeUpdated += UpdateElapsedTime;
            StateHasChanged();
        }
    }

    void UpdateElapsedTime(TimeSpan elapsedTime) => InvokeAsync(StateHasChanged);
    public void Dispose() => Chronometer.OnTimeUpdated -= UpdateElapsedTime;
    void PauseTimer() => Chronometer.Pause();

    async void StartTimer() {
        if (Chronometer.IsRunning) return;
        if (Chronometer.IsPaused) {
            Chronometer.Start();
            return;
        }
        try {
            var authState = await authenticationState;
            var username = authState.User.Identity.Name;
            await SessionTracker.StartMovementAsync(username);
            Chronometer.Start();
        }
        catch (Exception ex) {
            Logger.LogError(ex, "Error starting session tracking.");
            Snackbar.Add($"Erreur lors du démarrage du chronomètre: {ex.Message}", Severity.Error);
        }
    }

    async void StopTimer() {
        if (!Chronometer.IsRunning && !Chronometer.IsPaused) return;
        try {
            var trackingInfo = TrackingInfo;
            var elapsedTime = Chronometer.ElapsedTime;
            Chronometer.Stop();
            using var scope = ServiceProvider.CreateScope();
            var timesheetService = scope.ServiceProvider.GetRequiredService<TimesheetService>();
            await SessionTracker.EndMovementAsync(trackingInfo, elapsedTime);
            var result = await timesheetService.AddEntries(trackingInfo.MovementId);
            switch (result) {
                case AddTimesheetResult.OK:
                    Snackbar.Add($"Inscription des feuilles de temps terminée avec succès", Severity.Success);
                    break;
                case AddTimesheetResult.NO_ENTRY:
                    Snackbar.Add($"Aucun mouvement d'inventaire ni réception n'a été fait", Severity.Warning);
                    break;
            }
        }
        catch (Exception ex) {
            Logger.LogError(ex, "Error completing session tracking.");
            Snackbar.Add($"Erreur lors de l'enregistrement des feuilles de temps: {ex.Message}", Severity.Error);
        }
    }
}
