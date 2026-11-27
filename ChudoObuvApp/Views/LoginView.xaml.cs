using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChudoObuvApp.Views
{
    public partial class LoginView : UserControl
    {
        public LoginView()
        {
            InitializeComponent();
            Loaded += OnViewLoaded;
        }

        private void OnViewLoaded(object sender, RoutedEventArgs e)
        {
            LoginTextBox.Focus();
        }

        private void OnLoginPreviewKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space)
            {
                e.Handled = true;
                SpaceWarningText.Visibility = Visibility.Visible;
                return;
            }

            SpaceWarningText.Visibility = Visibility.Collapsed;
        }
    }
}
