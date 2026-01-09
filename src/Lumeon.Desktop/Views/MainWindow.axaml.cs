using Avalonia.Controls;
using Lumeon.Desktop.Services;

namespace Lumeon.Desktop.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Set the dialog service for this window
    /// </summary>
    public void SetDialogService(IDialogService dialogService)
    {
        if (dialogService is DialogService service)
        {
            service.SetMainWindow(this);
        }
    }
}