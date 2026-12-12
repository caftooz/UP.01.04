using System.Windows;
using System.Windows.Controls;
using ShoeShop.Helpers;
using ShoeShop.Models;
using ShoeShop.Services;
using ShoeShop.Windows;

namespace ShoeShop.Pages
{
    public partial class OrdersPage : Page
    {
        private bool editing;

        public OrdersPage()
        {
            InitializeComponent();
            AddButton.Visibility = SessionService.CanManageOrders ? Visibility.Visible : Visibility.Collapsed;
            if (SessionService.CanViewOrders)
                Dialogs.Run(Refresh);
        }

        private void Refresh()
        {
            OrdersList.ItemsSource = OrderService.LoadOrders();
        }

        private void Back_Click(object sender, RoutedEventArgs e) => NavigationService?.Navigate(new ProductsPage());

        private void Add_Click(object sender, RoutedEventArgs e) => OpenEditor(null);

        private void OrderSelected(object sender, SelectionChangedEventArgs e)
        {
            if (!editing && SessionService.CanManageOrders && OrdersList.SelectedItem is OrderRow row)
                OpenEditor(row.Id);
        }

        private void OpenEditor(int? id)
        {
            if (!SessionService.CanManageOrders || editing)
                return;
            editing = true;
            try
            {
                Dialogs.Run(() =>
                {
                    var editor = new OrderEditWindow(id) { Owner = Window.GetWindow(this) };
                    if (editor.ShowDialog() == true)
                        Refresh();
                });
            }
            finally
            {
                OrdersList.SelectedItem = null;
                editing = false;
            }
        }
    }
}
