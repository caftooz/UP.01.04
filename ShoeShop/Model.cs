using System;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
namespace ShoeShop
{
    public class Role
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
    public class Person
    {
        public int Id { get; set; }
        public string FullName { get; set; }
    }
    public class User
    {
        public int Id { get; set; }
        public int RoleId { get; set; }
        public int PersonId { get; set; }
        public string Login { get; set; }
        public string Password { get; set; }
    }
    public class Category
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
    public class Manufacturer
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
    public class Supplier
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
    public class Unit
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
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
    public class Stock
    {
        public int Id { get; set; }
        public int ProductId { get; set; }
        public int Size { get; set; }
        public int Quantity { get; set; }
    }
    public class PickupPoint
    {
        public int Id { get; set; }
        public string Address { get; set; }
    }
    public class Status
    {
        public int Id { get; set; }
        public string Name { get; set; }
    }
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
    public class OrderItem
    {
        public int Id { get; set; }
        public int OrderId { get; set; }
        public int ProductId { get; set; }
        public int Quantity { get; set; }
    }
    public class ShoeShopEntities : DbContext
    {
        public ShoeShopEntities() : base("name=ShoeShopEntities") { }
        protected override void OnModelCreating(DbModelBuilder modelBuilder) => throw new UnintentionalCodeFirstException();
        public DbSet<Role> Roles { get; set; }
        public DbSet<Person> People { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Manufacturer> Manufacturers { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Unit> Units { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Stock> Stocks { get; set; }
        public DbSet<PickupPoint> PickupPoints { get; set; }
        public DbSet<Status> Statuses { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
    }
}
