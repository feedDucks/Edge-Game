using System;
using System.IO;
using System.Threading.Tasks;
using Avalonia.Threading;
using LibVLCSharp.Shared;

namespace OpenEdge.App.Services;

public sealed class Metronome : IDisposable
{
    private readonly LibVLC _vlc = new();
    private readonly Media _click;
    private readonly MediaPlayer _player;
    private readonly DispatcherTimer _timer = new();
    private readonly object _gate = new();
    private bool _disposed;


    public int Bpm { get; private set; }
    public event Action? Beat;

    public Metronome()
    {
        _click = new Media(_vlc, Path.Combine(AppContext.BaseDirectory, "audio", "tickLong.wav"), FromType.FromPath);
        _player = new MediaPlayer(_click);
        _timer.Tick += (_, _) => Tick();
        SetBpm(60);
    }

    public void SetBpm(int bpm)
    {
        Bpm = Math.Clamp(bpm, 10, 420);
        _timer.Interval = TimeSpan.FromSeconds(60.0 / Bpm);
    }

    public void Start() => _timer.Start();
    public void Stop() => _timer.Stop();

    private void Tick()
    {
        Beat?.Invoke();
        // Off the UI thread: LibVLC Stop() blocks.
        Task.Run(() =>
        {
            lock (_gate)
            {
                if (_disposed) return;
                _player.Stop();
                _player.Play();
            }
        });
    }

    public void Dispose()
    {
        _timer.Stop();
        lock (_gate)
        {
            _disposed = true;
            _player.Dispose();
            _click.Dispose();
            _vlc.Dispose();
        }
    }
}
