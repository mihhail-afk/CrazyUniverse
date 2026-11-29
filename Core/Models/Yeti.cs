using Core.Models;

namespace Core.Models
{
    public class Yeti : BaseAnimal
    {
        public int IceArmor { get; set; } = 50;

        public Yeti(string name, int energy = 100) : base(name, energy)
        {
        }

        public override string MakeSound() => "Howl!";

        public override string CrazyAction()
        {
            IceArmor += 10;
            Energy = Math.Max(0, Energy - 10);
            return $"{Name} summons a blizzard (armor {IceArmor})!";
        }
    }
}