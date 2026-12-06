using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Core.Storage.Ef
{
    public sealed class EfWorldStorage : IWorldStorage
    {
        private readonly IDbContextFactory<CrazyUniverseDbContext> _contextFactory;

        public EfWorldStorage(IDbContextFactory<CrazyUniverseDbContext> contextFactory)
        {
            _contextFactory = contextFactory ?? throw new ArgumentNullException(nameof(contextFactory));
        }

        public async Task SaveAsync(WorldDto world, string path, CancellationToken token = default)
        {
            if (world is null)
                throw new ArgumentNullException(nameof(world));

            string worldName = string.IsNullOrWhiteSpace(path) ? "DefaultWorld" : path;

            await using CrazyUniverseDbContext db = await _contextFactory.CreateDbContextAsync(token);
            await using var tx = await db.Database.BeginTransactionAsync(token);

            try
            {
                WorldEntity? worldEntity = await db.Worlds
                    .Include(w => w.Animals)
                    .FirstOrDefaultAsync(w => w.Name == worldName, token);

                if (worldEntity is null)
                {
                    worldEntity = new WorldEntity
                    {
                        Name = worldName,
                        UpdatedAt = DateTime.UtcNow
                    };
                    db.Worlds.Add(worldEntity);
                    await db.SaveChangesAsync(token);
                }
                else
                {
                    worldEntity.UpdatedAt = DateTime.UtcNow;
                    if (worldEntity.Animals.Count > 0)
                    {
                        db.Animals.RemoveRange(worldEntity.Animals);
                        await db.SaveChangesAsync(token);
                    }
                }

                DateTime now = DateTime.UtcNow;
                foreach (AnimalDto item in world.Animals)
                {
                    token.ThrowIfCancellationRequested();
                    db.Animals.Add(MapToEntity(item, worldEntity.Id, now));
                }

                await db.SaveChangesAsync(token);
                await tx.CommitAsync(token);
            }
            catch
            {
                await tx.RollbackAsync(token);
                throw;
            }
        }

        public async Task<WorldDto> LoadAsync(string path, CancellationToken token = default)
        {
            string worldName = string.IsNullOrWhiteSpace(path) ? "DefaultWorld" : path;

            await using CrazyUniverseDbContext db = await _contextFactory.CreateDbContextAsync(token);

            WorldEntity? worldEntity = await db.Worlds
                .AsNoTracking()
                .Where(w => w.Name == worldName)
                .OrderByDescending(w => w.UpdatedAt)
                .ThenByDescending(w => w.Id)
                .FirstOrDefaultAsync(token);

            var dto = new WorldDto();
            if (worldEntity is null)
                return dto;

            var animals = await db.Animals
                .AsNoTracking()
                .Where(a => a.WorldId == worldEntity.Id)
                .OrderBy(a => a.Id)
                .ToListAsync(token);

            foreach (AnimalEntity entity in animals)
            {
                token.ThrowIfCancellationRequested();
                dto.Animals.Add(MapToDto(entity));
            }

            return dto;
        }

        private static AnimalEntity MapToEntity(AnimalDto item, int worldId, DateTime createdAt)
        {
            Guid guid = item.Id == Guid.Empty ? Guid.NewGuid() : item.Id;
            string type = string.IsNullOrWhiteSpace(item.Type) ? nameof(Penguin) : item.Type;
            string name = string.IsNullOrWhiteSpace(item.Name) ? type : item.Name;
            string groupName = string.IsNullOrWhiteSpace(item.GroupName) ? type : item.GroupName;

            AnimalEntity entity = type switch
            {
                nameof(Dragon) => new DragonEntity { FirePower = item.FirePower ?? 100 },
                nameof(Phoenix) => new PhoenixEntity { ReincarnationCount = item.ReincarnationCount ?? 1 },
                nameof(Yeti) => new YetiEntity { IceArmor = item.IceArmor ?? 50 },
                nameof(Penguin) => new PenguinEntity(),
                nameof(Monkey) => new MonkeyEntity(),
                nameof(SuperLion) => new SuperLionEntity(),
                nameof(Zebra) => new ZebraEntity(),
                _ => throw new InvalidOperationException($"Unknown animal type: '{type}'.")
            };

            entity.WorldId = worldId;
            entity.AnimalGuid = guid;
            entity.Name = name;
            entity.Energy = item.Energy;
            entity.GroupName = groupName;
            entity.CreatedAt = createdAt;

            return entity;
        }

        private static AnimalDto MapToDto(AnimalEntity entity)
        {
            string typeName = entity switch
            {
                DragonEntity => nameof(Dragon),
                PhoenixEntity => nameof(Phoenix),
                YetiEntity => nameof(Yeti),
                PenguinEntity => nameof(Penguin),
                MonkeyEntity => nameof(Monkey),
                SuperLionEntity => nameof(SuperLion),
                ZebraEntity => nameof(Zebra),
                _ => entity.GetType().Name.Replace("Entity", string.Empty)
            };

            return new AnimalDto
            {
                Id = entity.AnimalGuid == Guid.Empty ? Guid.NewGuid() : entity.AnimalGuid,
                Type = typeName,
                Name = entity.Name,
                Energy = entity.Energy,
                GroupName = entity.GroupName,
                FirePower = entity is DragonEntity d ? d.FirePower : null,
                ReincarnationCount = entity is PhoenixEntity p ? p.ReincarnationCount : null,
                IceArmor = entity is YetiEntity y ? y.IceArmor : null
            };
        }
    }
}