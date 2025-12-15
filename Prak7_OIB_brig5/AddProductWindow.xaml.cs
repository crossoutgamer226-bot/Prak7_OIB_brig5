using System;
using System.Windows;

namespace SimpleRBAC
{
    public partial class AddProductWindow : Window
    {
        // Свойство для возврата нового товара
        // Важно: Класс Product определен внутри MainWindow, поэтому обращаемся к нему как MainWindow.Product
        public MainWindow.Product NewProduct { get; private set; }

        public AddProductWindow()
        {
            InitializeComponent();
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            string name = txtName.Text.Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                MessageBox.Show("Название товара не может быть пустым.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Проверка и парсинг количества
            if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Количество должно быть положительным целым числом.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Проверка и парсинг цены
            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Цена должна быть числом и не может быть отрицательной.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            // Создаем новый товар и сохраняем его в свойство
            NewProduct = new MainWindow.Product
            {
                Name = name,
                Quantity = quantity,
                Price = price
            };

            // Устанавливаем DialogResult = true, чтобы указать, что данные готовы
            DialogResult = true;
            this.Close();
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            // Устанавливаем DialogResult = false, чтобы отменить операцию
            DialogResult = false;
            this.Close();
        }
    }
}