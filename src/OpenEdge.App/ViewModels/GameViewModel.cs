using System;
using System.IO;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LibVLCSharp.Shared;
using OpenEdge.App.Services;

namespace OpenEdge.App.ViewModels;

public partial class GameViewModel : ViewModelBase, IDisposable
{
    private const int ImageSeconds = 6;
    private const int MaxVideoSeconds = 45;

    private static LibVLC? _vlc;

    private readonly MediaLibraryService _library;
    private readonly Action _goBack;
    private readonly DispatcherTimer _timer = new();

    [ObservableProperty] private Bitmap? _currentImage;
    [ObservableProperty] private MediaPlayer? _player;
    [ObservableProperty] private string _statusText = "Press Next or wait...";
    [ObservableProperty] private bool _isVideo;
    [ObservableProperty] private bool _isPaused;

    public GameViewModel(MediaLibraryService library, Action goBack)
    {
        _library = library;
        _goBack = goBack;
        _timer.Tick += (_, _) => ShowNextRandom();

        ShowNextRandom();
    }

    [RelayCommand]
    public void ShowNextRandom()
    {
        _timer.Stop();
        IsPaused = false;

        MediaEntry? item = null;


        for (int i = 0; i < 10; i++)
        {
            item = _library.GetRandomItemBag();

            if (item is null || File.Exists(item.Path)) break;
            
            item = null;
        }
        if (item is null)
        {
            ClearImage();
            Player?.Stop();
            StatusText = "No playable media. Go back and add a folder in Media Sources.";
            return;
        }

        StatusText = Path.GetFileName(item.Path);

        if (item.Kind == MediaKind.Image) 
        {
            ShowImage(item.Path);
        } 
        else 
        {
            PlayVideo(item.Path);
        }
    }

    private void ShowImage(string path)
    {
        Player?.Stop();
        IsVideo = false;
        try
        {
            var old = CurrentImage;
            CurrentImage = new Bitmap(path);
            old?.Dispose();
            StartTimer(ImageSeconds);
        }
        catch (Exception ex)
        {
            StatusText = $"Failed to load image: {ex.Message}";
            StartTimer(1);
        }
    }

    private void PlayVideo(string path)
    {
        try
        {
            if (Player is null)
            {
                _vlc ??= new LibVLC();
                var p = new MediaPlayer(_vlc);
                p.EndReached += (_, _) => Dispatcher.UIThread.Post(ShowNextRandom);
                Player = p;
            }

            ClearImage();
            IsVideo = true;

            using var media = new Media(_vlc!, path, FromType.FromPath);
            Player.Play(media);
            StartTimer(MaxVideoSeconds);
        }
        catch (Exception ex)
        {
            IsVideo = false;
            StatusText = $"Failed to play video: {ex.Message}";
            StartTimer(1);
        }
    }

    [RelayCommand]
    private void TogglePause()
    {
        IsPaused = !IsPaused;
        if (IsPaused) 
        {
            _timer.Stop();
        }
        else 
        {
            StartTimer(IsVideo ? MaxVideoSeconds : ImageSeconds);
        }

        if (IsVideo) 
        {
            Player?.SetPause(IsPaused);
        }
    }

    [RelayCommand]
    private void Back()
    {
        Dispose();
        _goBack();
    }

    private void StartTimer(int seconds)
    {
        _timer.Interval = TimeSpan.FromSeconds(seconds);
        _timer.Start();
    }

    private void ClearImage()
    {
        var old = CurrentImage;
        CurrentImage = null;
        old?.Dispose();
    }

    public void Dispose()
    {
        _timer.Stop();
        ClearImage();
        var p = Player;
        Player = null;
        p?.Stop();
        p?.Dispose();
    }
}
