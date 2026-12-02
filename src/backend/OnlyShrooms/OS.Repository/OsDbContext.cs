using Microsoft.EntityFrameworkCore;
using OS.Entities;

namespace OS.Repository;

internal sealed class OsDbContext(DbContextOptions<OsDbContext> options) : DbContext(options)
{
    public DbSet<GrzybobranieEntity> Grzybobrania => Set<GrzybobranieEntity>();
    public DbSet<GrzybiarzEntity> Grzybiarze => Set<GrzybiarzEntity>();

    public DbSet<ZadanieEntity> Zadania => Set<ZadanieEntity>();

    public DbSet<ChatMessageEntity> ChatMessages => Set<ChatMessageEntity>();
    public DbSet<GrzybobranieMemberEntity> GrzybobranieMembers => Set<GrzybobranieMemberEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(OsDbContext).Assembly);
    }
}
