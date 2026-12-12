using System;

namespace ShoeShop
{
    public class Product
    {
        public int Id { get; set; }
        public string Article { get; set; }
        public string Name { get; set; }
        public int CategoryId { get; set; }
        public int ManufacturerId { get; set; }
        public int SupplierId { get; set; }
        public int UnitId { get; set; }
        public decimal Price { get; set; }
        public int Discount { get; set; }
        public string SizeRange { get; set; }
        public string Description { get; set; }
        public string Photo { get; set; }
    }
}
