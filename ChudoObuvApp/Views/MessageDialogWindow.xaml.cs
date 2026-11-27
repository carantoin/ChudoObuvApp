using System.Windows;
using System.Windows.Media;
using ChudoObuvApp.Services;

namespace ChudoObuvApp.Views
{
    public partial class MessageDialogWindow : Window
    {
        public MessageDialogWindow(
            DialogSeverity severity,
            string title,
            string message,
            string? actionHint,
            bool isConfirmation)
        {
            InitializeComponent();

            Title = $"Чудо Обувь — {title}";
            HeaderTitleText.Text = title;
            MessageBodyText.Text = message;

            if (string.IsNullOrWhiteSpace(actionHint))
            {
                ActionHintContainer.Visibility = Visibility.Collapsed;
            }
            else
            {
                ActionHintContainer.Visibility = Visibility.Visible;
                ActionHintText.Text = actionHint;
            }

            ConfigureSeverityVisual(severity);

            if (isConfirmation)
            {
                OkButton.Visibility = Visibility.Collapsed;
                YesButton.Visibility = Visibility.Visible;
                NoButton.Visibility = Visibility.Visible;
            }
            else
            {
                OkButton.Visibility = Visibility.Visible;
                YesButton.Visibility = Visibility.Collapsed;
                NoButton.Visibility = Visibility.Collapsed;
            }
        }

        private void ConfigureSeverityVisual(DialogSeverity severity)
        {
            if (severity == DialogSeverity.Error)
            {
                IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#D9534F"));
                IconSymbolText.Text = "!";
            }
            else if (severity == DialogSeverity.Warning)
            {
                IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E69B00"));
                IconSymbolText.Text = "!";
            }
            else if (severity == DialogSeverity.Question)
            {
                IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#70B2AF"));
                IconSymbolText.Text = "?";
            }
            else
            {
                IconBadge.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#70B2AF"));
                IconSymbolText.Text = "i";
            }
        }

        private void OnConfirmClick(object sender, RoutedEventArgs e)
        {
            DialogResult = true;
            Close();
        }

        private void OnCancelClick(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}
