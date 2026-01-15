using CommunityToolkit.Maui.Storage;

namespace Lumeon.Desktop.Services;

/// <summary>
/// Dialog service implementation for MAUI
/// </summary>
public class DialogService : IDialogService
{
    /// <summary>
    /// Show a folder picker dialog
    /// </summary>
    public async Task<string?> ShowFolderPickerAsync(string title = "Select folder")
    {
        try
        {
            var result = await FolderPicker.Default.PickAsync(default);

            if (result.IsSuccessful)
            {
                return result.Folder?.Path;
            }

            return null;
        }
        catch (Exception)
        {
            // User cancelled or error occurred
            return null;
        }
    }

    /// <summary>
    /// Show a file picker dialog
    /// </summary>
    public async Task<string?> ShowFilePickerAsync(string title = "Select file", IDictionary<string, IEnumerable<string>>? fileTypes = null)
    {
        try
        {
            var options = new PickOptions
            {
                PickerTitle = title
            };

            var result = await FilePicker.Default.PickAsync(options);

            return result?.FullPath;
        }
        catch (Exception)
        {
            // User cancelled or error occurred
            return null;
        }
    }

    /// <summary>
    /// Show an alert dialog
    /// </summary>
    public async Task ShowAlertAsync(string title, string message, string cancel = "OK")
    {
        var page = GetCurrentPage();
        if (page != null)
        {
            await page.DisplayAlertAsync(title, message, cancel);
        }
    }

    /// <summary>
    /// Show a confirmation dialog
    /// </summary>
    public async Task<bool> ShowConfirmationAsync(string title, string message, string accept = "Yes", string cancel = "No")
    {
        var page = GetCurrentPage();
        if (page != null)
        {
            return await page.DisplayAlertAsync(title, message, accept, cancel);
        }
        return false;
    }

    private static Page? GetCurrentPage()
    {
        if (Application.Current?.Windows.Count > 0)
        {
            var window = Application.Current.Windows[0];
            return window.Page;
        }
        return null;
    }
}
