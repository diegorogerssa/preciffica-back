using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class PlatformFeeMap : IEntityTypeConfiguration<PlatformFee>
{
    public void Configure(EntityTypeBuilder<PlatformFee> builder)
    {
        builder.ToTable("PlatformFee");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();
        
        builder.Property(x => x.Name)
            .IsRequired()
            .HasColumnName("name")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.PercentageRate)
            .IsRequired()
            .HasColumnName("percentage_rate")
            .HasColumnType("INT");
    }
}