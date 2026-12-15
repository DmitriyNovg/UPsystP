using System;
using System.Data.Entity;
using System.Linq;
using System.Windows;

namespace UPsystP
{
    public partial class AddEditOrderWindow : Window
    {
        private BootshopDBEntities db;
        private Order _editingOrder;

        // Вспомогательный класс для отображения адреса в ComboBox
        public class PickupPointDisplay
        {
            public int Id { get; set; }
            public string FullAddress { get; set; }
        }

        public AddEditOrderWindow()
        {
            InitializeComponent();
            db = new BootshopDBEntities();
            txtWindowTitle.Text = "Добавление нового заказа";

            // По умолчанию ставим текущую дату
            dpOrderDate.SelectedDate = DateTime.Now;
            dpDeliveryDate.SelectedDate = DateTime.Now.AddDays(7); // Примерно через неделю

            // Генерируем случайный код получения
            txtPickupCode.Text = new Random().Next(1000, 9999).ToString();

            LoadPickupPoints();
        }

        public AddEditOrderWindow(Order orderToEdit)
        {
            InitializeComponent();
            db = new BootshopDBEntities();
            _editingOrder = orderToEdit;
            txtWindowTitle.Text = "Редактирование заказа";

            pnlId.Visibility = Visibility.Visible;
            txtId.Text = _editingOrder.id.ToString();

            LoadPickupPoints();
            FillFields();
        }

        // Загрузка списка пунктов выдачи в ComboBox
        private void LoadPickupPoints()
        {
            var points = db.Pickup_Point.ToList().Select(p => new PickupPointDisplay
            {
                Id = p.id,
                FullAddress = $"г. {p.city}, ул. {p.street}, д. {p.building}"
            }).ToList();

            cmbPickupPoint.ItemsSource = points;
            cmbPickupPoint.SelectedValuePath = "Id";
            cmbPickupPoint.DisplayMemberPath = "FullAddress";
        }

        private void FillFields()
        {
            // Артикул берем из первой позиции заказа (Order_Item)
            var firstItem = _editingOrder.Order_Item.FirstOrDefault();
            txtArticle.Text = firstItem?.article ?? "";

            cmbStatus.Text = _editingOrder.status;

            // Выбираем пункт выдачи в ComboBox
            cmbPickupPoint.SelectedValue = _editingOrder.pickup_point_id;

            dpOrderDate.SelectedDate = _editingOrder.order_date;
            dpDeliveryDate.SelectedDate = _editingOrder.delivery_date;

            txtPickupCode.Text = _editingOrder.pickup_code.ToString();
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            // 1. Валидация обязательных полей
            if (string.IsNullOrWhiteSpace(txtArticle.Text))
            {
                MessageBox.Show("Поле 'Артикул товара' обязательно для заполнения.\nВведите артикул из каталога товаров.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (string.IsNullOrWhiteSpace(cmbStatus.Text))
            {
                MessageBox.Show("Выберите статус заказа из выпадающего списка.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (cmbPickupPoint.SelectedValue == null)
            {
                MessageBox.Show("Выберите пункт выдачи из списка.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dpOrderDate.SelectedDate == null || dpDeliveryDate.SelectedDate == null)
            {
                MessageBox.Show("Укажите дату заказа и дату выдачи.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (dpDeliveryDate.SelectedDate.Value < dpOrderDate.SelectedDate.Value)
            {
                MessageBox.Show("Дата выдачи не может быть раньше даты заказа.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (_editingOrder == null)
                {
                    // ДОБАВЛЕНИЕ НОВОГО ЗАКАЗА
                    Order newOrder = new Order
                    {
                        // client_id берем из текущего пользователя (если он авторизован)
                        client_id = SessionManager.CurrentUser?.id ?? 1,
                        pickup_point_id = (int)cmbPickupPoint.SelectedValue,
                        order_date = dpOrderDate.SelectedDate.Value,
                        delivery_date = dpDeliveryDate.SelectedDate.Value,
                        pickup_code = int.Parse(txtPickupCode.Text),
                        status = cmbStatus.Text
                    };

                    // Добавляем позицию заказа (товар)
                    newOrder.Order_Item.Add(new Order_Item
                    {
                        article = txtArticle.Text.Trim(),
                        quantity = 1 // По умолчанию 1 штука
                    });

                    db.Orders.Add(newOrder);
                }
                else
                {
                    // РЕДАКТИРОВАНИЕ СУЩЕСТВУЮЩЕГО ЗАКАЗА
                    _editingOrder.pickup_point_id = (int)cmbPickupPoint.SelectedValue;
                    _editingOrder.order_date = dpOrderDate.SelectedDate.Value;
                    _editingOrder.delivery_date = dpDeliveryDate.SelectedDate.Value;
                    _editingOrder.pickup_code = int.Parse(txtPickupCode.Text);
                    _editingOrder.status = cmbStatus.Text;

                    // Обновляем артикул в первой позиции заказа
                    var firstItem = _editingOrder.Order_Item.FirstOrDefault();
                    if (firstItem != null)
                    {
                        firstItem.article = txtArticle.Text.Trim();
                    }
                    else
                    {
                        _editingOrder.Order_Item.Add(new Order_Item
                        {
                            article = txtArticle.Text.Trim(),
                            quantity = 1
                        });
                    }
                }

                db.SaveChanges();
                MessageBox.Show("Данные заказа успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                this.DialogResult = true;
                this.Close();
            }
            catch (FormatException)
            {
                MessageBox.Show("Неверный формат кода получения. Используйте только цифры.",
                    "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении в базу данных: {ex.Message}\n\nПроверьте, что артикул товара существует в каталоге.",
                    "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }
    }
}