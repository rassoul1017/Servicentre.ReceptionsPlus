using Servicentre.ReceptionsPlus.App.Acomba;

namespace Servicentre.ReceptionsPlus.App.Services;

/// <summary>
/// Verify that the Acomba company specified is openable during app startup.
/// If not, it will throw an exception & the app will immediately exit.
/// </summary>
public class AcombaConnectionInitializer : IHostedService {
    private ILogger<AcombaConnectionInitializer> _logger;
    private readonly AcombaService _acombaService;

    public AcombaConnectionInitializer(
        ILogger<AcombaConnectionInitializer> logger,
        AcombaService acombaService
        ) {
        _logger = logger;
        _acombaService = acombaService;
    }

    public async Task StartAsync(CancellationToken cancellationToken) {
        var result = await _acombaService.TestConnectionAsync();
        _logger.LogInformation("Acomba connection successful");
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
