using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class LoginViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly Action _onLoginSuccess;
        private readonly Action _onGoBack;

        [ObservableProperty]
        private string _loginInput = string.Empty;

        [ObservableProperty]
        private bool _isBusy;

        public LoginViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            Action onLoginSuccess,
            Action onGoBack)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _onLoginSuccess = onLoginSuccess;
            _onGoBack = onGoBack;
        }

        [RelayCommand]
        private async Task SignInAsync()
        {
            if (IsBusy)
            {
                return;
            }

            string trimmedLogin = LoginInput.Trim();
            if (string.IsNullOrWhiteSpace(trimmedLogin))
            {
                _dialogService.ShowWarning(
                    "Некорректный логин",
                    "Поле логина не заполнено.",
                    "Введите ваш логин из списка пользователей и нажмите «Войти».");
                return;
            }

            if (trimmedLogin.Any(char.IsWhiteSpace))
            {
                _dialogService.ShowWarning(
                    "Некорректный формат логина",
                    "Логин не должен содержать пробелы.",
                    "Удалите пробелы и повторите попытку входа.");
                return;
            }

            IsBusy = true;
            try
            {
                UserAccount? user = await _databaseService.AuthenticateByLoginAsync(trimmedLogin);
                if (user == null)
                {
                    _dialogService.ShowError(
                        "Пользователь не найден",
                        $"Пользователь с логином «{trimmedLogin}» не зарегистрирован в базе данных.",
                        "Проверьте раскладку клавиатуры и правильность логина (пароль вводить не нужно).");
                    return;
                }

                _sessionService.SetAuthenticatedUser(user);
                _onLoginSuccess();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка подключения к базе данных",
                    $"Не удалось выполнить проверку логина: {ex.Message}",
                    "Проверьте параметры подключения к PostgreSQL в appsettings.json.");
            }
            finally
            {
                IsBusy = false;
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _onGoBack();
        }
    }
}
