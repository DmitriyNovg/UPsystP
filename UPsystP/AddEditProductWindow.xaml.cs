using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace UPsystP
{
    public partial class AddEditProductWindow : Window
    {
        private BootshopDBEntities db;
        private Product _editingProduct;
        private string _currentImagePath;

        public AddEditProductWindow()
        {
            InitializeComponent();
            db = new BootshopDBEntities();
            Title = "Добавление нового товара";
            LoadComboBoxData();
        }

        public AddEditProductWindow(Product productToEdit)
        {
            InitializeComponent();
            db = new BootshopDBEntities();
            _editingProduct = productToEdit;
            Title = "Редактирование товара";

            // Показываем ID (артикул) только при редактировании и делаем его недоступным для изменения
            pnlId.Visibility = Visibility.Visible;
            txtId.Text = _editingProduct.article;
            txtArticle.IsReadOnly = true;
            txtArticle.Background = System.Windows.Media.Brushes.LightGray;

            LoadComboBoxData();
            FillFields();
        }

        private void LoadComboBoxData()
        {
            cmbCategory.ItemsSource = db.Products.Select(p => p.category).Distinct().Where(c => c != null).ToList();
            cmbManufacturer.ItemsSource = db.Products.Select(p => p.manufacturer).Distinct().Where(m => m != null).ToList();
        }

        private void FillFields()
        {
            txtName.Text = _editingProduct.name;
            txtArticle.Text = _editingProduct.article;
            cmbCategory.Text = _editingProduct.category;
            cmbManufacturer.Text = _editingProduct.manufacturer;
            txtSupplier.Text = _editingProduct.supplier ?? "";
            txtDescription.Text = _editingProduct.description ?? "";
            txtPrice.Text = _editingProduct.price.ToString();

            // discount может быть null, поэтому используем безопасное извлечение
            txtDiscount.Text = _editingProduct.discount?.ToString() ?? "0";
            cmbUnit.Text = _editingProduct.unit ?? "пара";

            // ИСПРАВЛЕНО: берем quantity из связанной таблицы Product_Stock
            var stock = _editingProduct.Product_Stock.FirstOrDefault();
            txtQuantity.Text = stock != null ? stock.quantity.ToString() : "0";

            // ИСПРАВЛЕНО: берем file_name из связанной таблицы Medium
            _currentImagePath = _editingProduct.Medium?.file_name;
        }

        private void BtnLoadImage_Click(object sender, RoutedEventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog
            {
                Filter = "Изображения|*.jpg;*.jpeg;*.png",
                Title = "Выберите изображение товара"
            };

            if (openFileDialog.ShowDialog() == true)
            {
                try
                {
                    string fileName = Guid.NewGuid().ToString() + ".jpg";
                    string destPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "Products", fileName);

                    Directory.CreateDirectory(Path.GetDirectoryName(destPath));
                    ResizeAndSaveImage(openFileDialog.FileName, destPath, 300, 200);

                    // Удаляем старое фото из файловой системы, если оно было
                    if (!string.IsNullOrEmpty(_currentImagePath) && File.Exists(_currentImagePath))
                    {
                        File.Delete(_currentImagePath);
                    }

                    _currentImagePath = destPath;
                    imgProduct.Source = new BitmapImage(new Uri(destPath));
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Ошибка при загрузке изображения: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
                }
            }
        }

        private void ResizeAndSaveImage(string sourcePath, string destPath, int width, int height)
        {
            var bitmap = new BitmapImage(new Uri(sourcePath));
            var resizedBitmap = new TransformedBitmap(bitmap, new System.Windows.Media.ScaleTransform(
                (double)width / bitmap.PixelWidth, (double)height / bitmap.PixelHeight));

            var encoder = new JpegBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(resizedBitmap));

            using (var fileStream = new FileStream(destPath, FileMode.Create))
            {
                encoder.Save(fileStream);
            }
        }

        private void BtnSave_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtName.Text) || string.IsNullOrWhiteSpace(txtArticle.Text))
            {
                MessageBox.Show("Поля 'Наименование' и 'Артикул' являются обязательными для заполнения.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!decimal.TryParse(txtPrice.Text, out decimal price) || price < 0)
            {
                MessageBox.Show("Цена должна быть числом и не может быть отрицательной.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity < 0)
            {
                MessageBox.Show("Количество на складе должно быть целым числом и не может быть отрицательным.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (!int.TryParse(txtDiscount.Text, out int discount) || discount < 0 || discount > 100)
            {
                MessageBox.Show("Скидка должна быть целым числом от 0 до 100.", "Ошибка ввода", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            try
            {
                if (_editingProduct == null)
                {
                    // ДОБАВЛЕНИЕ НОВОГО ТОВАРА
                    Product newProduct = new Product
                    {
                        article = txtArticle.Text.Trim(),
                        name = txtName.Text.Trim(),
                        category = cmbCategory.Text,
                        manufacturer = cmbManufacturer.Text,
                        supplier = txtSupplier.Text.Trim(),
                        description = txtDescription.Text.Trim(),
                        price = price,
                        discount = discount,
                        unit = cmbUnit.Text
                    };

                    // ИСПРАВЛЕНО: добавляем запись о количестве в связанную таблицу
                    newProduct.Product_Stock.Add(new Product_Stock { quantity = quantity });

                    // ИСПРАВЛЕНО: добавляем запись об изображении в связанную таблицу
                    if (!string.IsNullOrEmpty(_currentImagePath))
                    {
                        newProduct.Medium = new Medium { file_name = _currentImagePath };
                    }

                    db.Products.Add(newProduct);
                }
                else
                {
                    // РЕДАКТИРОВАНИЕ СУЩЕСТВУЮЩЕГО ТОВАРА
                    _editingProduct.name = txtName.Text.Trim();
                    _editingProduct.category = cmbCategory.Text;
                    _editingProduct.manufacturer = cmbManufacturer.Text;
                    _editingProduct.supplier = txtSupplier.Text.Trim();
                    _editingProduct.description = txtDescription.Text.Trim();
                    _editingProduct.price = price;
                    _editingProduct.discount = discount;
                    _editingProduct.unit = cmbUnit.Text;

                    // ИСПРАВЛЕНО: обновляем quantity в связанной таблице Product_Stock
                    var stock = _editingProduct.Product_Stock.FirstOrDefault();
                    if (stock != null)
                    {
                        stock.quantity = quantity;
                    }
                    else
                    {
                        _editingProduct.Product_Stock.Add(new Product_Stock { quantity = quantity });
                    }

                    // ИСПРАВЛЕНО: обновляем file_name в связанной таблице Medium
                    if (!string.IsNullOrEmpty(_currentImagePath))
                    {
                        if (_editingProduct.Medium == null)
                        {
                            _editingProduct.Medium = new Medium { file_name = _currentImagePath };
                        }
                        else
                        {
                            _editingProduct.Medium.file_name = _currentImagePath;
                        }
                    }
                }

                db.SaveChanges();
                MessageBox.Show("Данные товара успешно сохранены.", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);

                this.DialogResult = true;
                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при сохранении в базу данных: {ex.Message}", "Ошибка базы данных", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private void BtnCancel_Click(object sender, RoutedEventArgs e)
        {
            this.DialogResult = false;
            this.Close();
        }

        protected override void OnClosed(EventArgs e)
        {
            base.OnClosed(e);
            SessionManager.IsProductWindowOpen = false;
        }
    }
}