using System.Collections.Generic;
using System.Linq;
using ShoeShop.Models;

namespace ShoeShop.Services
{
    public static class OrderService
    {
        public static List<OrderRow> LoadOrders()
        {
            if (!SessionService.CanViewOrders)
                throw new System.UnauthorizedAccessException("Недостаточно прав.");
            using (var db = new ShoeShopEntities())
            {
                var people = db.People.ToDictionary(x => x.Id, x => x.FullName);
                var addresses = db.PickupPoints.ToDictionary(x => x.Id, x => x.Address);
                var statuses = db.Statuses.ToDictionary(x => x.Id, x => x.Name);
                var names = db.Products.ToDictionary(x => x.Id, x => x.Article + " " + x.Name);
                var items = db.OrderItems.ToList().ToLookup(x => x.OrderId);
                return db.Orders.OrderBy(o => o.Id).ToList().Select(o => new OrderRow
                {
                    Id = o.Id,
                    Client = people[o.PersonId],
                    Address = addresses[o.PickupPointId],
                    Status = statuses[o.StatusId],
                    Code = o.PickupCode,
                    OrderDate = o.OrderDate?.ToString("dd.MM.yyyy") ?? "Не указана",
                    DeliveryDate = o.DeliveryDate.ToString("dd.MM.yyyy"),
                    Items = string.Join("\n", items[o.Id].Select(x => names[x.ProductId] + " × " + x.Quantity))
                }).ToList();
            }
        }
    }
}
