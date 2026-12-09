using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OS.Entities;

namespace OS.Repository.Configurations;

internal sealed class GrzybobranieCzlonekEntityConfiguration
    : IEntityTypeConfiguration<GrzybobranieCzlonekEntity>
{
    public void Configure(EntityTypeBuilder<GrzybobranieCzlonekEntity> builder)
    {
        builder.ToTable("GrzybobranieCzlonkowie");
        builder.HasKey(e => new { e.GrzybobranieId, e.GrzybiarzId });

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
