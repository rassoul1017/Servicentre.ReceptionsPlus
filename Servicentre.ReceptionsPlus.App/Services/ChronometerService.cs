using System.Diagnostics;
using Timer = System.Timers.Timer;

namespace Servicentre.ReceptionsPlus.App.Services;

public class ChronometerService : IDisposable {
    private bool _paused = false;
    private readonly Timer _jsTimer;
    private readonly Stopwatch _timer;
    public event Action<TimeSpan>? OnTimeUpdated;
    public bool IsStopped => !_timer.IsRunning && !_paused;
    public bool IsRunning => _timer.IsRunning;
    public bool IsPaused => _paused;

    public ChronometerService() {
        _timer = new Stopwatch();
        _jsTimer = new Timer(1000);
        _jsTimer.Elapsed += (_, _) => {
            ElapsedTime = _timer.Elapsed;
            OnTimeUpdated?.Invoke(ElapsedTime);
        };
        _jsTimer.AutoReset = true;
    }

    public TimeSpan ElapsedTime { get; private set; }

    public void Dispose() {
        _jsTimer?.Dispose();
    }

    public void Start() {
        _paused = false;
        _timer.Start();
        _jsTimer.Start();
    }

    public void Pause() {
        _paused = true;
        _timer.Stop();
        _jsTimer.Stop();
    }

    public void Stop() {
        _paused = false;
        _timer.Reset();
        _jsTimer.Stop();
        ElapsedTime = TimeSpan.Zero;
        OnTimeUpdated?.Invoke(ElapsedTime);
    }
}