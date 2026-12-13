using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using VanguardPark.Core;

namespace VanguardPark;

public partial class MainWindow : Window
{
    readonly Settings _settings = Settings.Load();
    readonly GameWatcher _watcher = new();
    bool _busy;

    public MainWindow(bool playOnOpen, bool solid = false)
    {
        InitializeComponent();
        SourceInitialized += (_, _) =>
        {
            var fallback = (Brush)FindResource("FallbackBackdrop");
            if (solid) Background = fallback;
            else Glass.Apply(this, fallback);
        };
        SizeChanged += (_, _) => ControlsGrid.Columns = ActualWidth < 680 ? 1 : 2;
        ParkOnExit.IsChecked = _settings.ParkWhenGameCloses;
        LaunchAfterRestart.IsChecked = _settings.LaunchAfterRestart;

        _watcher.Grace = TimeSpan.FromSeconds(Math.Max(5, _settings.ExitGraceSeconds));
        _watcher.GameStarted += () => { Report("League is running."); Refresh(); };
        _watcher.GameStopped += OnGameStopped;
        _watcher.Start();

        Refresh();
        Loaded += async (_, _) =>
        {
            if (playOnOpen)
            {
                Report("Started after restart.");
                await PlayAsync();
            }
        };
    }

    void Report(string message)
    {
        ActivityList.Items.Insert(0, Log.Write(message));
        while (ActivityList.Items.Count > 50) ActivityList.Items.RemoveAt(ActivityList.Items.Count - 1);
        ActivityEmpty.Visibility = Visibility.Collapsed;
    }

    void SetChip(string text, string brushKey)
    {
        StateChipText.Text = text;
        StateDot.Fill = (Brush)FindResource(brushKey);
    }

    void Refresh()
    {
        var state = VanguardControl.GetState();
        var client = RiotClient.FindClient(_settings.RiotClientPath);
        StateTitle.Text = _watcher.GameRunning ? "In game" : state switch
        {
            VanguardState.Active => "Ready to play",
            VanguardState.ActivePendingRestart => "Restart needed",
            VanguardState.Parked => "Parked",
            VanguardState.ParkedPendingRestart => "Parked after restart",
            _ => "Vanguard not installed",
        };
        StateDetail.Text = VanguardControl.Describe(state);
        if (_watcher.GameRunning) SetChip("Vanguard on, game running", "Success");
        else switch (state)
        {
            case VanguardState.Active: SetChip("Vanguard on", "Warning"); break;
            case VanguardState.ActivePendingRestart: SetChip("Vanguard enabled, not loaded", "Warning"); break;
            case VanguardState.Parked: SetChip("Vanguard off", "Success"); break;
            case VanguardState.ParkedPendingRestart: SetChip("Off after restart", "Tertiary"); break;
            default: SetChip("Not installed", "OnSurfaceVariant"); break;
        }
        ClientDetail.Text = client is null ? "Riot Client not found." : $"Riot Client: {client}";

        RestartButton.Visibility = state is VanguardState.ActivePendingRestart or VanguardState.ParkedPendingRestart
            ? Visibility.Visible : Visibility.Collapsed;
        PlayButton.IsEnabled = !_busy && client is not null && !_watcher.GameRunning;
        ParkButton.IsEnabled = !_busy && !_watcher.GameRunning
            && state is VanguardState.Active or VanguardState.ActivePendingRestart;
        UnparkButton.IsEnabled = !_busy && state is VanguardState.Parked or VanguardState.ParkedPendingRestart;
    }

    async Task<bool> RunElevatedAsync(string verb, string label)
    {
        _busy = true;
        Refresh();
        Report($"{label}: waiting for the administrator prompt.");
        var result = await Elevation.RunAsync(verb);
        Report($"{label}: {result.Message}");
        _busy = false;
        Refresh();
        return result.Ok;
    }

    async Task PlayAsync()
    {
        var client = RiotClient.FindClient(_settings.RiotClientPath);
        if (client is null)
        {
            Report("Riot Client not found. Install League of Legends first.");
            return;
        }

        var state = VanguardControl.GetState();
        if (state is VanguardState.Parked or VanguardState.ParkedPendingRestart)
        {
            if (!await RunElevatedAsync("--unpark", "Unpark")) return;
            state = VanguardControl.GetState();
        }

        if (state == VanguardState.Active || state == VanguardState.NotInstalled)
        {
            RiotClient.CancelLaunchAfterRestart();
            RiotClient.LaunchLeague(client);
            Report("Launching League of Legends.");
            return;
        }

        if (_settings.LaunchAfterRestart)
        {
            RiotClient.ScheduleLaunchAfterRestart();
            Report("Vanguard loads at boot. Restart Windows; League launches after you sign in.");
        }
        else
        {
            Report("Vanguard loads at boot. Restart Windows, then press Play.");
        }
        Refresh();
    }

    async void OnGameStopped()
    {
        Report("League closed.");
        if (_settings.ParkWhenGameCloses && VanguardControl.GetState() == VanguardState.Active)
            await RunElevatedAsync("--park", "Park");
        if (VanguardControl.GetState() == VanguardState.ParkedPendingRestart)
            Report("The Vanguard driver is still loaded until you restart. Restart when convenient to fully unload it.");
        Refresh();
    }

    async void Play_Click(object sender, RoutedEventArgs e) => await PlayAsync();
    async void Park_Click(object sender, RoutedEventArgs e) => await RunElevatedAsync("--park", "Park");

    async void Unpark_Click(object sender, RoutedEventArgs e)
    {
        if (await RunElevatedAsync("--unpark", "Unpark")) Report("Restart Windows before playing.");
    }

    void Refresh_Click(object sender, RoutedEventArgs e) => Refresh();

    void Restart_Click(object sender, RoutedEventArgs e)
    {
        var answer = MessageBox.Show(this,
            "Restart Windows now? Save your work in other apps first.",
            "Vanguard Park", MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (answer != MessageBoxResult.Yes) return;
        Report("Restart requested by the user.");
        Process.Start(new ProcessStartInfo("shutdown.exe", "/r /t 5") { CreateNoWindow = true, UseShellExecute = false });
    }

    void Setting_Changed(object sender, RoutedEventArgs e)
    {
        _settings.ParkWhenGameCloses = ParkOnExit.IsChecked == true;
        _settings.LaunchAfterRestart = LaunchAfterRestart.IsChecked == true;
        _settings.Save();
        if (!_settings.LaunchAfterRestart) RiotClient.CancelLaunchAfterRestart();
    }
}
