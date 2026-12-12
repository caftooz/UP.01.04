using System;
using System.Windows;
using System.Windows.Controls;
using ShoeShop.Helpers;
using ShoeShop.Services;

namespace ShoeShop.Pages
{
    public partial class LoginPage : Page
    {
        public LoginPage()
        {
            InitializeComponent();
        }

        private void Login_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(LoginTextBox.Text) || string.IsNullOrWhiteSpace(PasswordTextBox.Password))
            {
                Dialogs.Warn("Введите логин и пароль.");
                return;
            }
            Dialogs.Run(() =>
            {
                if (!SessionService.Login(LoginTextBox.Text.Trim(), PasswordTextBox.Password))
                    Dialogs.Warn("Неверный логин или пароль. Проверьте данные и повторите вход.");
            });
        }

        private void Guest_Click(object sender, RoutedEventArgs e) => Dialogs.Run(SessionService.LoginGuest);
    }
}
