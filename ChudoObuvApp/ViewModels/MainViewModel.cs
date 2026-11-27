using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class MainViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly Stack<ObservableObject> _navigationHistory = new Stack<ObservableObject>();

        private readonly CatalogViewModel _mainCatalogViewModel;
        private ProductCatalogItem? _lastOrderProduct;
        private UserAccount? _lastOrderCustomer;
        private DateTime? _lastOrderDate;
        private bool _lastOrderIsManagerFlow;

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(WindowTitle))]
        [NotifyPropertyChangedFor(nameof(IsNotOnLoginView))]
        [NotifyPropertyChangedFor(nameof(ShowOrdersNavButton))]
        [NotifyPropertyChangedFor(nameof(ShowCurrentDraftButton))]
        private ObservableObject _currentViewModel;

        [ObservableProperty]
        private bool _canGoBack;

        public UserSessionService Session => _sessionService;

        public string LogoPath => ImagePathResolver.ResolveLogoPath();

        public string WindowTitle => CurrentViewModel switch
        {
            LoginViewModel => "Чудо Обувь — Авторизация",
            ProductOrderViewModel => "Чудо Обувь — Просмотр товара и оформление заказа",
            OrdersViewModel => "Чудо Обувь — Управление заказами",
            CatalogViewModel catalog when catalog.IsOrderPickerMode => "Чудо Обувь — Выбор товара для нового заказа",
            _ => "Чудо Обувь — Каталог товаров"
        };

        public bool IsNotOnLoginView => CurrentViewModel is not LoginViewModel;

        public bool ShowOrdersNavButton =>
            _sessionService.CanManageOrders && CurrentViewModel is not OrdersViewModel;

        public bool ShowCurrentDraftButton =>
            _sessionService.IsAuthenticated
            && _sessionService.DraftOrderItems.Count > 0
            && CurrentViewModel is not ProductOrderViewModel
            && _lastOrderProduct != null;

        public MainViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;

            _sessionService.DraftOrderItems.CollectionChanged += (_, _) =>
            {
                OnPropertyChanged(nameof(ShowCurrentDraftButton));
            };

            _mainCatalogViewModel = new CatalogViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                OpenProductDetails,
                NavigateToLogin);

            _currentViewModel = _mainCatalogViewModel;
        }

        public async Task InitializeAsync()
        {
            try
            {
                await _databaseService.TestConnectionAsync();
                await _mainCatalogViewModel.LoadDataAsync();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка подключения к PostgreSQL",
                    $"Не удалось подключиться к базе данных при запуске: {ex.Message}",
                    "Проверьте параметры подключения в appsettings.json и убедитесь, что служба PostgreSQL запущена.");
            }
        }

        [RelayCommand]
        private void NavigateToLogin()
        {
            if (CurrentViewModel is LoginViewModel)
            {
                return;
            }

            LoginViewModel loginVm = new LoginViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                OnLoginSucceeded,
                GoBack);

            NavigateTo(loginVm);
        }

        [RelayCommand]
        private void Logout()
        {
            if (_sessionService.DraftOrderItems.Count > 0)
            {
                bool confirm = _dialogService.ShowConfirmation(
                    "Выход из системы",
                    "В текущем заказе есть неподтверждённые позиции.",
                    "При выходе из учётной записи черновик заказа будет очищен. Продолжить?");

                if (!confirm)
                {
                    return;
                }
            }

            _sessionService.Logout();
            _lastOrderProduct = null;
            _lastOrderCustomer = null;
            _lastOrderDate = null;
            _lastOrderIsManagerFlow = false;

            _navigationHistory.Clear();
            UpdateBackState();

            _mainCatalogViewModel.RefreshAccessState();
            CurrentViewModel = _mainCatalogViewModel;
            OnPropertyChanged(nameof(ShowOrdersNavButton));
            _ = _mainCatalogViewModel.LoadDataAsync();
        }

        [RelayCommand]
        private async Task NavigateToOrdersAsync()
        {
            if (!_sessionService.CanManageOrders)
            {
                _dialogService.ShowWarning(
                    "Доступ ограничен",
                    "Работа со списком заказов доступна только ролям «Менеджер» и «Администратор».");
                return;
            }

            OrdersViewModel ordersVm = new OrdersViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                OpenOrderCatalogPicker,
                RefreshMainCatalogAsync,
                GoBack);

            NavigateTo(ordersVm);
            await ordersVm.LoadDataAsync();
        }

        [RelayCommand]
        private void OpenCurrentDraftOrder()
        {
            if (_lastOrderProduct == null)
            {
                return;
            }

            OpenProductDetails(
                _lastOrderProduct,
                _lastOrderCustomer,
                _lastOrderDate,
                _lastOrderIsManagerFlow);
        }

        [RelayCommand]
        private void GoBack()
        {
            if (_navigationHistory.Count == 0)
            {
                return;
            }

            ObservableObject previous = _navigationHistory.Pop();
            UpdateBackState();
            CurrentViewModel = previous;
            OnPropertyChanged(nameof(ShowOrdersNavButton));

            if (previous is CatalogViewModel catalogVm)
            {
                catalogVm.RefreshAccessState();
            }
        }

        private void NavigateTo(ObservableObject targetViewModel)
        {
            _navigationHistory.Push(CurrentViewModel);
            UpdateBackState();
            CurrentViewModel = targetViewModel;
            OnPropertyChanged(nameof(ShowOrdersNavButton));
        }

        private void UpdateBackState()
        {
            CanGoBack = _navigationHistory.Count > 0;
        }

        private void OnLoginSucceeded()
        {
            _navigationHistory.Clear();
            UpdateBackState();
            _mainCatalogViewModel.RefreshAccessState();
            CurrentViewModel = _mainCatalogViewModel;
            OnPropertyChanged(nameof(ShowOrdersNavButton));
            _ = _mainCatalogViewModel.LoadDataAsync();
        }

        private void OpenProductDetails(
            ProductCatalogItem product,
            UserAccount? customerOverride,
            DateTime? orderDateOverride)
        {
            bool isManagerFlow = CurrentViewModel is CatalogViewModel catalog && catalog.IsOrderPickerMode;
            OpenProductDetails(product, customerOverride, orderDateOverride, isManagerFlow);
        }

        private void OpenProductDetails(
            ProductCatalogItem product,
            UserAccount? customerOverride,
            DateTime? orderDateOverride,
            bool isManagerFlow)
        {
            UserAccount effectiveCustomer = customerOverride
                ?? _sessionService.CurrentUser
                ?? throw new InvalidOperationException("Пользователь не авторизован.");

            _lastOrderProduct = product;
            _lastOrderCustomer = effectiveCustomer;
            _lastOrderDate = orderDateOverride ?? DateTime.Today;
            _lastOrderIsManagerFlow = isManagerFlow;

            ProductOrderViewModel orderVm = new ProductOrderViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                product.Id,
                effectiveCustomer,
                orderDateOverride ?? DateTime.Today,
                isManagerFlow,
                async () =>
                {
                    await _mainCatalogViewModel.LoadDataAsync();
                    if (isManagerFlow)
                    {
                        await ReturnToOrdersAfterCreationAsync();
                    }
                    else
                    {
                        _navigationHistory.Clear();
                        UpdateBackState();
                        CurrentViewModel = _mainCatalogViewModel;
                        OnPropertyChanged(nameof(ShowOrdersNavButton));
                    }
                },
                GoBack,
                () =>
                {
                    if (isManagerFlow)
                    {
                        ReturnToOrdersWithoutRefresh();
                    }
                    else
                    {
                        _navigationHistory.Clear();
                        UpdateBackState();
                        CurrentViewModel = _mainCatalogViewModel;
                        OnPropertyChanged(nameof(ShowOrdersNavButton));
                    }
                });

            NavigateTo(orderVm);
            _ = orderVm.LoadProductAsync();
        }

        private void OpenOrderCatalogPicker(UserAccount customer, DateTime orderDate)
        {
            CatalogViewModel pickerCatalogVm = new CatalogViewModel(
                _databaseService,
                _sessionService,
                _dialogService,
                OpenProductDetails,
                NavigateToLogin,
                isOrderPickerMode: true,
                targetOrderCustomer: customer,
                targetOrderDate: orderDate,
                onCancelPicker: GoBack);

            NavigateTo(pickerCatalogVm);
            _ = pickerCatalogVm.LoadDataAsync();
        }

        private async Task ReturnToOrdersAfterCreationAsync()
        {
            while (_navigationHistory.Count > 0 && CurrentViewModel is not OrdersViewModel)
            {
                CurrentViewModel = _navigationHistory.Pop();
            }

            UpdateBackState();
            OnPropertyChanged(nameof(ShowOrdersNavButton));

            if (CurrentViewModel is OrdersViewModel ordersVm)
            {
                await ordersVm.LoadDataAsync();
            }
        }

        private void ReturnToOrdersWithoutRefresh()
        {
            while (_navigationHistory.Count > 0 && CurrentViewModel is not OrdersViewModel)
            {
                CurrentViewModel = _navigationHistory.Pop();
            }

            UpdateBackState();
            OnPropertyChanged(nameof(ShowOrdersNavButton));
        }

        private async Task RefreshMainCatalogAsync()
        {
            await _mainCatalogViewModel.LoadDataAsync();
        }
    }
}
