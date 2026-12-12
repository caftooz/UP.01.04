using System;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using ShoeShop.Helpers;
using ShoeShop.Pages;
using ShoeShop.Services;

namespace ShoeShop
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Logo.Source = ImageFiles.LoadPhoto("Icon.png");
            var icon = Path.Combine(ImageFiles.ImageDirectory, "Icon.ico");
            if (File.Exists(icon))
                Dialogs.Run(() => Icon = BitmapFrame.Create(new Uri(icon)));

            SessionService.SessionChanged += OnSessionChanged;
            SessionService.Logout();
        }

        private void OnSessionChanged()
        {
            NavigationPanel.Visibility = SessionService.IsLoggedIn ? Visibility.Visible : Visibility.Collapsed;
            OrdersButton.Visibility = SessionService.CanViewOrders ? Visibility.Visible : Visibility.Collapsed;
            UserName.Text = SessionService.FullName ?? string.Empty;
            if (SessionService.IsLoggedIn)
                OpenProducts();
            else
                MainFrame.Navigate(new LoginPage());
        }

        private void OpenProducts() => MainFrame.Navigate(new ProductsPage());

        private void Products_Click(object sender, RoutedEventArgs e)
        {
            if (SessionService.IsLoggedIn)
                OpenProducts();
        }

        private void Orders_Click(object sender, RoutedEventArgs e)
        {
            if (SessionService.CanViewOrders)
                MainFrame.Navigate(new OrdersPage());
        }

        private void Logout_Click(object sender, RoutedEventArgs e) => SessionService.Logout();

        private void MainFrame_Navigated(object sender, NavigationEventArgs e)
        {
            while (MainFrame.CanGoBack)
                MainFrame.RemoveBackEntry();
            if (e.Content is Page page)
            {
                PageTitle.Text = page.Title;
                Title = page.Title + " — ООО «Обувь»";
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            SessionService.SessionChanged -= OnSessionChanged;
            base.OnClosed(e);
        }
    }
}
