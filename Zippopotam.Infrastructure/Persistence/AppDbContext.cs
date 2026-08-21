using Microsoft.EntityFrameworkCore;
using Zippopotam.Domain.Entities;

namespace Zippopotam.Infrastructure.Persistence;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<Country> Countries => Set<Country>();

    public DbSet<PostalCode> PostalCodes => Set<PostalCode>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Country>(entity =>
        {
            entity.ToTable("Countries");
            entity.HasKey(c => c.Id);
            entity.Property(c => c.Name).HasColumnType("varchar(50)").IsRequired();
            entity.Property(c => c.TwoLetterCode).HasColumnType("char(2)").IsRequired();
            entity.Property(c => c.CreatedAt).HasDefaultValueSql("getutcdate()");

            entity.HasIndex(c => c.TwoLetterCode).IsUnique();
        });

        modelBuilder.Entity<PostalCode>(entity =>
        {
            entity.ToTable("PostalCodes");
            entity.HasKey(p => p.Id);
            entity.Property(p => p.Code).HasColumnType("varchar(10)").IsRequired();
            entity.Property(p => p.PlaceName).HasColumnType("varchar(100)").IsRequired();
            entity.Property(p => p.State).HasColumnType("varchar(100)");
            entity.Property(p => p.Latitude).HasColumnType("decimal(9,6)");
            entity.Property(p => p.Longitude).HasColumnType("decimal(9,6)");
            entity.Property(p => p.CreatedAt).HasDefaultValueSql("getutcdate()");
            entity.Property(p => p.UpdatedAt).HasDefaultValueSql("getutcdate()");

            entity.HasIndex(p => new { p.CountryId, p.Code }).IsUnique();

            entity.HasOne(p => p.Country)
                  .WithMany(c => c.PostalCodes)
                  .HasForeignKey(p => p.CountryId)
                  .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
