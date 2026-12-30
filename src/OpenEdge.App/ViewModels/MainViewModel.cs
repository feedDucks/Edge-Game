using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using OpenEdge.App.Services;

namespace OpenEdge.App.ViewModels;

public partial class MainViewModel : ObservableObject
{

    private readonly MediaLibraryService _library = new();

    [ObservableProperty]
    private object? _currentView; // null = Main Menu

    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [RelayCommand]
    private void StartGame()
    {
        StatusMessage = "Starting game...";
        CurrentView = new GameViewModel(_library, () => CurrentView = null);
    }

    [RelayCommand]
    private void OpenMediaSources()
    {
        StatusMessage = "Opening media sources...";
        CurrentView = new LibraryViewModel(_library, () => CurrentView = null);
    }

    [RelayCommand]
    private void OpenSettings()
    {
        // TODO: Swap CurrentView to SettingsViewModel
        StatusMessage = "Opening settings...";
    }

    [RelayCommand]
    private void Exit()
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.Shutdown();
        }
    }
}
