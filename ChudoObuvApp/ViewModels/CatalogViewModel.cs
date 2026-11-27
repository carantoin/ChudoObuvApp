using System.Collections.ObjectModel;
using ChudoObuvApp.Models;
using ChudoObuvApp.Services;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace ChudoObuvApp.ViewModels
{
    public enum PriceSortOption
    {
        Default,
        PriceAscending,
        PriceDescending
    }

    public class SortOptionItem
    {
        public PriceSortOption Option { get; set; }

        public string DisplayName { get; set; } = string.Empty;

        public override string ToString() => DisplayName;
    }

    public partial class CatalogViewModel : ObservableObject
    {
        private readonly DatabaseService _databaseService;
        private readonly UserSessionService _sessionService;
        private readonly IDialogService _dialogService;
        private readonly Action<ProductCatalogItem, UserAccount?, DateTime?> _onOpenProduct;
        private readonly Action _onNavigateToLogin;
        private readonly Action? _onCancelPicker;

        private List<ProductCatalogItem> _allProducts = new List<ProductCatalogItem>();
        private bool _isInitializingFilters;

        [ObservableProperty]
        private ObservableCollection<ProductCatalogItem> _filteredProducts = new ObservableCollection<ProductCatalogItem>();

        [ObservableProperty]
        private ObservableCollection<CategoryItem> _categories = new ObservableCollection<CategoryItem>();

        [ObservableProperty]
        private CategoryItem? _selectedCategory;

        [ObservableProperty]
        private string _searchText = string.Empty;

        [ObservableProperty]
        private SortOptionItem? _selectedSortOption;

        [ObservableProperty]
        private bool _isLoading;

        [ObservableProperty]
        private int _totalModelsCount;

        [ObservableProperty]
        private int _visibleModelsCount;

        [ObservableProperty]
        private bool _isOrderPickerMode;

        [ObservableProperty]
        private UserAccount? _targetOrderCustomer;

        [ObservableProperty]
        private DateTime _targetOrderDate = DateTime.Today;

        public UserSessionService Session => _sessionService;

        public List<SortOptionItem> SortOptions { get; } = new List<SortOptionItem>
        {
            new SortOptionItem
            {
                Option = PriceSortOption.Default,
                DisplayName = "Без сортировки"
            },
            new SortOptionItem
            {
                Option = PriceSortOption.PriceAscending,
                DisplayName = "Цена: по возрастанию"
            },
            new SortOptionItem
            {
                Option = PriceSortOption.PriceDescending,
                DisplayName = "Цена: по убыванию"
            }
        };

        public bool ShowFilterBar => _sessionService.CanFilterAndOrder || IsOrderPickerMode;

        public string PickerBannerText =>
            IsOrderPickerMode && TargetOrderCustomer != null
                ? $"Выбор обуви для заказа клиента {TargetOrderCustomer.FullName} (дата: {TargetOrderDate:dd.MM.yyyy}). Нажмите на нужную карточку."
                : string.Empty;

        public CatalogViewModel(
            DatabaseService databaseService,
            UserSessionService sessionService,
            IDialogService dialogService,
            Action<ProductCatalogItem, UserAccount?, DateTime?> onOpenProduct,
            Action onNavigateToLogin,
            bool isOrderPickerMode = false,
            UserAccount? targetOrderCustomer = null,
            DateTime? targetOrderDate = null,
            Action? onCancelPicker = null)
        {
            _databaseService = databaseService;
            _sessionService = sessionService;
            _dialogService = dialogService;
            _onOpenProduct = onOpenProduct;
            _onNavigateToLogin = onNavigateToLogin;
            _isOrderPickerMode = isOrderPickerMode;
            _targetOrderCustomer = targetOrderCustomer;
            _targetOrderDate = targetOrderDate ?? DateTime.Today;
            _onCancelPicker = onCancelPicker;

            _selectedSortOption = SortOptions[0];
        }

        public void RefreshAccessState()
        {
            OnPropertyChanged(nameof(ShowFilterBar));
            if (!_sessionService.CanFilterAndOrder && !IsOrderPickerMode)
            {
                _isInitializingFilters = true;
                SearchText = string.Empty;
                if (Categories.Count > 0)
                {
                    SelectedCategory = Categories[0];
                }
                SelectedSortOption = SortOptions[0];
                _isInitializingFilters = false;
                ApplyFiltersAndSort();
            }
        }

        public async Task LoadDataAsync()
        {
            if (IsLoading)
            {
                return;
            }

            IsLoading = true;
            try
            {
                int previousCategoryId = SelectedCategory?.Id ?? 0;

                List<CategoryItem> dbCategories = await _databaseService.GetCategoriesAsync();
                List<ProductCatalogItem> products = await _databaseService.GetCatalogProductsAsync(DateTime.Today);

                _isInitializingFilters = true;

                Categories.Clear();
                Categories.Add(new CategoryItem
                {
                    Id = 0,
                    Name = "Все категории"
                });

                foreach (CategoryItem category in dbCategories)
                {
                    Categories.Add(category);
                }

                CategoryItem? restoredCategory = Categories.FirstOrDefault(c => c.Id == previousCategoryId);
                SelectedCategory = restoredCategory ?? Categories[0];

                if (SelectedSortOption == null)
                {
                    SelectedSortOption = SortOptions[0];
                }

                _allProducts = products;
                TotalModelsCount = _allProducts.Count;

                _isInitializingFilters = false;
                ApplyFiltersAndSort();
            }
            catch (Exception ex)
            {
                _isInitializingFilters = false;
                _dialogService.ShowError(
                    "Ошибка загрузки каталога",
                    $"Не удалось загрузить каталог товаров из базы данных: {ex.Message}",
                    "Проверьте настройки подключения в appsettings.json и состояние PostgreSQL.");
            }
            finally
            {
                IsLoading = false;
            }
        }

        partial void OnSelectedCategoryChanged(CategoryItem? value)
        {
            if (!_isInitializingFilters)
            {
                ApplyFiltersAndSort();
            }
        }

        partial void OnSearchTextChanged(string value)
        {
            if (!_isInitializingFilters)
            {
                ApplyFiltersAndSort();
            }
        }

        partial void OnSelectedSortOptionChanged(SortOptionItem? value)
        {
            if (!_isInitializingFilters)
            {
                ApplyFiltersAndSort();
            }
        }

        [RelayCommand]
        private void SelectProduct(ProductCatalogItem? product)
        {
            if (product == null)
            {
                return;
            }

            if (!_sessionService.IsAuthenticated)
            {
                bool goToLogin = _dialogService.ShowConfirmation(
                    "Требуется авторизация",
                    $"Для просмотра карточки и заказа «{product.Name}» необходимо войти в систему.",
                    "Нажмите «Да», чтобы открыть окно авторизации.");

                if (goToLogin)
                {
                    _onNavigateToLogin();
                }

                return;
            }

            if (IsOrderPickerMode)
            {
                _onOpenProduct(product, TargetOrderCustomer, TargetOrderDate);
                return;
            }

            _onOpenProduct(product, _sessionService.CurrentUser, DateTime.Today);
        }

        [RelayCommand]
        private void CancelPicker()
        {
            _onCancelPicker?.Invoke();
        }

        private void ApplyFiltersAndSort()
        {
            IEnumerable<ProductCatalogItem> query = _allProducts;

            if (SelectedCategory != null && SelectedCategory.Id > 0)
            {
                int selectedId = SelectedCategory.Id;
                query = query.Where(item => item.CategoryId == selectedId);
            }

            if (!string.IsNullOrWhiteSpace(SearchText))
            {
                string term = SearchText.Trim();
                query = query.Where(item =>
                    item.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                    || item.Description.Contains(term, StringComparison.OrdinalIgnoreCase));
            }

            PriceSortOption sortMode = SelectedSortOption?.Option ?? PriceSortOption.Default;
            if (sortMode == PriceSortOption.PriceAscending)
            {
                query = query.OrderBy(item => item.FinalPrice).ThenBy(item => item.Id);
            }
            else if (sortMode == PriceSortOption.PriceDescending)
            {
                query = query.OrderByDescending(item => item.FinalPrice).ThenBy(item => item.Id);
            }
            else
            {
                query = query.OrderBy(item => item.Id);
            }

            List<ProductCatalogItem> resultList = query.ToList();
            FilteredProducts = new ObservableCollection<ProductCatalogItem>(resultList);
            VisibleModelsCount = resultList.Count;
        }
    }
}
