using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows;
using System.Windows.Controls;

namespace SimpleRBAC
{
    public partial class MainWindow : Window
    {
        // --- КОНСТАНТЫ И МОДЕЛИ ДАННЫХ ---
        private const string USERS_FILE = "users.dat";
        private const string INVENTORY_FILE = "inventory.dat";
        private const string LOG_FILE = "transactions.log";

        // Классы данных (Data Models)
        public class User
        {
            public string Username { get; set; }
            public string PasswordHash { get; set; }
            public string Role { get; set; }
        }

        public class Product
        {
            public string Name { get; set; }
            public int Quantity { get; set; }
            public decimal Price { get; set; }

            public override string ToString() => $"{Name}|{Quantity}|{Price}";
        }

        // --- ДАННЫЕ И ПРАВА ---

        private ObservableCollection<Product> Products { get; set; } = new ObservableCollection<Product>();
        private Dictionary<string, User> Users { get; set; } = new Dictionary<string, User>();
        private User CurrentUser { get; set; } = null;

        private static readonly Dictionary<string, List<string>> RolePermissions = new Dictionary<string, List<string>>
        {
            {"admin", new List<string> {"create", "read", "update", "delete"}},
            {"user", new List<string> {"read", "update"}},
            {"guest", new List<string> {"read"}}
        };

        private static readonly Dictionary<string, List<string>> WarehouseRights = new Dictionary<string, List<string>>
        {
            {"admin", new List<string> {"add", "remove", "view", "report"}},
            {"user", new List<string> {"add", "view", "report"}},
            {"guest", new List<string> {"view"}}
        };

        // --- ИНИЦИАЛИЗАЦИЯ ---

        public MainWindow()
        {
            InitializeComponent();
            lstProducts.ItemsSource = Products;
            InitializeFiles();
            LoadData();
        }

        private void InitializeFiles()
        {
            if (!File.Exists(USERS_FILE))
            {
                CreateDefaultUsers();
                SaveUsers();
            }

            if (!File.Exists(INVENTORY_FILE))
            {
                CreateDefaultInventory();
                SaveInventory();
            }

            if (!File.Exists(LOG_FILE))
            {
                File.WriteAllText(LOG_FILE, "Журнал операций" + Environment.NewLine);
            }
        }

        private void LoadData()
        {
            LoadUsers();
            LoadProducts();
        }

        // --- ЛОГИКА ЗАГРУЗКИ И СОХРАНЕНИЯ ---

        private void CreateDefaultUsers()
        {
            Users["Lev"] = new User { Username = "Lev", PasswordHash = Hash("password123"), Role = "admin" };
            Users["Soelgm"] = new User { Username = "Soelgm", PasswordHash = Hash("qwerty"), Role = "user" };
            Users["Sasha"] = new User { Username = "Sasha", PasswordHash = Hash("guest"), Role = "guest" };
        }

