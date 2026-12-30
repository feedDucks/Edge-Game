using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using OpenEdge.App.Services;

namespace OpenEdge.App.ViewModels;

public partial class LibraryViewModel : ObservableObject
{
    private readonly MediaLibraryService _library;
    private readonly Action _goBack;

    public ObservableCollection<string> Folders { get; } = new();

    [ObservableProperty]
    private string _summary = "0 files found";

    public LibraryViewModel(MediaLibraryService library, Action goBack)
    {
        _library = library;
        _goBack = goBack;
        Refresh();
    }

    public void AddFolderPath(string path)
    {
        _library.AddFolder(path);
        Refresh();
    }

    [RelayCommand]
    private void RemoveFolder(string? path)
    {
        if (path is null) return;
        _library.RemoveFolder(path);
        Refresh();
    }

    [RelayCommand]
    private void Back() => _goBack();

    private void Refresh()
    {
        Folders.Clear();
        foreach (var f in _library.Folders)
            Folders.Add(f);

        Summary = $"{_library.Items.Count} media files indexed";
    }
}
