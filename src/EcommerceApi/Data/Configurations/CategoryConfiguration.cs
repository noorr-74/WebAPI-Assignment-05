using EcommerceApi.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace EcommerceApi.Data.Configurations;

public class CategoryConfiguration : IEntityTypeConfiguration<Category>
{
    public void Configure(EntityTypeBuilder<Category> builder)
    {
        builder.HasQueryFilter(e => !e.IsDeleted);
        builder.Property(c => c.Name).IsRequired().HasMaxLength(100);
        // Unique only among rows that are not soft-deleted
        builder.HasIndex(c => c.Name).IsUnique().HasFilter("\"IsDeleted\" = 0");
    }
}
