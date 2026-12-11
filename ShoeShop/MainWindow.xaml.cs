using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Microsoft.Win32;

namespace ShoeShop
{
    public partial class MainWindow : Window
    {
        private string role = "";
        private bool IsAdmin => role == "Администратор";
        private bool IsStaff => IsAdmin || role == "Менеджер";
        private string search = "";
        private int supplierId;
        private int sort;
        private StackPanel cards;
        private List<ProductRow> products = new List<ProductRow>();
        private static readonly Brush Green = new SolidColorBrush(Color.FromRgb(46, 139, 87));
        private static string ImageDirectory => Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Images");

        public MainWindow()
        {
            InitializeComponent();
            Logo.Source = LoadPhoto("Icon.png");
            var icon = Path.Combine(ImageDirectory, "Icon.ico");
            if (File.Exists(icon))
                Icon = BitmapFrame.Create(new Uri(icon));
            LoginPage();
        }

        private void Run(Action action)
        {
            try { action(); }
            catch (Exception ex)
            {
                MessageBox.Show(ex.GetBaseException().Message + "\nПроверьте введенные данные и подключение к SQL Server.", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }

        private static void Warn(string message) => MessageBox.Show(message, "Предупреждение", MessageBoxButton.OK, MessageBoxImage.Warning);
        private static bool Confirm(string message) => MessageBox.Show(message, "Подтверждение", MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
        private static void Info(string message) => MessageBox.Show(message, "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
        private static Button ButtonFor(string title, Action action)
        {
            var button = new Button { Content = title };
            button.Click += (s, e) => action();
            return button;
        }
        private static TextBlock Text(string text, int size = 17) => new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(4) };
        private void SetTitle(string title)
        {
            PageTitle.Text = title;
            Title = title + " — ООО «Обувь»";
        }
        private void Logout_Click(object sender, RoutedEventArgs e) => LoginPage();
        private void LoginPage()
        {
            role = "";
            UserName.Text = "";
            LogoutButton.Visibility = Visibility.Collapsed;
            SetTitle("Вход в систему");
            search = "";
            supplierId = 0;
            sort = 0;
            var panel = new StackPanel { Width = 370, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            panel.Children.Add(Text("Авторизация", 28));
            panel.Children.Add(Text("Логин"));
            var login = new TextBox();
            panel.Children.Add(login);
            panel.Children.Add(Text("Пароль"));
            var password = new PasswordBox { Margin = new Thickness(4), Padding = new Thickness(5) };
            panel.Children.Add(password);
            panel.Children.Add(ButtonFor("Войти", () => Run(() =>
            {
                using (var db = new ShoeShopEntities())
                {
                    var value = login.Text.Trim();
                    var user = db.Users.AsNoTracking().FirstOrDefault(u => u.Login == value);
                    if (user == null || !string.Equals(user.Password, password.Password, StringComparison.Ordinal))
                    {
                        Warn("Неверный логин или пароль. Проверьте данные и повторите вход.");
                        return;
                    }
                    role = db.Roles.Find(user.RoleId).Name;
                    UserName.Text = db.People.Find(user.PersonId).FullName;
                }
                Catalog();
            })));
            panel.Children.Add(ButtonFor("Войти как гость", () => Run(() =>
            {
                role = "Гость";
                UserName.Text = "Гость";
                Catalog();
            })));
            Body.Content = panel;
        }

        private class ProductRow
        {
            public Product Product { get; set; }
            public string Category { get; set; }
            public string Manufacturer { get; set; }
            public string Supplier { get; set; }
            public string Unit { get; set; }
            public int Quantity { get; set; }
            public string Sizes { get; set; }
            public string SearchText => string.Join(" ", Product.Article, Product.Name, Product.Description, Category, Manufacturer, Supplier, Unit, Product.SizeRange, Sizes);
        }

        private void Catalog()
        {
            using (var db = new ShoeShopEntities())
            {
                var stocks = db.Stocks.AsNoTracking().ToList().ToLookup(x => x.ProductId);
                var categories = db.Categories.ToDictionary(x => x.Id, x => x.Name);
                var manufacturers = db.Manufacturers.ToDictionary(x => x.Id, x => x.Name);
                var suppliers = db.Suppliers.ToDictionary(x => x.Id, x => x.Name);
                var units = db.Units.ToDictionary(x => x.Id, x => x.Name);
                products = db.Products.AsNoTracking().ToList().Select(p => new ProductRow
                {
                    Product = p, Category = categories[p.CategoryId], Manufacturer = manufacturers[p.ManufacturerId],
                    Supplier = suppliers[p.SupplierId], Unit = units[p.UnitId],
                    Quantity = stocks[p.Id].Sum(s => s.Quantity),
                    Sizes = string.Join(", ", stocks[p.Id].OrderBy(s => s.Size).Select(s => s.Size + ": " + s.Quantity))
                }).ToList();
                SetTitle("Каталог товаров");
                LogoutButton.Visibility = Visibility.Visible;
                var panel = new DockPanel();
                var toolbar = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
                DockPanel.SetDock(toolbar, Dock.Top);
                panel.Children.Add(toolbar);
                if (IsStaff)
                {
                    toolbar.Children.Add(Text("Поиск:"));
                    var input = new TextBox { Width = 240, Text = search };
                    toolbar.Children.Add(input);
                    toolbar.Children.Add(Text("Поставщик:"));
                    var supplier = new ComboBox { Width = 170, DisplayMemberPath = "Value", SelectedValuePath = "Key" };
                    supplier.ItemsSource = new[] { new KeyValuePair<int, string>(0, "Все поставщики") }.Concat(suppliers.OrderBy(x => x.Value)).ToList();
                    supplier.SelectedValue = supplierId;
                    toolbar.Children.Add(supplier);
                    var sorting = new ComboBox { Width = 200, ItemsSource = new[] { "Без сортировки", "Остаток ↑", "Остаток ↓" }, SelectedIndex = sort };
                    toolbar.Children.Add(sorting);
                    input.TextChanged += (s, e) => { search = input.Text; RenderProducts(); };
                    supplier.SelectionChanged += (s, e) => { supplierId = supplier.SelectedValue is int ? (int)supplier.SelectedValue : 0; RenderProducts(); };
                    sorting.SelectionChanged += (s, e) => { sort = sorting.SelectedIndex; RenderProducts(); };
                    toolbar.Children.Add(ButtonFor("Заказы", () => Run(OrdersPage)));
                }
                if (IsAdmin)
                    toolbar.Children.Add(ButtonFor("Добавить товар", () => Run(() => EditProduct(null))));
                cards = new StackPanel();
                panel.Children.Add(new ScrollViewer { Content = cards, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
                Body.Content = panel;
                RenderProducts();
            }
        }

        private void RenderProducts()
        {
            if (cards == null) return;
            cards.Children.Clear();
            IEnumerable<ProductRow> query = products;
            if (IsStaff)
            {
                var words = search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                query = query.Where(p => words.All(w => p.SearchText.IndexOf(w, StringComparison.CurrentCultureIgnoreCase) >= 0));
                if (supplierId != 0) query = query.Where(p => p.Product.SupplierId == supplierId);
                if (sort == 1) query = query.OrderBy(p => p.Quantity);
                if (sort == 2) query = query.OrderByDescending(p => p.Quantity);
            }
            foreach (var row in query)
            {
                var p = row.Product;
                var border = new Border { BorderBrush = Brushes.Black, BorderThickness = new Thickness(1), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 8), Background = row.Quantity == 0 ? Brushes.LightBlue : p.Discount > 15 ? Green : Brushes.White };
                var grid = new Grid();
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(170) });
                grid.ColumnDefinitions.Add(new ColumnDefinition());
                grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(125) });
                var image = new Image { Source = LoadPhoto(p.Photo), Width = 155, Height = 110, Stretch = Stretch.Uniform };
                grid.Children.Add(image);
                var detail = new StackPanel();
                Grid.SetColumn(detail, 1);
                grid.Children.Add(detail);
                var heading = Text(row.Category + " | " + p.Name, 20);
                heading.FontWeight = FontWeights.Bold;
                detail.Children.Add(heading);
                detail.Children.Add(Text("Артикул: " + p.Article + "\nОписание: " + p.Description + "\nПроизводитель: " + row.Manufacturer + "\nПоставщик: " + row.Supplier));
                var price = new WrapPanel();
                price.Children.Add(Text("Цена:"));
                var old = Text(p.Price.ToString("N2") + " ₽");
                if (p.Discount > 0)
                {
                    old.Foreground = Brushes.Red;
                    old.TextDecorations = TextDecorations.Strikethrough;
                }
                price.Children.Add(old);
                if (p.Discount > 0) price.Children.Add(Text((p.Price * (100 - p.Discount) / 100m).ToString("N2") + " ₽"));
                detail.Children.Add(price);
                detail.Children.Add(Text("Единица измерения: " + row.Unit + "\nКоличество на складе: " + row.Quantity + "\nРазмерный ряд: " + p.SizeRange + "; остатки: " + row.Sizes));
                var discount = Text("Скидка\n" + p.Discount + "%", 21);
                discount.TextAlignment = TextAlignment.Center;
                discount.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(discount, 2);
                grid.Children.Add(discount);
                border.Child = grid;
                if (IsAdmin)
                {
                    border.Cursor = Cursors.Hand;
                    border.MouseLeftButtonUp += (s, e) => Run(() => EditProduct(p.Id));
                }
                cards.Children.Add(border);
            }
            if (cards.Children.Count == 0) cards.Children.Add(Text("Товары не найдены."));
        }

        private static BitmapImage LoadPhoto(string name)
        {
            foreach (var file in new[] { name, "picture.png" })
            {
                if (string.IsNullOrWhiteSpace(file)) continue;
                try
                {
                    var path = Path.Combine(ImageDirectory, Path.GetFileName(file));
                    if (!File.Exists(path)) continue;
                    var image = new BitmapImage();
                    image.BeginInit();
                    image.CacheOption = BitmapCacheOption.OnLoad;
                    image.UriSource = new Uri(path);
                    image.EndInit();
                    image.Freeze();
                    return image;
                }
                catch (Exception) { }
            }
            return null;
        }

        private static string SavePhoto(string source)
        {
            Directory.CreateDirectory(ImageDirectory);
            var file = Guid.NewGuid().ToString("N") + ".png";
            var bitmap = new BitmapImage();
            bitmap.BeginInit();
            bitmap.CacheOption = BitmapCacheOption.OnLoad;
            bitmap.UriSource = new Uri(source);
            bitmap.EndInit();
            double scale = Math.Min(1, Math.Min(300.0 / bitmap.PixelWidth, 200.0 / bitmap.PixelHeight));
            BitmapSource resized = scale < 1 ? new TransformedBitmap(bitmap, new ScaleTransform(scale, scale)) : (BitmapSource)bitmap;
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(resized));
            using (var stream = File.Create(Path.Combine(ImageDirectory, file))) encoder.Save(stream);
            return file;
        }

