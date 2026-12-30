using System;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenEdge.App.Services;

namespace OpenEdge.App.ViewModels;

public partial class GameViewModel : ObservableObject, IDisposable
{
    private readonly MediaLibraryService _library;
    private readonly Action _goBack;
    private readonly DispatcherTimer _timer;

    [ObservableProperty]
    private Bitmap? _currentImage;

    [ObservableProperty]
    private string _statusText = "Press Next or wait...";

    [ObservableProperty]
    private bool _isVideo;

    public GameViewModel(MediaLibraryService library, Action goBack)
    {
        _library = library;
        _goBack = goBack;

        _timer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(5)
        };
        _timer.Tick += (_, _) => ShowNextRandom();

        ShowNextRandom();
        _timer.Start();
    }

    [RelayCommand]
    public void ShowNextRandom()
    {
        var item = _library.GetRandomItem();
        if (item is null)
        {
            CurrentImage?.Dispose();
            CurrentImage = null;
            IsVideo = false;
            StatusText = "Library is empty. Go back and add a folder in Media Sources.";
            return;
        }

        if (item.Kind == MediaKind.Image)
        {
            try
            {
                var old = CurrentImage;
                CurrentImage = new Bitmap(item.Path);
                old?.Dispose();
                IsVideo = false;
                StatusText = System.IO.Path.GetFileName(item.Path);
            }
            catch (Exception ex)
            {
                StatusText = $"Failed to load image: {ex.Message}";
            }
        }
        else
        {
            // Placeholder until LibVLCSharp is wired up
            CurrentImage?.Dispose();
            CurrentImage = null;
            IsVideo = true;
            StatusText = $"[VIDEO] {System.IO.Path.GetFileName(item.Path)}";
        }
    }

    [RelayCommand]
    private void Back()
    {
        Dispose();
        _goBack();
    }

    public void Dispose()
    {
        _timer.Stop();
        CurrentImage?.Dispose();
        CurrentImage = null;
    }
}
