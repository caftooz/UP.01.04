using System.Windows.Controls;
using ShoeShop.Helpers;
using ShoeShop.Services;

namespace ShoeShop.Pages
{
    public partial class ProductsPage : Page
    {
        public ProductsPage()
        {
            InitializeComponent();
            if (SessionService.IsLoggedIn)
                Dialogs.Run(() => ProductList.ItemsSource = CatalogService.LoadProducts());
        }
    }
}
