using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Data.Mappings;

public class UserMap : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("User");
        
        builder.HasKey(x => x.Id);
        
        builder.Property(x => x.Id)
            .ValueGeneratedOnAdd();

        builder.Property(x => x.OwnerId)
            .IsRequired()
            .HasColumnName("owner_id");

        builder.HasIndex(x => x.OwnerId);

        builder.HasOne(x => x.Owner)
            .WithMany()
            .HasForeignKey(x => x.OwnerId)
            .HasConstraintName("fk_user_owner")
            .OnDelete(DeleteBehavior.Cascade);
        
        builder.Property(x => x.Name)
            .IsRequired()
            .HasColumnName("name")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255);

        builder.Property(x => x.Email)
            .HasColumnName("email")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255)
            .IsRequired(false);

        builder.Property(x => x.Phone)
            .HasColumnName("phone")
            .HasColumnType("VARCHAR")
            .HasMaxLength(50)
            .IsRequired(false);

        builder.Property(x => x.Location)
            .HasColumnName("location")
            .HasColumnType("VARCHAR")
            .HasMaxLength(255)
            .IsRequired(false);

        builder.Property(x => x.CreatedAt)
            .HasColumnName("created_at")
            .HasColumnType("TIMESTAMP");
        
        builder.Property(x => x.IsAdmin)
            .IsRequired()
            .HasColumnName("is_admin")
            .HasColumnType("BOOLEAN");
        
        builder.Property(x => x.Nickname)
            .HasColumnName("nickname")
            .HasColumnType("VARCHAR")
            .HasMaxLength(50);

        builder.Property(x => x.DateOfBirth)
            .HasColumnName("date_of_birth")
            .HasColumnType("TIMESTAMP");
        
        builder.Property(x => x.Password)
            .IsRequired()
            .HasColumnName("password")
            .HasColumnType("VARCHAR")
            .HasMaxLength(128);

        builder.Property(x => x.ProfileImage)
            .HasColumnName("profile_image")
            .HasColumnType("VARCHAR")
            .HasMaxLength(512);
        
        builder
            .HasOne(x => x.Address)
            .WithOne(x => x.User)
            .HasForeignKey<Address>(x => x.UserId)
            .HasConstraintName("fk_address_user")
            .OnDelete(DeleteBehavior.Cascade);
    }
}