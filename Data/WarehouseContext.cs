using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using учёт_склада.Models;

namespace учёт_склада.Data;


public sealed class WarehouseContext : DbContext
{

    public static string DefaultDatabasePath => Path.Combine(AppContext.BaseDirectory, "warehouse.db");

    private readonly string _databasePath;

    public WarehouseContext()
        : this(DefaultDatabasePath)
    {
    }

    public WarehouseContext(string databasePath)
    {
        _databasePath = databasePath;
    }

    public DbSet<Part> Parts => Set<Part>();

    public DbSet<Stock> Stocks => Set<Stock>();

    public DbSet<Receipt> Receipts => Set<Receipt>();

    public DbSet<Issue> Issues => Set<Issue>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = _databasePath,
            // внешние ключи в SQLite по умолчанию выключены  включаем явно.
            ForeignKeys = true
        }.ToString();

        optionsBuilder.UseSqlite(connectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Part>(entity =>
        {
            entity.ToTable("Parts");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Name).IsRequired().HasMaxLength(200);
            entity.Property(p => p.Article).HasMaxLength(50);
            entity.Property(p => p.Unit).IsRequired().HasMaxLength(20).HasDefaultValue("шт");
        });

        modelBuilder.Entity<Stock>(entity =>
        {
            entity.ToTable("Stock");
            entity.HasKey(s => s.PartId);
            entity.Property(s => s.Quantity).IsRequired().HasDefaultValue(0);
            entity.Property(s => s.LastUpdated).IsRequired();
            entity.HasOne(s => s.Part)
                  .WithOne(p => p.Stock)
                  .HasForeignKey<Stock>(s => s.PartId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Receipt>(entity =>
        {
            entity.ToTable("Receipts");
            entity.HasKey(r => r.Id);
            entity.Property(r => r.Quantity).IsRequired();
            entity.Property(r => r.ReceiptDate).IsRequired();
            entity.HasOne(r => r.Part)
                  .WithMany(p => p.Receipts)
                  .HasForeignKey(r => r.PartId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Issue>(entity =>
        {
            entity.ToTable("Issues");
            entity.HasKey(i => i.Id);
            entity.Property(i => i.Quantity).IsRequired();
            entity.Property(i => i.Recipient).IsRequired().HasMaxLength(200);
            entity.Property(i => i.IssueDate).IsRequired();
            entity.HasOne(i => i.Part)
                  .WithMany(p => p.Issues)
                  .HasForeignKey(i => i.PartId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
