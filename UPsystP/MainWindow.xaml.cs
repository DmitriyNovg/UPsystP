using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.IO;

namespace UPsystP
{
    public partial class MainWindow : Window
    {
        private BootshopDBEntities db;
        private ObservableCollection<Product> productsList;

        public MainWindow()
        {
            InitializeComponent();
            db = new BootshopDBEntities();

            SetupUIByRole();
            LoadSuppliersFilter();
            LoadProducts();
        }

        private void SetupUIByRole()
        {
            txtUserRole.Text = $"Роль: {SessionManager.RoleName}";

            if (SessionManager.IsAdmin || SessionManager.IsManager)
            {
                btnOrders.Visibility = Visibility.Visible;
                pnlFilter.Visibility = Visibility.Visible;
            }

            if (SessionManager.IsAdmin)
            {
                btnAddProduct.Visibility = Visibility.Visible;
                btnDeleteProduct.Visibility = Visibility.Visible;
            }
        }

        private void LoadSuppliersFilter()
        {
            var suppliers = db.Products.Select(p => p.supplier).Distinct().Where(s => !string.IsNullOrEmpty(s)).ToList();
            cmbSupplierFilter.Items.Clear();
            cmbSupplierFilter.Items.Add("Все поставщики");
            foreach (var sup in suppliers)
            {
                cmbSupplierFilter.Items.Add(sup);
            }
            cmbSupplierFilter.SelectedIndex = 0;
        }

        private void LoadProducts(string search = "", string supplier = "Все поставщики", string sort = "default")
        {
            var query = db.Products.AsQueryable();

            // 1. Поиск по всем текстовым полям одновременно
            if (!string.IsNullOrEmpty(search))
            {
                search = search.ToLower();
                query = query.Where(p =>
                    (p.name != null && p.name.ToLower().Contains(search)) ||
                    (p.article != null && p.article.ToLower().Contains(search)) ||
                    (p.category != null && p.category.ToLower().Contains(search)) ||
                    (p.manufacturer != null && p.manufacturer.ToLower().Contains(search)) ||
                    (p.supplier != null && p.supplier.ToLower().Contains(search)) ||
                    (p.description != null && p.description.ToLower().Contains(search))
                );
            }

            if (supplier != "Все поставщики")
            {
                query = query.Where(p => p.supplier == supplier);
            }

            switch (sort)
            {
                case "price_asc": query = query.OrderBy(p => p.price); break;
                case "price_desc": query = query.OrderByDescending(p => p.price); break;
                case "qty_asc": query = query.OrderBy(p => p.Product_Stock.Sum(s => s.quantity)); break;
                case "qty_desc": query = query.OrderByDescending(p => p.Product_Stock.Sum(s => s.quantity)); break;
                case "discount_desc": query = query.OrderByDescending(p => p.discount); break;
                default: query = query.OrderBy(p => p.article); break;
            }

            productsList = new ObservableCollection<Product>(query.ToList());
            dgProducts.ItemsSource = productsList;
        }

        private void TxtSearch_TextChanged(object sender, TextChangedEventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void CmbSupplierFilter_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void CmbSort_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            ApplyFiltersAndSort();
        }

        private void ApplyFiltersAndSort()
        {
            string search = txtSearch.Text;
            string supplier = cmbSupplierFilter.SelectedItem?.ToString() ?? "Все поставщики";
            string sort = cmbSort.SelectedItem != null ? ((ComboBoxItem)cmbSort.SelectedItem).Tag.ToString() : "default";

            LoadProducts(search, supplier, sort);
        }

        private void BtnShowProducts_Click(object sender, RoutedEventArgs e)
        {
            txtSearch.Text = "";
            cmbSupplierFilter.SelectedIndex = 0;
            cmbSort.SelectedIndex = 0;
            LoadProducts();
        }

        private void BtnShowOrders_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsAdmin && !SessionManager.IsManager)
            {
                MessageBox.Show("Просмотр заказов доступен только Администратору и Менеджеру.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            OrdersWindow ordersWindow = new OrdersWindow();
            ordersWindow.ShowDialog();
        }

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (SessionManager.IsProductWindowOpen)
            {
                MessageBox.Show("Окно добавления/редактирования товара уже открыто. Закройте его, чтобы открыть новое.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SessionManager.IsProductWindowOpen = true;
            AddEditProductWindow addWindow = new AddEditProductWindow();

            bool? result = addWindow.ShowDialog();

            if (result == true)
            {
                LoadSuppliersFilter();
                ApplyFiltersAndSort();
            }
        }

        private void DgProducts_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!SessionManager.IsAdmin)
            {
                MessageBox.Show("Редактировать товары может только Администратор.", "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (SessionManager.IsProductWindowOpen)
            {
                MessageBox.Show("Окно редактирования уже открыто.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dgProducts.SelectedItem is Product selectedProduct)
            {
                SessionManager.IsProductWindowOpen = true;
                AddEditProductWindow editWindow = new AddEditProductWindow(selectedProduct);
                bool? result = editWindow.ShowDialog();

                if (result == true)
                {
                    ApplyFiltersAndSort();
                }
            }
        }

        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (dgProducts.SelectedItem is Product selectedProduct)
            {
                if (selectedProduct.Order_Item != null && selectedProduct.Order_Item.Any())
                {
                    MessageBox.Show("Невозможно удалить товар, так как он присутствует в одном или нескольких заказах.",
                        "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var confirmResult = MessageBox.Show($"Вы уверены, что хотите безвозвратно удалить товар '{selectedProduct.name}'?",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirmResult == MessageBoxResult.Yes)
                {
                    try
                    {
                        if (selectedProduct.Medium != null &&
                            !string.IsNullOrEmpty(selectedProduct.Medium.file_name) &&
                            File.Exists(selectedProduct.Medium.file_name))
                        {
                            File.Delete(selectedProduct.Medium.file_name);
                        }

                        db.Products.Remove(selectedProduct);
                        db.SaveChanges();

                        MessageBox.Show("Товар успешно удален.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        ApplyFiltersAndSort();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при удалении: {ex.Message}", "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите товар в таблице для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            SessionManager.Logout();
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }
    }
}