using Microsoft.EntityFrameworkCore;

namespace DoAnCoSo.Models
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }
        public DbSet<WarehousePosition> WarehousePositions { get; set; }
        public DbSet<User> Users { get; set; }
        public DbSet<Employee> Employees { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Customer> Customers { get; set; }
        public DbSet<ImportReceipt> ImportReceipts { get; set; }
        public DbSet<ImportDetail> ImportDetails { get; set; }
        public DbSet<ExportReceipt> ExportReceipts { get; set; }
        public DbSet<ExportDetail> ExportDetails { get; set; }
        public DbSet<TransactionLog> TransactionLogs { get; set; }
        public DbSet<ImportRequest> ImportRequests { get; set; }
        
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            // Configure relationships as needed
            
            // User - Make username unique
            modelBuilder.Entity<User>()
                .HasIndex(u => u.Username)
                .IsUnique();
            
            // User - Employee (One-to-One relationship)
            modelBuilder.Entity<User>()
                .HasOne(u => u.Employee)
                .WithOne(e => e.User)
                .HasForeignKey<Employee>(e => e.UserID);
                
            // Category - Product (One-to-Many relationship)
            modelBuilder.Entity<Category>()
                .HasMany(c => c.Products)
                .WithOne(p => p.Category)
                .HasForeignKey(p => p.CategoryID);
                
            // Supplier - ImportReceipt (One-to-Many relationship)
            modelBuilder.Entity<Supplier>()
                .HasMany(s => s.ImportReceipts)
                .WithOne(ir => ir.Supplier)
                .HasForeignKey(ir => ir.SupplierID);
                
            // Customer - ExportReceipt (One-to-Many relationship)
            modelBuilder.Entity<Customer>()
                .HasMany(c => c.ExportReceipts)
                .WithOne(er => er.Customer)
                .HasForeignKey(er => er.CustomerID);
                
            // ImportReceipt - ImportDetail (One-to-Many relationship)
            modelBuilder.Entity<ImportReceipt>()
                .HasMany(ir => ir.ImportDetails)
                .WithOne(id => id.ImportReceipt)
                .HasForeignKey(id => id.ReceiptID);
                
            // ExportReceipt - ExportDetail (One-to-Many relationship)
            modelBuilder.Entity<ExportReceipt>()
                .HasMany(er => er.ExportDetails)
                .WithOne(ed => ed.ExportReceipt)
                .HasForeignKey(ed => ed.ReceiptID);
                
            // Product - ImportDetail (One-to-Many relationship)
            modelBuilder.Entity<Product>()
                .HasMany(p => p.ImportDetails)
                .WithOne(id => id.Product)
                .HasForeignKey(id => id.ProductID);
                
            // Product - ExportDetail (One-to-Many relationship)
            modelBuilder.Entity<Product>()
                .HasMany(p => p.ExportDetails)
                .WithOne(ed => ed.Product)
                .HasForeignKey(ed => ed.ProductID);
                
            // User - TransactionLog (One-to-Many relationship)
            modelBuilder.Entity<User>()
                .HasMany(u => u.TransactionLogs)
                .WithOne(tl => tl.User)
                .HasForeignKey(tl => tl.UserID);
        }
    }
} 