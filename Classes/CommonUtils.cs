using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace ShadowColorizer.Classes;

public static class CommonUtils
{
    private static async Task<IStorageFolder?> GetStartLocation(Window parentWindow)
    {
        return await parentWindow.StorageProvider.TryGetFolderFromPathAsync(CommonFilePaths.AppStart);
    }

    public static async Task<string?> SetFolderPath(string title, Window parentWindow, string? startPath = null)
    {
        IStorageFolder? startLocation = null;
        if (!string.IsNullOrEmpty(startPath) && Directory.Exists(startPath))
        {
            startLocation = await parentWindow.StorageProvider.TryGetFolderFromPathAsync(startPath);
        }

        var folders = await parentWindow.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = title,
            SuggestedStartLocation = startLocation ?? await GetStartLocation(parentWindow),
        });
        return folders.Count > 0 ? folders[0].Path.LocalPath : null;
    }

    public static async Task<string[]?> SetOpenFilePath(string title, FilePickerFileType filter, Window parentWindow)
    {
        var files = await parentWindow.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = title,
            FileTypeFilter = new List<FilePickerFileType> { filter },
            SuggestedStartLocation = await GetStartLocation(parentWindow),
            AllowMultiple = false,
        });
        return files.Count > 0 ? files.Select(f => f.Path.LocalPath).ToArray() : null;
    }

    public static async Task<string?> SetSaveFilePath(string title, FilePickerFileType filter, Window parentWindow)
    {
        var file = await parentWindow.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = title,
            FileTypeChoices = new List<FilePickerFileType> { filter },
            SuggestedStartLocation = await GetStartLocation(parentWindow),
        });
        return file?.Path.LocalPath;
    }
}
