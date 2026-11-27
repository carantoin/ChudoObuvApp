using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class OrdersViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly Action<UserAccount, DateTime> _onStartNewOrder;
        private readonly Func<Task> _onCatalogDataChanged;
        private readonly Action _onGoBack;

        private bool _suppressSelectionLoad;

        [ObservableProperty]
        private ObservableCollection<OrderSummary> _orders = new ObservableCollection<OrderSummary>();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(HasSelectedOrder))]
        private OrderSummary? _selectedOrder;

        [ObservableProperty]
        private ObservableCollection<OrderDetailItem> _selectedOrderItems = new ObservableCollection<OrderDetailItem>();

        [ObservableProperty]
        private ObservableCollection<UserAccount> _customers = new ObservableCollection<UserAccount>();

        [ObservableProperty]
        private UserAccount? _selectedNewOrderCustomer;

        [ObservableProperty]
        private DateTime _newOrderDate = DateTime.Today;

        [ObservableProperty]
        private DateTime _editableOrderDate = DateTime.Today;

        [ObservableProperty]
        private bool _isLoading;

        public UserSessionService Session => _sessionService;

        public bool HasSelectedOrder => SelectedOrder != null;

        public bool CanEditOrderDetails => _sessionService.CanEditOrders;

        public string SelectedOrderTotalFormatted
        {
            get
            {
                decimal total = SelectedOrderItems.Sum(item => item.LineTotal);
                return $"{total:N2} ₽";
            }
        }

        public OrdersViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            Action<UserAccount, DateTime> onStartNewOrder,
            Func<Task> onCatalogDataChanged,
            Action onGoBack)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _onStartNewOrder = onStartNewOrder;
            _onCatalogDataChanged = onCatalogDataChanged;
            _onGoBack = onGoBack;
        }

        public async Task LoadDataAsync(int? selectOrderId = null)
        {
            IsLoading = true;
            try
            {
                int? targetOrderId = selectOrderId ?? SelectedOrder?.Id;

                List<OrderSummary> loadedOrders = await _databaseService.GetOrdersAsync();
                Orders = new ObservableCollection<OrderSummary>(loadedOrders);

                if (Customers.Count == 0)
                {
                    List<UserAccount> loadedUsers = await _databaseService.GetAllUsersAsync();
                    Customers = new ObservableCollection<UserAccount>(loadedUsers);

                    UserAccount? defaultCustomer = Customers.FirstOrDefault(
                        u => u.RoleType == UserRoleType.AuthorizedClient)
                        ?? Customers.FirstOrDefault(u => u.Id == _sessionService.CurrentUser?.Id)
                        ?? Customers.FirstOrDefault();

                    SelectedNewOrderCustomer = defaultCustomer;
                }

                OrderSummary? toSelect = targetOrderId.HasValue
                    ? Orders.FirstOrDefault(o => o.Id == targetOrderId.Value)
                    : Orders.FirstOrDefault();

                _suppressSelectionLoad = true;
                SelectedOrder = toSelect ?? Orders.FirstOrDefault();
                _suppressSelectionLoad = false;

                if (SelectedOrder != null)
                {
                    EditableOrderDate = SelectedOrder.OrderDate;
                    await LoadSelectedOrderItemsAsync(SelectedOrder.Id);
                }
                else
                {
                    SelectedOrderItems.Clear();
                    OnPropertyChanged(nameof(SelectedOrderTotalFormatted));
                }
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка загрузки заказов",
                    $"Не удалось загрузить список заказов: {ex.Message}",
                    "Проверьте подключение к PostgreSQL и повторите попытку.");
            }
            finally
            {
                _suppressSelectionLoad = false;
                IsLoading = false;
            }
        }

        partial void OnSelectedOrderChanged(OrderSummary? value)
        {
            if (_suppressSelectionLoad)
            {
                return;
            }

            if (value == null)
            {
                SelectedOrderItems.Clear();
                OnPropertyChanged(nameof(SelectedOrderTotalFormatted));
                return;
            }

            EditableOrderDate = value.OrderDate;
            _ = LoadSelectedOrderItemsAsync(value.Id);
        }

        private async Task LoadSelectedOrderItemsAsync(int orderId)
        {
            try
            {
                List<OrderDetailItem> items = await _databaseService.GetOrderItemsAsync(orderId);
                SelectedOrderItems = new ObservableCollection<OrderDetailItem>(items);
                OnPropertyChanged(nameof(SelectedOrderTotalFormatted));
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка загрузки состава заказа",
                    $"Не удалось загрузить позиции заказа: {ex.Message}");
            }
        }

        [RelayCommand]
        private void StartNewOrder()
        {
            if (!_sessionService.CanManageOrders)
            {
                _dialogService.ShowError(
                    "Недостаточно прав",
                    "Создание заказов из этого раздела доступно только Менеджеру и Администратору.");
                return;
            }

            if (SelectedNewOrderCustomer == null)
            {
                _dialogService.ShowWarning(
                    "Клиент не выбран",
                    "Выберите клиента для нового заказа.",
                    "Укажите клиента в выпадающем списке и повторите действие.");
                return;
            }

            _sessionService.DraftOrderItems.Clear();
            _onStartNewOrder(SelectedNewOrderCustomer, NewOrderDate);
        }

        [RelayCommand]
        private async Task SaveOrderDateAsync()
        {
            if (!CanEditOrderDetails)
            {
                _dialogService.ShowWarning(
                    "Операция запрещена",
                    "Редактирование даты заказа доступно только Администратору.",
                    "Менеджер может просматривать, добавлять и удалять заказы.");
                return;
            }

            if (SelectedOrder == null)
            {
                _dialogService.ShowWarning(
                    "Заказ не выбран",
                    "Выберите заказ в таблице слева перед изменением даты.");
                return;
            }

            try
            {
                int editedOrderId = SelectedOrder.Id;
                int editedOrderNumber = SelectedOrder.OrderNumber;
                await _databaseService.UpdateOrderDateAsync(editedOrderId, EditableOrderDate);
                await LoadDataAsync(editedOrderId);
                await _onCatalogDataChanged();

                _dialogService.ShowInfo(
                    "Дата заказа обновлена",
                    $"Для заказа №{editedOrderNumber} сохранена дата {EditableOrderDate:dd.MM.yyyy}.");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка обновления даты",
                    $"Не удалось изменить дату заказа: {ex.Message}");
            }
        }

        [RelayCommand]
        private async Task DeleteOrderItemAsync(OrderDetailItem? item)
        {
            if (!CanEditOrderDetails)
            {
                _dialogService.ShowWarning(
                    "Операция запрещена",
                    "Удаление товарных позиций из заказа доступно только Администратору.",
                    "Для удаления заказа целиком используйте кнопку «Удалить выбранный заказ».");
                return;
            }

            if (SelectedOrder == null || item == null)
            {
                return;
            }

            string extraHint = SelectedOrderItems.Count == 1
                ? "Это последняя позиция в заказе: товар вернётся на склад, а сумма заказа станет равна 0,00 ₽."
                : "Операция необратима: товар вернётся на склад, сумма заказа будет пересчитана.";

            bool confirmed = _dialogService.ShowConfirmation(
                "Удаление позиции заказа",
                $"Удалить «{item.ProductName}» (размер {item.SizeDisplay}, {item.Quantity} шт.) из заказа №{SelectedOrder.OrderNumber}?",
                extraHint);

            if (!confirmed)
            {
                return;
            }

            try
            {
                int currentOrderId = SelectedOrder.Id;
                await _databaseService.DeleteOrderItemAsync(currentOrderId, item.Id);
                await LoadDataAsync(currentOrderId);
                await _onCatalogDataChanged();

                _dialogService.ShowInfo(
                    "Позиция удалена",
                    $"Позиция «{item.ProductName}» удалена, остаток на складе восстановлен.");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка удаления позиции",
                    $"Не удалось удалить позицию из заказа: {ex.Message}");
            }
        }

        [RelayCommand]
        private async Task DeleteOrderAsync()
        {
            if (!_sessionService.CanManageOrders)
            {
                _dialogService.ShowWarning(
                    "Операция запрещена",
                    "Удаление заказов доступно только Менеджеру и Администратору.");
                return;
            }

            if (SelectedOrder == null)
            {
                _dialogService.ShowWarning(
                    "Заказ не выбран",
                    "Выберите заказ из списка слева, который требуется удалить.");
                return;
            }

            bool confirmed = _dialogService.ShowConfirmation(
                "Удаление заказа",
                $"Удалить заказ №{SelectedOrder.OrderNumber} от {SelectedOrder.OrderDateFormatted} ({SelectedOrder.CustomerFullName})?",
                "Действие необратимо: все позиции заказа будут удалены, а остатки возвращены на склад.");

            if (!confirmed)
            {
                return;
            }

            try
            {
                int deletedNumber = SelectedOrder.OrderNumber;
                await _databaseService.DeleteOrderAsync(SelectedOrder.Id);
                await LoadDataAsync();
                await _onCatalogDataChanged();

                _dialogService.ShowInfo(
                    "Заказ удалён",
                    $"Заказ №{deletedNumber} удалён, остатки в каталоге обновлены.");
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка удаления заказа",
                    $"Не удалось удалить заказ: {ex.Message}");
            }
        }

        [RelayCommand]
        private void GoBack()
        {
            _onGoBack();
        }
    }
}
