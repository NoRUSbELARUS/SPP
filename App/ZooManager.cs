using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace ZooShopApp
{
    public class ZooManager
    {
        public List<Animal> Inventory { get; private set; } = new List<Animal>();
        public decimal TotalCash { get; private set; } = 0;

        public void AddAnimal(string name, string species, decimal price)
        {
            Inventory.Add(new Animal(name, species, price));
        }

        public Animal FindAnimal(string name)
        {
            return Inventory.FirstOrDefault(a => a.Name == name);
        }

        public void SellAnimal(string name)
        {
            var animal = FindAnimal(name);
            if (animal == null)
            {
                throw new InvalidOperationException($"Animal '{name}' not found in stock.");
            }

            TotalCash += animal.Price;
            Inventory.Remove(animal);
        }

        public async Task<string> FeedAnimalsAsync(int delayMs)
        {
            if (Inventory.Count == 0) return "No animals to feed.";

            await Task.Delay(delayMs);
            return $"Fed {Inventory.Count} animals.";
        }

        public int GetStockCount() => Inventory.Count;
    }
}