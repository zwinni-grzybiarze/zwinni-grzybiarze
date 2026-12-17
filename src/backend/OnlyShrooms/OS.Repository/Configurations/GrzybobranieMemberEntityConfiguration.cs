using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using OS.Entities;

namespace OS.Repository.Configurations;

internal sealed class GrzybobranieMemberEntityConfiguration : IEntityTypeConfiguration<GrzybobranieMemberEntity>
{
    private static readonly ValueConverter<DateTime, DateTime> UtcConverter = new(
        value => value,
        value => DateTime.SpecifyKind(value, DateTimeKind.Utc));

    public void Configure(EntityTypeBuilder<GrzybobranieMemberEntity> builder)
    {
        builder.ToTable("GrzybobranieMembers");
        builder.HasKey(e => new { e.GrzybobranieId, e.GrzybiarzId });

        builder.Property(e => e.Rola)
            .HasConversion<string>()
            .HasMaxLength(32)
            .IsRequired();

        builder.Property(e => e.JoinedAtUtc)
            .HasConversion(UtcConverter)
            .IsRequired();

        builder
            .HasOne<GrzybobranieEntity>()
            .WithMany()
            .HasForeignKey(e => e.GrzybobranieId)
            .OnDelete(DeleteBehavior.Cascade);

        builder
            .HasOne<GrzybiarzEntity>()
            .WithMany()
            .HasForeignKey(e => e.GrzybiarzId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
