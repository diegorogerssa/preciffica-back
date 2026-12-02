using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class AddressMap : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.ToTable("Address");

        builder.HasKey(x => x.Id);

        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.Street)
            .IsRequired()
            .HasColumnName("street")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.Number)
            .IsRequired()
            .HasColumnName("number")
            .HasColumnType("INT");

        builder.Property(x => x.District)
            .IsRequired()
            .HasColumnName("district")
            .HasColumnType("VARCHAR")
            .HasMaxLength(100);

        builder.Property(x => x.City)
            .IsRequired()
            .HasColumnName("city")
            .HasColumnType("VARCHAR")
            .HasMaxLength(100);

        builder.Property(x => x.Phone)
            .IsRequired()
            .HasColumnName("phone")
            .HasColumnType("VARCHAR")
            .HasMaxLength(15);
        builder.Property(x => x.ZipCode)
            .IsRequired()
            .HasColumnName("zip_code")
            .HasColumnType("VARCHAR")
            .HasMaxLength(15);

        builder.Property(x => x.UserId)
            .IsRequired()
            .HasColumnName("user_id");

        builder.HasIndex(x => x.UserId)
            .IsUnique();
        
        builder
            .HasOne(x => x.User)
            .WithOne(x => x.Address)
            .HasForeignKey<Address>(x => x.UserId)
            .HasConstraintName("fk_address_user")
            .OnDelete(DeleteBehavior.Cascade);
    }
}
