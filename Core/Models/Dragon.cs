using Core.Models;

namespace Core.Models
{
    public class Dragon : BaseAnimal
    {
        public int FirePower { get; set; } = 100;

        public Dragon(string name, int energy = 100) : base(name, energy)
        {
        }

        public override string MakeSound() => "Roar!";

        public override string CrazyAction()
        {
            Energy = Math.Max(0, Energy - 15);
            return $"{Name} breathes fire with power {FirePower}!";
        }
    }
}