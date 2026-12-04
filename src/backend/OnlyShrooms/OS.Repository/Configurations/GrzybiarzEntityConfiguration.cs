using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OS.Entities;
using OS.Model;

namespace OS.Repository.Configurations;

public class GrzybiarzEntityConfiguration : IEntityTypeConfiguration<GrzybiarzEntity>
{
    public void Configure(EntityTypeBuilder<GrzybiarzEntity> builder)
    {
        builder.ToTable("Grzybiarze");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Id).ValueGeneratedOnAdd();
        builder.Property(e => e.Email).HasMaxLength(Grzybiarz.MAX_EMAIL_LENGTH).IsRequired();
        builder.HasIndex(e => e.Email).IsUnique();
        builder.Property(e => e.PendingEmail).HasMaxLength(Grzybiarz.MAX_EMAIL_LENGTH);
        builder.HasIndex(e => e.PendingEmail).IsUnique();
        builder.Property(e => e.Rola).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(e => e.GoogleSubject).HasMaxLength(100);
        builder.HasIndex(e => e.GoogleSubject).IsUnique();
        builder.Property(e => e.Imie).IsRequired().HasMaxLength(Grzybiarz.MAX_NAME_LENGTH);
        builder.Property(e => e.Nazwisko).IsRequired().HasMaxLength(Grzybiarz.MAX_NAME_LENGTH);

        builder.Property(e => e.PasswordHash).HasMaxLength(500);
        builder.Property(e => e.EmailConfirmed).IsRequired();

        builder.Property(e => e.EmailConfirmationTokenHash).HasMaxLength(128);
        builder.Property(e => e.PasswordResetTokenHash).HasMaxLength(128);

        builder.HasIndex(e => e.EmailConfirmationTokenHash);
        builder.HasIndex(e => e.PasswordResetTokenHash);
    }
}