        private static void DeletePhoto(string file)
        {
            if (string.IsNullOrWhiteSpace(file) || file.Equals("picture.png", StringComparison.OrdinalIgnoreCase)) return;
            var path = Path.Combine(ImageDirectory, Path.GetFileName(file));
            if (File.Exists(path)) File.Delete(path);
        }
        private Window Editor(string title, StackPanel panel)
        {
            return new Window { Owner = this, Title = title, Width = 720, Height = 740, MinWidth = 500, WindowStartupLocation = WindowStartupLocation.CenterOwner, FontFamily = FontFamily, FontSize = FontSize, Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto } };
        }
        private static TextBox Field(StackPanel panel, string label, object value, bool readOnly = false)
        {
            panel.Children.Add(Text(label));
            var field = new TextBox { Text = Convert.ToString(value, CultureInfo.CurrentCulture), IsReadOnly = readOnly };
            panel.Children.Add(field);
            return field;
        }
        private static ComboBox Choice(StackPanel panel, string label, IEnumerable<KeyValuePair<int,string>> values, int id)
        {
            panel.Children.Add(Text(label));
            var box = new ComboBox { ItemsSource = values.ToList(), DisplayMemberPath = "Value", SelectedValuePath = "Key" };
            box.SelectedValue = id;
            panel.Children.Add(box);
            return box;
        }
        private static int Selected(ComboBox box)
        {
            if (!(box.SelectedValue is int)) throw new InvalidOperationException("Выберите значение из списка.");
            return (int)box.SelectedValue;
        }
        private static string Required(TextBox box, int max)
        {
            var text = box.Text.Trim();
            if (text.Length == 0 || text.Length > max) throw new InvalidOperationException("Заполните обязательные поля (не более " + max + " символов).");
            return text;
        }

