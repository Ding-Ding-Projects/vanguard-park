using System.Windows.Threading;

namespace VanguardPark.Core;

/// <summary>Raises GameStopped once League has been seen running and then stays closed for the grace period.</summary>
public class GameWatcher
{
    readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    bool _seen;
    DateTime? _goneSince;

    public TimeSpan Grace { get; set; } = TimeSpan.FromSeconds(20);
    public bool GameRunning { get; private set; }
    public event Action? GameStarted;
    public event Action? GameStopped;

    public GameWatcher() => _timer.Tick += (_, _) => Poll();

    public void Start() => _timer.Start();

    void Poll()
    {
        var running = RiotClient.IsLeagueRunning();
        if (running)
        {
            _goneSince = null;
            if (!GameRunning)
            {
                GameRunning = true;
                _seen = true;
                GameStarted?.Invoke();
            }
            return;
        }

        GameRunning = false;
        if (!_seen) return;
        _goneSince ??= DateTime.UtcNow;
        if (DateTime.UtcNow - _goneSince >= Grace)
        {
            _seen = false;
            _goneSince = null;
            GameStopped?.Invoke();
        }
    }
}
