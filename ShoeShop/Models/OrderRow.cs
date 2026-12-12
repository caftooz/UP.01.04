namespace ShoeShop.Models
{
    public class OrderRow
    {
        public int Id { get; set; }
        public string Client { get; set; }
        public string Address { get; set; }
        public string Status { get; set; }
        public string Dates { get; set; }
        public int Code { get; set; }
        public string Items { get; set; }
        public string Heading => "Заказ №" + Id + " | " + Status;
        public string Details => Client + "\n" + Address + "\n" + Dates + " | Код: " + Code + "\n" + Items;
    }
}
