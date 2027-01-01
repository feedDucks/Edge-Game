using System;
using System.Collections.ObjectModel;
using System.IO;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenEdge.App.Services;
using OpenEdge.Core.Session;

namespace OpenEdge.App.ViewModels;

public partial class GameViewModel
{
    private const int LineSeconds = 6;

    private readonly DispatcherTimer _talk = new() { Interval = TimeSpan.FromSeconds(LineSeconds) };
    private Metronome? _beat;
    private DialoguePlayer? _dialogue;
    private bool _stroking;
    private bool _stopped;

    [ObservableProperty] private string _dialogueText = "";
    [ObservableProperty] private string _speedText = "";
    [ObservableProperty] private double _pulse = 0.4;

    public ObservableCollection<string> Choices { get; } = new();

    private void StartSession()
    {
        _beat = new Metronome();
        _beat.Beat += () => Pulse = Pulse < 1 ? 1 : 0.4;
        _dialogue = new DialoguePlayer(
            Path.Combine(AppContext.BaseDirectory, "lines"),
            "strokeStories",
            _ => false, // TODO: SettingsRegistry.IsEnabled once the settings screen exists
            name => name switch { "mood" => 50, "bpm" => _beat.Bpm, _ => 0 });

        _talk.Tick += (_, _) => Advance();
        SetStroking(true, Random.Shared.Next(40, 80));
        _talk.Start();
        Advance();
    }

    private void Advance()
    {
        var step = _dialogue?.Next();
        if (step is null) return;

        if (step.Text.Length > 0) DialogueText = step.Text;
        foreach (var c in step.Choices) Choices.Add(c);
        if (step.Choices.Count > 0) _talk.Stop();

        var changed = false;
        foreach (var command in step.Commands)
        {
            var bpm = _beat!.Bpm;
            switch (command.Name)
            {
                case "SPEED" when int.TryParse(command.Arg, out var n): SetStroking(_stroking, n); break;
                case "SPEEDUP": SetStroking(true, bpm + Random.Shared.Next(60, 80)); break;
                case "SPEEDDOWN": SetStroking(true, (int)(bpm * (0.1 + Random.Shared.NextDouble() * 0.7))); break;
                case "STROKESLOW": SetStroking(true, Random.Shared.Next(10, 40)); break;
                case "STROKENORMAL": SetStroking(true, Random.Shared.Next(40, 80)); break;
                case "STROKEFAST": SetStroking(true, Random.Shared.Next(80, 120)); break;
                case "STROKEON": SetStroking(true, bpm); break;
                case "STROKEOFF" or "STOPSTROKING" or "SILENTSTOP": SetStroking(false, bpm); break;
                case "ENDSESSION": StopSession(); return;
                default: continue;
            }
            changed = true;
        }

        // Occasional tempo change when the script does not set one.
        if (!changed && _stroking && Random.Shared.Next(6) == 0)
            SetStroking(true, Random.Shared.Next(30, 120));
    }

    private void SetStroking(bool on, int bpm)
    {
        _stroking = on;
        _beat!.SetBpm(bpm);
        if (on) _beat.Start(); else _beat.Stop();
        SpeedText = on ? $"{_beat.Bpm} BPM" : "Hands off";
    }

    [RelayCommand]
    private void Choose(string choice)
    {
        Choices.Clear();
        _dialogue?.Choose(choice);
        _talk.Start();
        Advance();
    }

    /// <summary>Safeword: halts the beat, dialogue and media until the player leaves the screen.</summary>
    [RelayCommand]
    private void StopSession()
    {
        _stopped = true;
        _talk.Stop();
        _beat?.Stop();
        _timer.Stop();
        Player?.SetPause(true);
        Choices.Clear();
        SpeedText = "Stopped";
        DialogueText = "Session stopped.";
    }

    partial void OnIsPausedChanged(bool value)
    {
        if (_stopped) return;
        if (value)
        {
            _talk.Stop();
            _beat?.Stop();
        }
        else
        {
            if (Choices.Count == 0) _talk.Start();
            if (_stroking) _beat?.Start();
        }
    }

    private void DisposeSession()
    {
        _talk.Stop();
        _beat?.Dispose();
        _beat = null;
    }
}
