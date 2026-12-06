using System;
using System.Collections.Generic;

namespace Core.Storage.Ef
{
    public class WorldEntity
    {
        public int Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public List<AnimalEntity> Animals { get; set; } = new();
    }

    public abstract class AnimalEntity
    {
        public int Id { get; set; }
        public int WorldId { get; set; }
        public WorldEntity World { get; set; } = null!;

        public Guid AnimalGuid { get; set; }
        public string Name { get; set; } = string.Empty;
        public int Energy { get; set; }
        public string GroupName { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
    }

    public class DragonEntity : AnimalEntity
    {
        public int FirePower { get; set; } = 100;
    }

    public class PhoenixEntity : AnimalEntity
    {
        public int ReincarnationCount { get; set; } = 1;
    }

    public class YetiEntity : AnimalEntity
    {
        public int IceArmor { get; set; } = 50;
    }

    public class PenguinEntity : AnimalEntity { }
    public class MonkeyEntity : AnimalEntity { }
    public class SuperLionEntity : AnimalEntity { }
    public class ZebraEntity : AnimalEntity { }
}