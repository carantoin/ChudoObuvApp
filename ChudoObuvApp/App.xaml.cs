using System.Windows;
using System.Windows.Threading;
using ChudoObuvApp.Services;
using ChudoObuvApp.ViewModels;
using ChudoObuvApp.Views;

namespace ChudoObuvApp
{
    public partial class App : Application
    {
        private IDialogService? _dialogService;

        protected override async void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            DispatcherUnhandledException += OnDispatcherUnhandledException;

            SettingsService settingsService = new SettingsService();
            DatabaseService databaseService = new DatabaseService(settingsService);
            UserSessionService sessionService = new UserSessionService();
            DialogService dialogService = new DialogService();
            _dialogService = dialogService;

            MainViewModel mainViewModel = new MainViewModel(
                databaseService,
                sessionService,
                dialogService);

            MainWindow mainWindow = new MainWindow
            {
                DataContext = mainViewModel
            };

            MainWindow = mainWindow;
            mainWindow.Show();

            await mainViewModel.InitializeAsync();
        }

        private void OnDispatcherUnhandledException(object sender, DispatcherUnhandledExceptionEventArgs e)
        {
            e.Handled = true;
            if (_dialogService != null)
            {
                _dialogService.ShowError(
                    "Непредвиденная ошибка",
                    $"Произошла ошибка: {e.Exception.Message}",
                    "Проверьте соединение с PostgreSQL или повторите действие.");
            }
            else
            {
                MessageBox.Show(
                    e.Exception.Message,
                    "Чудо Обувь — Ошибка",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }
    }
}
