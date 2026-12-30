using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using System;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;

namespace OpenEdge.App.ViewModels;

public partial class MainViewModel : ObservableObject
{
    [ObservableProperty]
    private string _statusMessage = string.Empty;

    [RelayCommand]
    private void StartGame()
    {
        // TODO: Swap CurrentView to GameViewModel
        StatusMessage = "Starting game...";
    }

    [RelayCommand]
    private void OpenMediaSources()
    {
        // TODO: Swap CurrentView to MediaSourcesViewModel
        StatusMessage = "Opening media sources...";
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
