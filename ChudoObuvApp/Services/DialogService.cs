using System.Windows;
using ChudoObuvApp.Views;

namespace ChudoObuvApp.Services
{
    public class DialogService : IDialogService
    {
        public void ShowInfo(string title, string message, string? actionHint = null)
        {
            ShowDialog(DialogSeverity.Info, title, message, actionHint, isConfirmation: false);
        }

        public void ShowWarning(string title, string message, string? actionHint = null)
        {
            ShowDialog(DialogSeverity.Warning, title, message, actionHint, isConfirmation: false);
        }

        public void ShowError(string title, string message, string? actionHint = null)
        {
            ShowDialog(DialogSeverity.Error, title, message, actionHint, isConfirmation: false);
        }

        public bool ShowConfirmation(string title, string message, string? actionHint = null)
        {
            return ShowDialog(DialogSeverity.Question, title, message, actionHint, isConfirmation: true);
        }

        private static bool ShowDialog(
            DialogSeverity severity,
            string title,
            string message,
            string? actionHint,
            bool isConfirmation)
        {
            MessageDialogWindow dialog = new MessageDialogWindow(
                severity,
                title,
                message,
                actionHint,
                isConfirmation);

            Window? owner = GetActiveOwnerWindow();
            if (owner != null && owner != dialog)
            {
                dialog.Owner = owner;
            }

            bool? result = dialog.ShowDialog();
            return result == true;
        }

        private static Window? GetActiveOwnerWindow()
        {
            if (Application.Current == null)
            {
                return null;
            }

            foreach (Window window in Application.Current.Windows)
            {
                if (window.IsActive && window.IsVisible)
                {
                    return window;
                }
            }

            Window? main = Application.Current.MainWindow;
            if (main != null && main.IsVisible)
            {
                return main;
            }

            return null;
        }
    }
}
