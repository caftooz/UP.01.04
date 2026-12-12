using System;

namespace ShoeShop
{
    public class Order
    {
        public int Id { get; set; }
        public int PersonId { get; set; }
        public int PickupPointId { get; set; }
        public int StatusId { get; set; }
        public DateTime? OrderDate { get; set; }
        public DateTime DeliveryDate { get; set; }
        public int PickupCode { get; set; }
    }
}
