using System.Threading.Tasks;

namespace Lumeon.Desktop.Services;

/// <summary>
/// Service for showing dialogs
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Show a folder picker dialog
    /// </summary>
    Task<string?> ShowFolderPickerAsync(string title = "Select folder");
}
