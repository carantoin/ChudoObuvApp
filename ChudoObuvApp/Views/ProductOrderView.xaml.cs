using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace ChudoObuvApp.Views
{
    public partial class ProductOrderView : UserControl
    {
        public ProductOrderView()
        {
            InitializeComponent();
        }

        private void OnQuantityPreviewTextInput(object sender, TextCompositionEventArgs e)
        {
            if (string.IsNullOrEmpty(e.Text) || e.Text.Any(ch => !char.IsDigit(ch)))
            {
                e.Handled = true;
                MessageDialogWindow dialog = new MessageDialogWindow(
                    Services.DialogSeverity.Warning,
                    "Некорректный ввод",
                    "В поле количества допускаются только цифры.",
                    "Введите целое положительное число в пределах остатка.",
                    isConfirmation: false);
                dialog.Owner = Window.GetWindow(this);
                dialog.ShowDialog();
            }
        }

        private void OnQuantityPasting(object sender, DataObjectPastingEventArgs e)
        {
            if (!e.DataObject.GetDataPresent(typeof(string)))
            {
                e.CancelCommand();
                return;
            }

            string pastedText = (string)e.DataObject.GetData(typeof(string));
            if (string.IsNullOrWhiteSpace(pastedText) || pastedText.Trim().Any(ch => !char.IsDigit(ch)))
            {
                e.CancelCommand();
                MessageDialogWindow dialog = new MessageDialogWindow(
                    Services.DialogSeverity.Warning,
                    "Некорректная вставка",
                    "Вставляемое значение должно содержать только цифры.",
                    "Введите количество пар целым положительным числом.",
                    isConfirmation: false);
                dialog.Owner = Window.GetWindow(this);
                dialog.ShowDialog();
            }
        }
    }
}
