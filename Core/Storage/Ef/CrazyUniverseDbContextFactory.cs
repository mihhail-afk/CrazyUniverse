using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Core.Storage.Ef
{
    public sealed class CrazyUniverseDbContextFactory : IDesignTimeDbContextFactory<CrazyUniverseDbContext>
    {
        public CrazyUniverseDbContext CreateDbContext(string[] args)
        {
            var optionsBuilder = new DbContextOptionsBuilder<CrazyUniverseDbContext>();
            optionsBuilder.UseSqlServer(CrazyUniverseDbContext.DefaultConnectionString);
            return new CrazyUniverseDbContext(optionsBuilder.Options);
        }
    }
}