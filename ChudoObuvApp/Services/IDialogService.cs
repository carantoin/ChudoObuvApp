namespace ChudoObuvApp.Services
{
    public enum DialogSeverity
    {
        Info,
        Warning,
        Error,
        Question
    }

    public interface IDialogService
    {
        void ShowInfo(string title, string message, string? actionHint = null);

        void ShowWarning(string title, string message, string? actionHint = null);

        void ShowError(string title, string message, string? actionHint = null);

        bool ShowConfirmation(string title, string message, string? actionHint = null);
    }
}
