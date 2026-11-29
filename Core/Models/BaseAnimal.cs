using System;
using System.Threading;

namespace Core.Models
{
    public abstract class BaseAnimal
    {
        public Guid Id { get; protected set; } = Guid.NewGuid();

        private string _name = string.Empty;
        public string Name
        {
            get => _name;
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                    throw new ArgumentException("Name cannot be empty!");
                _name = value.Trim();
            }
        }

        private int _energy;
        public int Energy
        {
            get => _energy;
            set
            {
                if (value < 0 || value > 100)
                    throw new ArgumentOutOfRangeException("Energy must be between 0 and 100!");
                _energy = value;
            }
        }

        protected BaseAnimal(string name, int energy)
        {
            Name = name;
            Energy = energy;
        }

        protected BaseAnimal(Guid id, string name, int energy)
        {
            Id = id;
            Name = name;
            Energy = energy;
        }

        public abstract string MakeSound();
        public abstract string CrazyAction();

        public virtual string SimulateActivity(int workload, CancellationToken token = default)
        {
            for (int i = 0; i < Math.Max(1, workload); i++)
            {
                token.ThrowIfCancellationRequested();
                Thread.Sleep(50);
            }

            return $"{Name}: {MakeSound()}";
        }
    }
}