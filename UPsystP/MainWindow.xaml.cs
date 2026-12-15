using System;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Data.Entity;
using System.Windows.Media;
using WSUniversalLib;

namespace UPsystP
{
    public partial class MainWindow : Window
    {
        private BootshopDBEntities db;
        private ObservableCollection<ProductCardModel> productsList;
        private ProductCardModel selectedCard;
        private Border selectedBorder;

        public MainWindow()
        {
            InitializeComponent();

            try
            {
                db = new BootshopDBEntities();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    "Не удалось подключиться к базе данных.\n\n" +
                    "Ошибка: " + ex.Message + "\n\n" +
                    "Проверьте:\n" +
                    "1. База данных BootshopDB создана и доступна.\n" +
                    "2. Строка подключения в App.config корректна.\n" +
                    "3. EDMX-модель соответствует структуре БД.",
                    "Ошибка инициализации",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                this.Close();
                return;
            }

            SetupUIByRole();
            SetActiveTab(btnTabProducts);
            LoadSuppliersFilter();
            LoadProducts();
        }

        private void SetupUIByRole()
        {
            if (SessionManager.CurrentUser == null && !SessionManager.IsGuest)
            {
                txtUserRole.Text = "Роль: Гость";
                txtUserFullName.Text = "Гость";
                return;
            }

            txtUserRole.Text = "Роль: " + SessionManager.RoleName;
            txtUserFullName.Text = SessionManager.FullName;

            if (SessionManager.IsAdmin || SessionManager.IsManager)
            {
                btnTabOrders.Visibility = Visibility.Visible;
                pnlFilter.Visibility = Visibility.Visible;
                btnCalcPurchase.Visibility = Visibility.Visible;
            }

            if (SessionManager.IsAdmin)
            {
                btnAddProduct.Visibility = Visibility.Visible;
                btnDeleteProduct.Visibility = Visibility.Visible;
            }

        }

        private void SetActiveTab(Button activeTab)
        {
            if (btnTabProducts != null)
            {
                btnTabProducts.Background = Brushes.Transparent;
            }
            if (btnTabOrders != null)
            {
                btnTabOrders.Background = Brushes.Transparent;
            }
            if (activeTab != null)
            {
                activeTab.Background = (Brush)FindResource("AccentColor");
            }
        }

