using System.Linq;
using System.Windows;

namespace UPsystP
{
    public partial class LoginWindow : Window
    {
        public LoginWindow()
        {
            InitializeComponent();
        }

        private void BtnLogin_Click(object sender, RoutedEventArgs e)
        {
            using (var db = new BootshopDBEntities()) // Имя EDM контекста
            {
                var user = db.Users.FirstOrDefault(u => u.login == txtLogin.Text && u.password_hash == txtPassword.Password);

                if (user != null)
                {
                    SessionManager.CurrentUser = user;
                    SessionManager.IsGuest = false;
                    OpenMainWindow();
                }
                else
                {
                    txtError.Text = "Неверный логин или пароль";
                    txtError.Visibility = Visibility.Visible;
                }
            }
        }

        private void BtnGuest_Click(object sender, RoutedEventArgs e)
        {
            SessionManager.IsGuest = true;
            SessionManager.CurrentUser = null;
            OpenMainWindow();
        }

        private void OpenMainWindow()
        {
            MainWindow main = new MainWindow();
            main.Show();
            this.Close();
        }
    }
}