        public class SizeLine
        {
            public int Size { get; set; }
            public int Quantity { get; set; }
        }
        private static DataGrid EditGrid<T>(System.Collections.ObjectModel.ObservableCollection<T> rows, params string[] fields) where T : class, new()
        {
            var grid = new DataGrid { ItemsSource = rows, AutoGenerateColumns = false, CanUserAddRows = true, CanUserDeleteRows = true, Height = 160, Margin = new Thickness(4) };
            for (int i = 0; i < fields.Length; i += 2)
                grid.Columns.Add(new DataGridTextColumn { Header = fields[i], Binding = new System.Windows.Data.Binding(fields[i + 1]), Width = new DataGridLength(1, DataGridLengthUnitType.Star) });
            return grid;
        }

        private void EditProduct(int? id)
        {
            if (!IsAdmin) return;
            using (var db = new ShoeShopEntities())
            {
                var p = id.HasValue ? db.Products.Find(id.Value) : new Product();
                if (p == null) throw new InvalidOperationException("Товар не найден.");
                var panel = new StackPanel { Margin = new Thickness(16) };
                var window = Editor(id.HasValue ? "Редактирование товара" : "Добавление товара", panel);
                if (id.HasValue) Field(panel, "ID", p.Id, true);
                var article = Field(panel, "Артикул", p.Article);
                var name = Field(panel, "Наименование", p.Name);
                var category = Choice(panel, "Категория", db.Categories.ToList().Select(x => new KeyValuePair<int,string>(x.Id, x.Name)), p.CategoryId);
                var manufacturer = Choice(panel, "Производитель", db.Manufacturers.ToList().Select(x => new KeyValuePair<int,string>(x.Id, x.Name)), p.ManufacturerId);
                var supplier = Choice(panel, "Поставщик", db.Suppliers.ToList().Select(x => new KeyValuePair<int,string>(x.Id, x.Name)), p.SupplierId);
                var unit = Choice(panel, "Единица измерения", db.Units.ToList().Select(x => new KeyValuePair<int,string>(x.Id, x.Name)), p.UnitId);
                var price = Field(panel, "Цена", p.Price);
                var discount = Field(panel, "Скидка (%)", p.Discount);
                var range = Field(panel, "Размерный ряд", p.SizeRange);
                var description = Field(panel, "Описание", p.Description);
                description.AcceptsReturn = true;
                description.TextWrapping = TextWrapping.Wrap;
                description.MinHeight = 65;
                var lines = new System.Collections.ObjectModel.ObservableCollection<SizeLine>(id.HasValue ? db.Stocks.Where(x => x.ProductId == p.Id).ToList().Select(x => new SizeLine { Size = x.Size, Quantity = x.Quantity }) : Enumerable.Empty<SizeLine>());
                panel.Children.Add(Text("Размеры и количество на складе (Delete — удалить строку)"));
                var stockGrid = EditGrid(lines, "Размер", "Size", "Количество", "Quantity");
                panel.Children.Add(stockGrid);
                string source = null;
                var image = new Image { Source = LoadPhoto(p.Photo), Height = 120, Stretch = Stretch.Uniform };
                panel.Children.Add(image);
                panel.Children.Add(ButtonFor("Выбрать фото", () => Run(() =>
                {
                    var picker = new OpenFileDialog { Filter = "Изображения|*.png;*.jpg;*.jpeg;*.bmp" };
                    if (picker.ShowDialog(window) != true) return;
                    var preview = new BitmapImage();
                    preview.BeginInit();
                    preview.CacheOption = BitmapCacheOption.OnLoad;
                    preview.UriSource = new Uri(picker.FileName);
                    preview.EndInit();
                    image.Source = preview;
                    source = picker.FileName;
                })));
                panel.Children.Add(ButtonFor("Сохранить", () => Run(() =>
                {
                    if (!stockGrid.CommitEdit(DataGridEditingUnit.Cell, true) || !stockGrid.CommitEdit(DataGridEditingUnit.Row, true)) throw new InvalidOperationException("Исправьте остатки.");
                    var a = Required(article, 40);
                    var n = Required(name, 150);
                    var r = Required(range, 30);
                    var d = Required(description, 1000);
                    var c = Selected(category);
                    var m = Selected(manufacturer);
                    var s = Selected(supplier);
                    var u = Selected(unit);
                    if (!decimal.TryParse(price.Text, out decimal amount) || amount < 0 || amount > 9999999999.99m || decimal.Round(amount, 2) != amount) throw new InvalidOperationException("Цена должна быть неотрицательной, до двух знаков после запятой.");
                    if (!int.TryParse(discount.Text, out int percent) || percent < 0 || percent > 100) throw new InvalidOperationException("Скидка от 0 до 100.");
                    if (lines.Any(x => x.Size <= 0 || x.Quantity < 0) || lines.GroupBy(x => x.Size).Any(g => g.Count() > 1)) throw new InvalidOperationException("Размеры должны быть положительными и уникальными, остаток — неотрицательным.");
                    if (db.Products.Any(x => x.Article == a && x.Id != p.Id)) throw new InvalidOperationException("Артикул уже существует.");
                    string oldPhoto = p.Photo;
                    string newPhoto = source == null ? null : SavePhoto(source);
                    try
                    {
                        using (var tx = db.Database.BeginTransaction())
                        {
                            p.Article = a;
                            p.Name = n;
                            p.CategoryId = c;
                            p.ManufacturerId = m;
                            p.SupplierId = s;
                            p.UnitId = u;
                            p.Price = amount;
                            p.Discount = percent;
                            p.SizeRange = r;
                            p.Description = d;
                            if (newPhoto != null) p.Photo = newPhoto;
                            if (!id.HasValue && db.Entry(p).State == EntityState.Detached) db.Products.Add(p);
                            db.SaveChanges();
                            db.Stocks.RemoveRange(db.Stocks.Where(x => x.ProductId == p.Id).ToList());
                            db.SaveChanges();
                            foreach (var line in lines) db.Stocks.Add(new Stock { ProductId = p.Id, Size = line.Size, Quantity = line.Quantity });
                            db.SaveChanges();
                            tx.Commit();
                        }
                    }
                    catch
                    {
                        if (newPhoto != null) DeletePhoto(newPhoto);
                        throw;
                    }
                    // Do not remove an image that is still referenced by another product.
                    if (newPhoto != null && !db.Products.Any(x => x.Photo == oldPhoto)) Run(() => DeletePhoto(oldPhoto));
                    window.DialogResult = true;
                })));
                if (id.HasValue) panel.Children.Add(ButtonFor("Удалить товар", () => Run(() =>
                {
                    if (db.OrderItems.Any(x => x.ProductId == p.Id)) { Warn("Товар присутствует в заказе. Удаление запрещено."); return; }
                    if (!Confirm("Удалить товар " + p.Name + "?")) return;
                    var photo = p.Photo;
                    using (var tx = db.Database.BeginTransaction())
                    {
                        db.Stocks.RemoveRange(db.Stocks.Where(x => x.ProductId == p.Id).ToList());
                        db.Products.Remove(p);
                        db.SaveChanges();
                        tx.Commit();
                    }
                    if (!db.Products.Any(x => x.Photo == photo)) Run(() => DeletePhoto(photo));
                    window.DialogResult = true;
                })));
                panel.Children.Add(ButtonFor("Назад", () => window.Close()));
                if (window.ShowDialog() == true) { Info("Изменения сохранены."); Catalog(); }
            }
        }

