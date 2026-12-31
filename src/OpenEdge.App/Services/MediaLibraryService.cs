using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace OpenEdge.App.Services;

public enum MediaKind { Image, Video }

public record MediaEntry(string Path, MediaKind Kind);

public class MediaLibraryService
{
    private static readonly string[] ImageExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".webp" }; // ".gif"
    private static readonly string[] VideoExtensions = { ".mp4", ".mkv", ".webm", ".avi", ".mov", ".wmv" };

    private readonly string _configPath;
    private readonly Random _rng = new();

    public List<string> Folders { get; private set; } = new();
    public List<MediaEntry> Items { get; private set; } = new();

    private readonly Queue<MediaEntry> _bag = new();

    public MediaLibraryService()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OpenEdge");
        Directory.CreateDirectory(dir);
        _configPath = Path.Combine(dir, "library.json");

        Load();
        Rescan();
    }

    public void AddFolder(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !Directory.Exists(path)) return;
        if (Folders.Contains(path, StringComparer.OrdinalIgnoreCase)) return;

        Folders.Add(path);
        Save();
        Rescan();
    }

    public void RemoveFolder(string path)
    {
        if (Folders.Remove(path))
        {
            Save();
            Rescan();
        }
    }

    public void Rescan()
    {
        var found = new List<MediaEntry>();
        foreach (var folder in Folders)
        {
            if (!Directory.Exists(folder)) continue;

            foreach (var file in Directory.EnumerateFiles(folder, "*.*", SearchOption.AllDirectories))
            {
                var ext = Path.GetExtension(file).ToLowerInvariant();
                if (ImageExtensions.Contains(ext))
                    found.Add(new MediaEntry(file, MediaKind.Image));
                else if (VideoExtensions.Contains(ext))
                    found.Add(new MediaEntry(file, MediaKind.Video));
            }
        }

        _bag.Clear();
        Items = found;
    }

    public MediaEntry? GetRandomItem()
    {
        if (Items.Count == 0) return null;
        return Items[_rng.Next(Items.Count)];
    }

    public MediaEntry? GetRandomItemBag()
    {
        if (Items.Count == 0) return null;
        if (_bag.Count == 0)
            foreach (var i in Items.OrderBy(_ => _rng.Next())) _bag.Enqueue(i);
        return _bag.Dequeue();
    }

    private void Load()
    {
        if (!File.Exists(_configPath)) return;
        try
        {
            var json = File.ReadAllText(_configPath);
            Folders = JsonSerializer.Deserialize<List<string>>(json) ?? new();
        }
        catch
        {
            Folders = new();
        }
    }

    private void Save()
    {
        var json = JsonSerializer.Serialize(Folders, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_configPath, json);
    }
}
