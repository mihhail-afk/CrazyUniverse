using System;
using System.Collections.Generic;

namespace Core.Storage
{
    public class AnimalDto
    {
        public Guid Id { get; set; }
        public string Type { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public int Energy { get; set; }
        public string GroupName { get; set; } = string.Empty;

        public int? FirePower { get; set; }
        public int? ReincarnationCount { get; set; }
        public int? IceArmor { get; set; }
    }

    public class WorldDto
    {
        public List<AnimalDto> Animals { get; set; } = new();
    }
}