        private void LoadSuppliersFilter()
        {
            if (db == null)
            {
                return;
            }

            try
            {
                var suppliers = db.Products
                    .Select(p => p.supplier)
                    .Distinct()
                    .Where(s => !string.IsNullOrEmpty(s))
                    .ToList();

                cmbSupplierFilter.Items.Clear();
                cmbSupplierFilter.Items.Add("Все поставщики");
                foreach (var sup in suppliers)
                {
                    cmbSupplierFilter.Items.Add(sup);
                }
                cmbSupplierFilter.SelectedIndex = 0;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки поставщиков: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void LoadProducts(string search = "", string supplier = "Все поставщики", string sort = "default")
        {
            if (db == null)
            {
                return;
            }

            try
            {
                var query = db.Products.Include(p => p.Medium).AsQueryable();

                if (!string.IsNullOrEmpty(search))
                {
                    search = search.ToLower();
                    query = query.Where(p =>
                        (p.name != null && p.name.ToLower().Contains(search)) ||
                        (p.article != null && p.article.ToLower().Contains(search)) ||
                        (p.category != null && p.category.ToLower().Contains(search)) ||
                        (p.manufacturer != null && p.manufacturer.ToLower().Contains(search)) ||
                        (p.supplier != null && p.supplier.ToLower().Contains(search)) ||
                        (p.description != null && p.description.ToLower().Contains(search)));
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

                var cards = query.ToList().Select(p => new ProductCardModel(p)).ToList();
                productsList = new ObservableCollection<ProductCardModel>(cards);
                icProducts.ItemsSource = productsList;
                ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки товаров: " + ex.Message, "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void ClearSelection()
        {
            selectedCard = null;
            selectedBorder = null;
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
            if (db == null)
            {
                return;
            }

            string search = txtSearch != null ? txtSearch.Text : "";
            string supplier = cmbSupplierFilter != null && cmbSupplierFilter.SelectedItem != null
                ? cmbSupplierFilter.SelectedItem.ToString()
                : "Все поставщики";
            string sort = cmbSort != null && cmbSort.SelectedItem != null
                ? ((ComboBoxItem)cmbSort.SelectedItem).Tag.ToString()
                : "default";

            LoadProducts(search, supplier, sort);
        }

        private void Card_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (!(sender is Border border) || !(border.DataContext is ProductCardModel card))
            {
                return;
            }

            if (selectedBorder != null)
            {
                selectedBorder.BorderBrush = Brushes.Gray;
                selectedBorder.BorderThickness = new Thickness(1);
            }

            selectedBorder = border;
            selectedBorder.BorderBrush = (Brush)FindResource("AccentColor");
            selectedBorder.BorderThickness = new Thickness(3);
            selectedCard = card;

            if (e.ClickCount == 2 && SessionManager.IsAdmin)
            {
                OpenProductEditor(card.Source);
            }
        }

        private void OpenProductEditor(Product product)
        {
            if (SessionManager.IsProductWindowOpen)
            {
                MessageBox.Show("Окно редактирования уже открыто.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SessionManager.IsProductWindowOpen = true;
            AddEditProductWindow editWindow = new AddEditProductWindow(product);
            bool? result = editWindow.ShowDialog();

            if (result == true)
            {
                ApplyFiltersAndSort();
            }
        }

        private void BtnShowProducts_Click(object sender, RoutedEventArgs e)
        {
            SetActiveTab(btnTabProducts);
            if (txtSearch != null) txtSearch.Text = "";
            if (cmbSupplierFilter != null) cmbSupplierFilter.SelectedIndex = 0;
            if (cmbSort != null) cmbSort.SelectedIndex = 0;
            LoadProducts();
        }

        private void BtnShowOrders_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsAdmin && !SessionManager.IsManager)
            {
                MessageBox.Show("Просмотр заказов доступен только Администратору и Менеджеру.", "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            SetActiveTab(btnTabOrders);
            OrdersWindow ordersWindow = new OrdersWindow();
            ordersWindow.ShowDialog();
            SetActiveTab(btnTabProducts);
        }

        private void BtnAddProduct_Click(object sender, RoutedEventArgs e)
        {
            if (SessionManager.IsProductWindowOpen)
            {
                MessageBox.Show("Окно добавления/редактирования товара уже открыто. Закройте его, чтобы открыть новое.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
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

        private void BtnDeleteProduct_Click(object sender, RoutedEventArgs e)
        {
            if (db == null)
            {
                MessageBox.Show("База данных недоступна.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            if (selectedCard == null)
            {
                MessageBox.Show("Выберите карточку товара для удаления.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Product selectedProduct = selectedCard.Source;

            if (selectedProduct.Order_Item != null && selectedProduct.Order_Item.Any())
            {
                MessageBox.Show("Невозможно удалить товар, так как он присутствует в одном или нескольких заказах.", "Ошибка удаления", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult confirmResult = MessageBox.Show(
                "Вы уверены, что хотите безвозвратно удалить товар '" + selectedProduct.name + "'?",
                "Подтверждение удаления",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (confirmResult != MessageBoxResult.Yes)
            {
                return;
            }

            try
            {
                if (selectedProduct.Medium != null && !string.IsNullOrEmpty(selectedProduct.Medium.file_name) && File.Exists(selectedProduct.Medium.file_name))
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
                MessageBox.Show("Ошибка при удалении: " + ex.Message, "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnLogout_Click(object sender, RoutedEventArgs e)
        {
            if (db != null)
            {
                db.Dispose();
                db = null;
            }

            SessionManager.Logout();
            LoginWindow login = new LoginWindow();
            login.Show();
            this.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            if (db != null)
            {
                db.Dispose();
                db = null;
            }
            base.OnClosed(e);
        }
        private void BtnCalcPurchase_Click(object sender, RoutedEventArgs e)
        {
            if (selectedCard == null)
            {
                MessageBox.Show("Выберите карточку товара для расчёта закупки.", "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Product product = selectedCard.Source;

            // Маппинг строковых значений из БД в числовые ID по ТЗ
            int categoryId = MapCategoryToId(product.category);
            int supplierId = MapSupplierToId(product.supplier);

            if (categoryId == -1 || supplierId == -1)
            {
                MessageBox.Show("Категория или поставщик товара не соответствуют справочнику расчёта.", "Ошибка расчёта", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            // Спрашиваем количество через простой диалог
            string input = Microsoft.VisualBasic.Interaction.InputBox("Введите количество товара для заказа:", "Расчёт закупки", "10");
            int count;
            if (!int.TryParse(input, out count) || count <= 0)
            {
                MessageBox.Show("Некорректное количество.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            Calculation calc = new Calculation();
            int qty = calc.GetQuantityForOrder(categoryId, supplierId, count, (float)product.price, (float)(product.discount ?? 0));

            if (qty == -1)
            {
                MessageBox.Show("Некорректные данные для расчёта закупки.", "Ошибка расчёта", MessageBoxButton.OK, MessageBoxImage.Error);
                return;
            }

            MessageBox.Show(
                "Товар: " + product.name + " (" + product.article + ")\n" +
                "Категория: " + product.category + " (ID " + categoryId + ")\n" +
                "Поставщик: " + product.supplier + " (ID " + supplierId + ")\n" +
                "Количество: " + count + " шт.\n" +
                "Цена: " + product.price + " руб., скидка: " + (product.discount ?? 0) + "%\n\n" +
                "Необходимо закупить: " + qty + " условных единиц",
                "Расчёт закупочного объёма",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }

        private int MapCategoryToId(string category)
        {
            if (string.IsNullOrEmpty(category)) return -1;
            if (category.Contains("Женская")) return 1;
            if (category.Contains("Мужская")) return 2;
            return 3;
        }

        private int MapSupplierToId(string supplier)
        {
            if (string.IsNullOrEmpty(supplier)) return -1;
            if (supplier == "Kari") return 1;
            if (supplier == "Обувь для вас") return 2;
            return -1;
        }
    }

}