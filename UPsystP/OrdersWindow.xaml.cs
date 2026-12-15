using System;
using System.Collections.ObjectModel;
using System.Data.Entity;
using System.Linq;
using System.Windows;
using System.Windows.Input;

namespace UPsystP
{
    public partial class OrdersWindow : Window
    {
        private BootshopDBEntities db;
        private ObservableCollection<Order> ordersList;

        public OrdersWindow()
        {
            InitializeComponent();
            db = new BootshopDBEntities();

            // Настраиваем видимость кнопок в зависимости от роли
            if (SessionManager.IsAdmin)
            {
                btnAddOrder.Visibility = Visibility.Visible;
                btnDeleteOrder.Visibility = Visibility.Visible;
            }
            else if (!SessionManager.IsManager && !SessionManager.IsAdmin)
            {
                MessageBox.Show("Просмотр заказов доступен только Администратору и Менеджеру.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                this.Close();
                return;
            }

            LoadOrders();
        }

        private void LoadOrders()
        {
            // Загружаем заказы с связанными данными (пункт выдачи и позиции)
            var query = db.Orders
                .Include(o => o.Pickup_Point)
                .Include(o => o.Order_Item)
                .OrderByDescending(o => o.order_date);

            ordersList = new ObservableCollection<Order>(query.ToList());
            dgOrders.ItemsSource = ordersList;
        }

        private void BtnAddOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsAdmin)
            {
                MessageBox.Show("Добавлять заказы может только Администратор.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            AddEditOrderWindow addWindow = new AddEditOrderWindow();
            if (addWindow.ShowDialog() == true)
            {
                LoadOrders();
            }
        }

        private void DgOrders_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            if (!SessionManager.IsAdmin)
            {
                MessageBox.Show("Редактировать заказы может только Администратор.",
                    "Доступ запрещен", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dgOrders.SelectedItem is Order selectedOrder)
            {
                AddEditOrderWindow editWindow = new AddEditOrderWindow(selectedOrder);
                if (editWindow.ShowDialog() == true)
                {
                    LoadOrders();
                }
            }
        }

        private void BtnDeleteOrder_Click(object sender, RoutedEventArgs e)
        {
            if (!SessionManager.IsAdmin) return;

            if (dgOrders.SelectedItem is Order selectedOrder)
            {
                var confirmResult = MessageBox.Show(
                    $"Вы уверены, что хотите удалить заказ №{selectedOrder.id}?\nЭто действие нельзя отменить.",
                    "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Question);

                if (confirmResult == MessageBoxResult.Yes)
                {
                    try
                    {
                        // Сначала удаляем позиции заказа (Order_Item), иначе будет ошибка внешнего ключа
                        foreach (var item in selectedOrder.Order_Item.ToList())
                        {
                            db.Order_Item.Remove(item);
                        }

                        db.Orders.Remove(selectedOrder);
                        db.SaveChanges();

                        MessageBox.Show("Заказ успешно удален.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
                        LoadOrders();
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show($"Ошибка при удалении: {ex.Message}",
                            "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
                    }
                }
            }
            else
            {
                MessageBox.Show("Выберите заказ в таблице для удаления.",
                    "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
        }

        private void BtnBack_Click(object sender, RoutedEventArgs e)
        {
            this.Close();
        }
    }
}