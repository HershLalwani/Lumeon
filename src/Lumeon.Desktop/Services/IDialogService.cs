namespace Lumeon.Desktop.Services;

/// <summary>
/// Service interface for dialog operations
/// </summary>
public interface IDialogService
{
    /// <summary>
    /// Show a folder picker dialog
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <returns>Selected folder path or null if cancelled</returns>
    Task<string?> ShowFolderPickerAsync(string title = "Select folder");

    /// <summary>
    /// Show a file picker dialog
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="fileTypes">Allowed file types</param>
    /// <returns>Selected file path or null if cancelled</returns>
    Task<string?> ShowFilePickerAsync(string title = "Select file", IDictionary<string, IEnumerable<string>>? fileTypes = null);

    /// <summary>
    /// Show an alert dialog
    /// </summary>
    /// <param name="title">Alert title</param>
    /// <param name="message">Alert message</param>
    /// <param name="cancel">Cancel button text</param>
    Task ShowAlertAsync(string title, string message, string cancel = "OK");

    /// <summary>
    /// Show a confirmation dialog
    /// </summary>
    /// <param name="title">Dialog title</param>
    /// <param name="message">Dialog message</param>
    /// <param name="accept">Accept button text</param>
    /// <param name="cancel">Cancel button text</param>
    /// <returns>True if accepted, false if cancelled</returns>
    Task<bool> ShowConfirmationAsync(string title, string message, string accept = "Yes", string cancel = "No");
}