        private class OrderRow
        {
            public int Id { get; set; }
            public string Client { get; set; }
            public string Address { get; set; }
            public string Status { get; set; }
            public string Dates { get; set; }
            public int Code { get; set; }
            public string Items { get; set; }
        }
        private void OrdersPage()
        {
            if (!IsStaff) return;
            SetTitle("Заказы");
            var panel = new DockPanel();
            var bar = new WrapPanel();
            DockPanel.SetDock(bar, Dock.Top);
            bar.Children.Add(ButtonFor("Назад", () => Run(Catalog)));
            if (IsAdmin) bar.Children.Add(ButtonFor("Добавить заказ", () => Run(() => EditOrder(null))));
            panel.Children.Add(bar);
            using (var db = new ShoeShopEntities())
            {
                var people = db.People.ToDictionary(x => x.Id, x => x.FullName);
                var addresses = db.PickupPoints.ToDictionary(x => x.Id, x => x.Address);
                var statuses = db.Statuses.ToDictionary(x => x.Id, x => x.Name);
                var names = db.Products.ToDictionary(x => x.Id, x => x.Article + " " + x.Name);
                var items = db.OrderItems.ToList().ToLookup(x => x.OrderId);
                var rows = db.Orders.ToList().Select(o => new OrderRow
                {
                    Id = o.Id, Client = people[o.PersonId], Address = addresses[o.PickupPointId], Status = statuses[o.StatusId], Code = o.PickupCode,
                    Dates = (o.OrderDate?.ToString("dd.MM.yyyy") ?? "Не указана") + " — " + o.DeliveryDate.ToString("dd.MM.yyyy"),
                    Items = string.Join("\n", items[o.Id].Select(x => names[x.ProductId] + " × " + x.Quantity))
                }).ToList();
                var list = new StackPanel();
                foreach (var row in rows)
                {
                    var block = new Border { BorderBrush = Brushes.Black, BorderThickness = new Thickness(1), Margin = new Thickness(0, 4, 0, 4), Padding = new Thickness(8) };
                    block.Child = Text("Заказ №" + row.Id + " | " + row.Status + "\n" + row.Client + "\n" + row.Address + "\n" + row.Dates + " | Код: " + row.Code + "\n" + row.Items);
                    if (IsAdmin)
                    {
                        block.Cursor = Cursors.Hand;
                        block.MouseLeftButtonUp += (s, e) => Run(() => EditOrder(row.Id));
                    }
                    list.Children.Add(block);
                }
                panel.Children.Add(new ScrollViewer { Content = list, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
            }
            Body.Content = panel;
        }

        public class ItemLine
        {
            public string Article { get; set; }
            public int Quantity { get; set; }
        }

        private void EditOrder(int? id)
        {
            if (!IsAdmin) return;
            using (var db = new ShoeShopEntities())
            {
                var o = id.HasValue ? db.Orders.Find(id.Value) : new Order { OrderDate = DateTime.Today, DeliveryDate = DateTime.Today };
                if (o == null) throw new InvalidOperationException("Заказ не найден.");
                var panel = new StackPanel { Margin = new Thickness(16) };
                var window = Editor(id.HasValue ? "Редактирование заказа" : "Добавление заказа", panel);
                if (id.HasValue) Field(panel, "ID", o.Id, true);
                var person = Choice(panel, "Клиент", db.People.ToList().Select(x => new KeyValuePair<int,string>(x.Id,x.FullName)), o.PersonId);
                var address = Choice(panel, "Пункт выдачи", db.PickupPoints.ToList().Select(x => new KeyValuePair<int,string>(x.Id,x.Address)), o.PickupPointId);
                var status = Choice(panel, "Статус", db.Statuses.ToList().Select(x => new KeyValuePair<int,string>(x.Id,x.Name)), o.StatusId);
                panel.Children.Add(Text("Дата заказа"));
                var date = new DatePicker { SelectedDate = o.OrderDate };
                panel.Children.Add(date);
                panel.Children.Add(Text("Дата доставки"));
                var delivery = new DatePicker { SelectedDate = o.DeliveryDate };
                panel.Children.Add(delivery);
                var code = Field(panel, "Код получения", o.PickupCode);
                var articles = db.Products.ToList().ToDictionary(x => x.Id, x => x.Article);
                panel.Children.Add(Text("Доступные артикулы: " + string.Join(", ", articles.Values)));
                var lines = new System.Collections.ObjectModel.ObservableCollection<ItemLine>(id.HasValue ? db.OrderItems.Where(x => x.OrderId == o.Id).ToList().Select(x => new ItemLine { Article = articles[x.ProductId], Quantity = x.Quantity }) : Enumerable.Empty<ItemLine>());
                var grid = EditGrid(lines, "Артикул", "Article", "Количество", "Quantity");
                panel.Children.Add(grid);
                panel.Children.Add(ButtonFor("Сохранить", () => Run(() =>
                {
                    if (!grid.CommitEdit(DataGridEditingUnit.Cell, true) || !grid.CommitEdit(DataGridEditingUnit.Row, true)) throw new InvalidOperationException("Исправьте строки заказа.");
                    var p = Selected(person);
                    var a = Selected(address);
                    var s = Selected(status);
                    if (!date.SelectedDate.HasValue || !delivery.SelectedDate.HasValue || delivery.SelectedDate.Value < date.SelectedDate.Value) throw new InvalidOperationException("Укажите корректные даты.");
                    if (!int.TryParse(code.Text, out int k) || k <= 0) throw new InvalidOperationException("Код должен быть положительным числом.");
                    var lookup = articles.ToDictionary(x => x.Value, x => x.Key, StringComparer.OrdinalIgnoreCase);
                    if (lines.Count == 0 || lines.Any(x => string.IsNullOrWhiteSpace(x.Article) || !lookup.ContainsKey(x.Article.Trim()) || x.Quantity <= 0) || lines.GroupBy(x => x.Article.Trim(), StringComparer.OrdinalIgnoreCase).Any(g => g.Count() > 1)) throw new InvalidOperationException("Введите существующие уникальные артикулы и положительные количества.");
                    using (var tx = db.Database.BeginTransaction())
                    {
                        o.PersonId = p;
                            o.PickupPointId = a;
                            o.StatusId = s;
                        o.OrderDate = date.SelectedDate;
                            o.DeliveryDate = delivery.SelectedDate.Value;
                            o.PickupCode = k;
                        if (!id.HasValue && db.Entry(o).State == EntityState.Detached) db.Orders.Add(o);
                        db.SaveChanges();
                        db.OrderItems.RemoveRange(db.OrderItems.Where(x => x.OrderId == o.Id).ToList());
                        db.SaveChanges();
                        foreach (var line in lines) db.OrderItems.Add(new OrderItem { OrderId = o.Id, ProductId = lookup[line.Article.Trim()], Quantity = line.Quantity });
                        db.SaveChanges();
                        tx.Commit();
                    }
                    window.DialogResult = true;
                })));
                if (id.HasValue) panel.Children.Add(ButtonFor("Удалить заказ", () => Run(() =>
                {
                    if (!Confirm("Удалить заказ №" + o.Id + "?")) return;
                    using (var tx = db.Database.BeginTransaction())
                    {
                        db.OrderItems.RemoveRange(db.OrderItems.Where(x => x.OrderId == o.Id).ToList());
                        db.Orders.Remove(o);
                        db.SaveChanges();
                        tx.Commit();
                    }
                    window.DialogResult = true;
                })));
                panel.Children.Add(ButtonFor("Назад", () => window.Close()));
                if (window.ShowDialog() == true) { Info("Изменения сохранены."); OrdersPage(); }
            }
        }
    }
}
