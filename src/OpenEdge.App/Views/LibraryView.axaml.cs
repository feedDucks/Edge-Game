using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Platform.Storage;
using OpenEdge.App.ViewModels;

namespace OpenEdge.App.Views;

public partial class LibraryView : UserControl
{
    public LibraryView() => InitializeComponent();

    private async void OnAddFolderClick(object? sender, RoutedEventArgs e)
    {
        var topLevel = TopLevel.GetTopLevel(this);
        if (topLevel is null || DataContext is not LibraryViewModel vm) return;

        var folders = await topLevel.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Select Picture/Video Folder",
            AllowMultiple = false
        });

        if (folders.Count > 0)
        {
            var localPath = folders[0].TryGetLocalPath();
            if (!string.IsNullOrEmpty(localPath))
                vm.AddFolderPath(localPath);
        }
    }
}