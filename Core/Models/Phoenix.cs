using Core.Models;

namespace Core.Models
{
    public class Phoenix : BaseAnimal
    {
        public int ReincarnationCount { get; set; } = 1;

        public Phoenix(string name, int energy = 100) : base(name, energy)
        {
        }

        public override string MakeSound() => "Screech!";

        public override string CrazyAction()
        {
            ReincarnationCount++;
            Energy = 100;
            return $"{Name} rises from ashes (reincarnation #{ReincarnationCount})!";
        }
    }
}