        private void LoadUsers()
        {
            if (!File.Exists(USERS_FILE)) return;

            try
            {
                Users.Clear();
                string[] lines = File.ReadAllLines(USERS_FILE);
                foreach (string line in lines)
                {
                    string[] parts = line.Split('|');
                    if (parts.Length == 3)
                    {
                        Users[parts[0]] = new User
                        {
                            Username = parts[0],
                            PasswordHash = parts[1],
                            Role = parts[2]
                        };
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке пользователей: {ex.Message}. Будут созданы пользователи по умолчанию.");
                CreateDefaultUsers();
            }
        }

        private void SaveUsers()
        {
            List<string> lines = new List<string>();
            foreach (var user in Users.Values)
            {
                lines.Add($"{user.Username}|{user.PasswordHash}|{user.Role}");
            }
            File.WriteAllLines(USERS_FILE, lines);
        }

        private void CreateDefaultInventory()
        {
            Products.Add(new Product { Name = "Ноутбук", Quantity = 10, Price = 50000 });
            Products.Add(new Product { Name = "Мышь", Quantity = 50, Price = 1000 });
            Products.Add(new Product { Name = "Клавиатура", Quantity = 30, Price = 2000 });
        }

        private void LoadProducts()
        {
            if (!File.Exists(INVENTORY_FILE)) return;

            try
            {
                Products.Clear();
                string[] lines = File.ReadAllLines(INVENTORY_FILE);
                foreach (string line in lines)
                {
                    string[] parts = line.Split('|');
                    if (parts.Length == 3 &&
                        int.TryParse(parts[1], out int quantity) &&
                        decimal.TryParse(parts[2], out decimal price))
                    {
                        Products.Add(new Product
                        {
                            Name = parts[0],
                            Quantity = quantity,
                            Price = price
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при загрузке товаров: {ex.Message}. Будет создан склад по умолчанию.");
                Products.Clear();
                CreateDefaultInventory();
            }
        }

        private void SaveInventory()
        {
            List<string> lines = new List<string>();
            foreach (var product in Products)
            {
                lines.Add(product.ToString());
            }
            File.WriteAllLines(INVENTORY_FILE, lines);
        }

        // --- УТИЛИТЫ И АВТОРИЗАЦИЯ ---

        private bool HasPermission(string right)
        {
            return CurrentUser != null &&
                   WarehouseRights.ContainsKey(CurrentUser.Role) &&
                   WarehouseRights[CurrentUser.Role].Contains(right);
        }

        private string Hash(string input)
        {
            using (MD5 md5 = MD5.Create())
            {
                byte[] bytes = Encoding.UTF8.GetBytes(input);
                byte[] hash = md5.ComputeHash(bytes);

                StringBuilder sb = new StringBuilder();
                foreach (byte b in hash)
                {
                    sb.Append(b.ToString("x2"));
                }
                return sb.ToString();
            }
        }

        private void Log(string action)
        {
            string logEntry = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} - {CurrentUser?.Username ?? "N/A"} - {action}";
            File.AppendAllText(LOG_FILE, logEntry + Environment.NewLine);
        }

        // --- ОБРАБОТЧИКИ СОБЫТИЙ WPF ---

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            string username = txtUsername.Text;
            string password = txtPassword.Password;

            if (Users.TryGetValue(username, out User user) &&
                user.PasswordHash.Equals(Hash(password), StringComparison.OrdinalIgnoreCase))
            {
                CurrentUser = user;
                ShowUserInfo();
                tabInfo.IsEnabled = true;
                tabWarehouse.IsEnabled = true;
                Log("Вход в систему");
                MessageBox.Show($"Добро пожаловать, {CurrentUser.Username} ({CurrentUser.Role})!");
            }
            else
            {
                MessageBox.Show("Ошибка входа: неверный логин или пароль.");
            }
        }

        private void ShowUserInfo()
        {
            txtUserInfo.Text = $"Пользователь: {CurrentUser.Username}\nРоль: {CurrentUser.Role}";

            lstPermissions.Items.Clear();
            string[] actions = { "create", "read", "update", "delete" };
            if (RolePermissions.ContainsKey(CurrentUser.Role))
            {
                foreach (string action in actions)
                {
                    bool hasAccess = RolePermissions[CurrentUser.Role].Contains(action);
                    lstPermissions.Items.Add(new { Action = action, Access = hasAccess ? "Да" : "Нет" });
                }
            }
            UpdateButtons();
        }

        private void UpdateButtons()
        {
            btnAdd.IsEnabled = HasPermission("add");
            btnRemove.IsEnabled = HasPermission("remove");
            btnView.IsEnabled = HasPermission("view");
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            Log("Выход из системы");
            CurrentUser = null;
            tabInfo.IsEnabled = false;
            tabWarehouse.IsEnabled = false;
            txtUsername.Clear();
            txtPassword.Clear();
            MessageBox.Show("Вы вышли из системы.");
        }

        private void BtnAdd_Click(object sender, RoutedEventArgs e)
        {
            if (HasPermission("add"))
            {
                AddProductWindow addWindow = new AddProductWindow();

                if (addWindow.ShowDialog() == true && addWindow.NewProduct != null)
                {
                    Product newProduct = addWindow.NewProduct;

                    Products.Add(newProduct);
                    SaveInventory();

                    Log($"Добавление товара: {newProduct.Name}, Количество: {newProduct.Quantity}, Цена: {newProduct.Price}");
                    MessageBox.Show($"Товар '{newProduct.Name}' успешно добавлен.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                }
            }
            else
            {
                MessageBox.Show($"Доступ запрещен. У вас нет прав 'add' (роль: {CurrentUser?.Role}).");
            }
        }

        private void BtnRemove_Click(object sender, RoutedEventArgs e)
        {
            if (HasPermission("remove"))
            {
                if (lstProducts.SelectedItem is Product selectedProduct)
                {
                    Products.Remove(selectedProduct);
                    SaveInventory();
                    Log($"Удаление товара: {selectedProduct.Name}");
                    MessageBox.Show($"Товар '{selectedProduct.Name}' удален");
                }
                else if (Products.Count > 0)
                {
                    Product removedProduct = Products[Products.Count - 1];
                    Products.RemoveAt(Products.Count - 1);
                    SaveInventory();
                    Log($"Удаление товара: {removedProduct.Name}");
                    MessageBox.Show($"Товар '{removedProduct.Name}' удален");
                }
                else
                {
                    MessageBox.Show("Склад пуст, удалять нечего.");
                }
            }
            else
            {
                MessageBox.Show($"Доступ запрещен. У вас нет прав 'remove' (роль: {CurrentUser?.Role}).");
            }
        }

        private void BtnView_Click(object sender, RoutedEventArgs e)
        {
            if (HasPermission("view"))
            {
                Log("Просмотр товаров");
                MessageBox.Show($"Всего товаров на складе: {Products.Count}");
            }
            else
            {
                MessageBox.Show($"Доступ запрещен. У вас нет прав 'view' (роль: {CurrentUser?.Role}).");
            }
        }
    }
}
