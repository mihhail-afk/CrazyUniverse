using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Core.Models;

namespace Core.Storage
{
    public static class WorldMapper
    {
        public static WorldDto ToDto(IEnumerable<BaseAnimal> animals)
        {
            if (animals == null) throw new ArgumentNullException(nameof(animals));

            var dto = new WorldDto();

            foreach (var animal in animals)
            {
                var item = new AnimalDto
                {
                    Id = animal.Id,
                    Type = animal.GetType().Name,
                    Name = animal.Name,
                    Energy = animal.Energy,
                    GroupName = animal.GetType().Name,
                    FirePower = animal is Dragon d ? d.FirePower : null,
                    ReincarnationCount = animal is Phoenix ph ? ph.ReincarnationCount : null,
                    IceArmor = animal is Yeti y ? y.IceArmor : null
                };

                dto.Animals.Add(item);
            }

            return dto;
        }

        public static List<BaseAnimal> FromDto(WorldDto dto)
        {
            if (dto == null || dto.Animals == null)
                throw new InvalidDataException("World data is missing.");

            var result = new List<BaseAnimal>();

            foreach (var item in dto.Animals)
            {
                if (item.Id == Guid.Empty)
                    throw new InvalidDataException("Animal ID cannot be empty.");

                BaseAnimal animal = item.Type switch
                {
                    nameof(Penguin) => new Penguin(item.Name, item.Energy),
                    nameof(Monkey) => new Monkey(item.Name, item.Energy),
                    nameof(SuperLion) => new SuperLion(item.Name, item.Energy),
                    nameof(Dragon) => new Dragon(item.Name, item.Energy) { FirePower = item.FirePower ?? 100 },
                    nameof(Phoenix) => new Phoenix(item.Name, item.Energy) { ReincarnationCount = item.ReincarnationCount ?? 1 },
                    nameof(Yeti) => new Yeti(item.Name, item.Energy) { IceArmor = item.IceArmor ?? 50 },
                    nameof(Zebra) => new Zebra(item.Name, item.Energy),
                    _ => throw new InvalidDataException($"Unknown animal type: '{item.Type}'.")
                };

                SetAnimalId(animal, item.Id);
                result.Add(animal);
            }

            return result;
        }

        private static void SetAnimalId(BaseAnimal animal, Guid id)
        {
            var prop = typeof(BaseAnimal).GetProperty(nameof(BaseAnimal.Id));
            prop?.SetValue(animal, id);
        }
    }
}