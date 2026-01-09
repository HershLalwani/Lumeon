using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Lumeon.Desktop.Services;

/// <summary>
/// Dialog service implementation for Avalonia
/// </summary>
public class DialogService : IDialogService
{
    private Window? _mainWindow;

    /// <summary>
    /// Set the main window for showing dialogs
    /// </summary>
    public void SetMainWindow(Window window)
    {
        _mainWindow = window;
    }

    /// <summary>
    /// Show a folder picker dialog
    /// </summary>
    public async Task<string?> ShowFolderPickerAsync(string title = "Select folder")
    {
        if (_mainWindow == null)
            return null;

        var options = new FolderPickerOpenOptions
        {
            Title = title,
            AllowMultiple = false
        };

        var result = await _mainWindow.StorageProvider.OpenFolderPickerAsync(options);

        if (result.Count > 0)
        {
            return result[0].Path.LocalPath;
        }

        return null;
    }
}
