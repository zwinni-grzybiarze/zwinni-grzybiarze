using Microsoft.EntityFrameworkCore;
using OS.Entities;

namespace OS.Repository;

internal sealed class OsDbContext(DbContextOptions<OsDbContext> options) : DbContext(options)
{
    public DbSet<GrzybobranieEntity> Grzybobrania => Set<GrzybobranieEntity>();
    public DbSet<GrzybiarzEntity> Grzybiarze => Set<GrzybiarzEntity>();

    public DbSet<GrzybobranieCzlonekEntity> GrzybobranieCzlonkowie => Set<GrzybobranieCzlonekEntity>();

    public DbSet<ZadanieEntity> Zadania => Set<ZadanieEntity>();

    public DbSet<ChatMessageEntity> ChatMessages => Set<ChatMessageEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OsDbContext).Assembly);
    }
}
