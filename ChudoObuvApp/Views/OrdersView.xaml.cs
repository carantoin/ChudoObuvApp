using System.Windows;
using System.Windows.Controls;
using ChudoObuvApp.ViewModels;

namespace ChudoObuvApp.Views
{
    public partial class OrdersView : UserControl
    {
        public OrdersView()
        {
            InitializeComponent();
            DataContextChanged += OnDataContextChanged;
            Loaded += OnViewLoaded;
        }

        private void OnViewLoaded(object sender, RoutedEventArgs e)
        {
            UpdateAdminColumnVisibility();
        }

        private void OnDataContextChanged(object sender, DependencyPropertyChangedEventArgs e)
        {
            UpdateAdminColumnVisibility();
        }

        private void UpdateAdminColumnVisibility()
        {
            // DataGridColumn не входит в визуальное дерево, поэтому видимость обновляем напрямую при смене роли
            if (DataContext is OrdersViewModel vm)
            {
                DeleteItemColumn.Visibility = vm.CanEditOrderDetails
                    ? Visibility.Visible
                    : Visibility.Collapsed;
            }
        }
    }
}
