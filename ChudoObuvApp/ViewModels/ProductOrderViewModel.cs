using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public partial class ProductOrderViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly int _productId;
        private readonly UserAccount _orderCustomer;
        private readonly bool _isManagerOrderFlow;
        private readonly Func<Task> _onOrderConfirmed;
        private readonly Action _onGoBack;
        private readonly Action _onOrderCancelled;

        [ObservableProperty]
        private ProductCatalogItem? _product;

        [ObservableProperty]
        private ObservableCollection<SizeStockItem> _availableSizes = new ObservableCollection<SizeStockItem>();

        [ObservableProperty]
        [NotifyPropertyChangedFor(nameof(RemainingAvailableForSelectedSize))]
        [NotifyPropertyChangedFor(nameof(MaxQuantityHint))]
        private SizeStockItem? _selectedSize;

        [ObservableProperty]
        private string _quantityText = "1";

        [ObservableProperty]
        private DateTime _orderDate = DateTime.Today;

        [ObservableProperty]
        private bool _isLoading;

        public UserSessionService Session => _sessionService;

        public ObservableCollection<CartOrderItem> DraftOrderItems => _sessionService.DraftOrderItems;

        public string OrderCustomerFullName => _orderCustomer.FullName;

        public bool CanEditNewOrderDate => _isManagerOrderFlow || _sessionService.CanManageOrders;

        public int RemainingAvailableForSelectedSize
        {
            get
            {
                if (SelectedSize == null)
                {
                    return 0;
                }

                CartOrderItem? existingInCart = DraftOrderItems.FirstOrDefault(
                    item => item.StockItemId == SelectedSize.StockItemId);
                int alreadyInCart = existingInCart?.Quantity ?? 0;
                int remaining = SelectedSize.AvailableQuantity - alreadyInCart;
                return remaining > 0 ? remaining : 0;
            }
        }

        public string MaxQuantityHint
        {
            get
            {
                if (SelectedSize == null)
                {
                    return "Нет доступных размеров для заказа.";
                }

                return $"Доступно для добавления: до {RemainingAvailableForSelectedSize} пар (остаток на складе: {SelectedSize.AvailableQuantity} шт.).";
            }
        }

        public decimal DraftOrderTotal => DraftOrderItems.Sum(item => item.LineTotal);

        public string DraftOrderTotalFormatted => $"{DraftOrderTotal:N2} ₽";

        public bool HasAvailableSizes => AvailableSizes.Count > 0;

        public ProductOrderViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            int productId,
            UserAccount orderCustomer,
            DateTime orderDate,
            bool isManagerOrderFlow,
            Func<Task> onOrderConfirmed,
            Action onGoBack,
            Action onOrderCancelled)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _productId = productId;
            _orderCustomer = orderCustomer;
            _orderDate = orderDate;
            _isManagerOrderFlow = isManagerOrderFlow;
            _onOrderConfirmed = onOrderConfirmed;
            _onGoBack = onGoBack;
            _onOrderCancelled = onOrderCancelled;
        }

        public async Task LoadProductAsync()
        {
            IsLoading = true;
            try
            {
                ProductCatalogItem? freshProduct = await _databaseService.GetProductDetailsAsync(
                    _productId,
                    DateTime.Today);

                if (freshProduct == null)
                {
                    _dialogService.ShowError(
                        "Товар не найден",
                        "Выбранная модель обуви отсутствует в базе данных.",
                        "Вернитесь в каталог и обновите список товаров.");
                    _onGoBack();
                    return;
                }

                Product = freshProduct;

                List<SizeStockItem> inStockSizes = freshProduct.AvailableSizes
                    .Where(item => item.AvailableQuantity > 0)
                    .ToList();

                AvailableSizes = new ObservableCollection<SizeStockItem>(inStockSizes);
                SelectedSize = AvailableSizes.FirstOrDefault();
                QuantityText = "1";

                OnPropertyChanged(nameof(HasAvailableSizes));
                OnPropertyChanged(nameof(RemainingAvailableForSelectedSize));
                OnPropertyChanged(nameof(MaxQuantityHint));
                NotifyDraftTotalsChanged();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка загрузки карточки товара",
                    $"Не удалось загрузить данные модели из базы данных: {ex.Message}",
                    "Проверьте подключение к PostgreSQL и повторите попытку.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void AddToOrder()
        {
            if (Product == null)
            {
                return;
            }

            if (SelectedSize == null)
            {
                _dialogService.ShowWarning(
                    "Размер не выбран",
                    "Доступный размер не выбран или товар закончился на складе.",
                    "Выберите размер из списка или вернитесь в каталог за другой моделью.");
                return;
            }

            if (!int.TryParse(QuantityText.Trim(), out int requestedQuantity) || requestedQuantity <= 0)
            {
                _dialogService.ShowWarning(
                    "Некорректное количество",
                    $"Значение «{QuantityText}» не может быть количеством пар.",
                    "Укажите целое положительное число (например, 1 или 2).");
                QuantityText = "1";
                return;
            }

            int remainingAllowed = RemainingAvailableForSelectedSize;
            if (remainingAllowed <= 0)
            {
                _dialogService.ShowWarning(
                    "Остаток исчерпан",
                    $"Все доступные пары размера {SelectedSize.SizeDisplay} ({SelectedSize.AvailableQuantity} шт.) уже в заказе.",
                    "Выберите другой размер или уменьшите количество в таблице заказа.");
                return;
            }

            if (requestedQuantity > remainingAllowed)
            {
                _dialogService.ShowWarning(
                    "Превышен доступный остаток",
                    $"Нельзя заказать {requestedQuantity} пар размера {SelectedSize.SizeDisplay}: доступно {remainingAllowed} шт.",
                    $"Укажите количество не больше {remainingAllowed}.");
                QuantityText = remainingAllowed.ToString();
                return;
            }

            CartOrderItem? existing = DraftOrderItems.FirstOrDefault(
                item => item.StockItemId == SelectedSize.StockItemId);

            if (existing != null)
            {
                existing.Quantity += requestedQuantity;
            }
            else
            {
                DraftOrderItems.Add(new CartOrderItem
                {
                    StockItemId = SelectedSize.StockItemId,
                    ProductId = Product.Id,
                    ProductName = Product.Name,
                    ManufacturerName = Product.ManufacturerName,
                    SizeValue = SelectedSize.SizeValue,
                    MaxAvailableQuantity = SelectedSize.AvailableQuantity,
                    UnitPrice = Product.FinalPrice,
                    Quantity = requestedQuantity
                });
            }

            QuantityText = "1";
            OnPropertyChanged(nameof(RemainingAvailableForSelectedSize));
            OnPropertyChanged(nameof(MaxQuantityHint));
            NotifyDraftTotalsChanged();
        }

        [RelayCommand]
        private void IncreaseDraftItemQuantity(CartOrderItem? item)
        {
            if (item == null)
            {
                return;
            }

            if (item.Quantity >= item.MaxAvailableQuantity)
            {
                _dialogService.ShowWarning(
                    "Достигнут предел остатка",
                    $"Для «{item.ProductName}» (размер {item.SizeDisplay}) доступно максимум {item.MaxAvailableQuantity} шт.",
                    "На складе больше нет пар этого размера.");
                return;
            }

            item.Quantity += 1;
            OnPropertyChanged(nameof(RemainingAvailableForSelectedSize));
            OnPropertyChanged(nameof(MaxQuantityHint));
            NotifyDraftTotalsChanged();
        }

        [RelayCommand]
        private void DecreaseDraftItemQuantity(CartOrderItem? item)
        {
            if (item == null)
            {
                return;
            }

            if (item.Quantity <= 1)
            {
                DraftOrderItems.Remove(item);
            }
            else
            {
                item.Quantity -= 1;
            }

            OnPropertyChanged(nameof(RemainingAvailableForSelectedSize));
            OnPropertyChanged(nameof(MaxQuantityHint));
            NotifyDraftTotalsChanged();
        }

        [RelayCommand]
        private void RemoveDraftItem(CartOrderItem? item)
        {
            if (item == null)
            {
                return;
            }

            DraftOrderItems.Remove(item);
            OnPropertyChanged(nameof(RemainingAvailableForSelectedSize));
            OnPropertyChanged(nameof(MaxQuantityHint));
            NotifyDraftTotalsChanged();
        }

        [RelayCommand]
        private async Task ConfirmOrderAsync()
        {
            if (DraftOrderItems.Count == 0)
            {
                _dialogService.ShowWarning(
                    "Заказ пуст",
                    "В заказе нет ни одной позиции.",
                    "Выберите размер, количество и нажмите «Добавить позицию в заказ».");
                return;
            }

            bool confirmed = _dialogService.ShowConfirmation(
                "Подтверждение заказа",
                $"Оформить заказ на клиента {OrderCustomerFullName} от {OrderDate:dd.MM.yyyy} на сумму {DraftOrderTotalFormatted}?",
                "После подтверждения количество доступной обуви на складе уменьшится.");

            if (!confirmed)
            {
                return;
            }

            IsLoading = true;
            try
            {
                int newOrderNumber = await _databaseService.CreateOrderAsync(
                    _orderCustomer.Id,
                    OrderDate,
                    DraftOrderItems.ToList());

                DraftOrderItems.Clear();
                NotifyDraftTotalsChanged();

                _dialogService.ShowInfo(
                    "Заказ оформлен",
                    $"Заказ №{newOrderNumber} от {OrderDate:dd.MM.yyyy} сохранён в базе данных.",
                    "Остатки товаров в каталоге обновлены.");

                await _onOrderConfirmed();
            }
            catch (Exception ex)
            {
                _dialogService.ShowError(
                    "Ошибка оформления заказа",
                    ex.Message,
                    "Проверьте доступные остатки и повторите попытку.");
                await LoadProductAsync();
            }
            finally
            {
                IsLoading = false;
            }
        }

        [RelayCommand]
        private void CancelOrder()
        {
            if (DraftOrderItems.Count > 0)
            {
                bool confirmCancel = _dialogService.ShowConfirmation(
                    "Отказ от заказа",
                    "Отказаться от оформления текущего заказа?",
                    "Добавленные позиции будут удалены без сохранения.");

                if (!confirmCancel)
                {
                    return;
                }
            }

            DraftOrderItems.Clear();
            NotifyDraftTotalsChanged();
            _onOrderCancelled();
        }

        [RelayCommand]
        private void GoBack()
        {
            _onGoBack();
        }

        private void NotifyDraftTotalsChanged()
        {
            OnPropertyChanged(nameof(DraftOrderTotal));
            OnPropertyChanged(nameof(DraftOrderTotalFormatted));
        }
    }
}
