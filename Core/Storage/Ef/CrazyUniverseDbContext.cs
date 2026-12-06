using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace Core.Storage.Ef
{
    public class CrazyUniverseDbContext : DbContext
    {
        public const string DefaultConnectionString =
            "Server=(localdb)\\MSSQLLocalDB;Database=CrazyUniverseDb;Integrated Security=True;TrustServerCertificate=True;";

        public CrazyUniverseDbContext(DbContextOptions<CrazyUniverseDbContext> options)
            : base(options)
        {
        }

        public DbSet<WorldEntity> Worlds => Set<WorldEntity>();
        public DbSet<AnimalEntity> Animals => Set<AnimalEntity>();

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WorldEntity>(entity =>
            {
                entity.ToTable("Worlds");
                entity.HasKey(w => w.Id);
                entity.Property(w => w.Name).HasMaxLength(150).IsRequired();
                entity.HasIndex(w => w.Name);
                entity.HasMany(w => w.Animals)
                      .WithOne(a => a.World)
                      .HasForeignKey(a => a.WorldId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<AnimalEntity>(entity =>
            {
                entity.ToTable("Animals");
                entity.HasKey(a => a.Id);
                entity.Property(a => a.Name).HasMaxLength(100).IsRequired();
                entity.Property(a => a.GroupName).HasMaxLength(100).IsRequired();

                entity.HasDiscriminator<string>("AnimalType")
                      .HasValue<DragonEntity>("Dragon")
                      .HasValue<PhoenixEntity>("Phoenix")
                      .HasValue<YetiEntity>("Yeti")
                      .HasValue<PenguinEntity>("Penguin")
                      .HasValue<MonkeyEntity>("Monkey")
                      .HasValue<SuperLionEntity>("SuperLion")
                      .HasValue<ZebraEntity>("Zebra");

                entity.Property("AnimalType").HasMaxLength(100);
            });

            modelBuilder.Entity<DragonEntity>().Property(d => d.FirePower);
            modelBuilder.Entity<PhoenixEntity>().Property(p => p.ReincarnationCount);
            modelBuilder.Entity<YetiEntity>().Property(y => y.IceArmor);
        }
    }
}