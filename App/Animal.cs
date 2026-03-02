namespace ZooShopApp
{
    public class Animal
    {
        public string Name { get; set; }
        public string Species { get; set; }
        public decimal Price { get; set; }

        public Animal(string name, string species, decimal price)
        {
            Name = name;
            Species = species;
            Price = price;
        }

        public override string ToString() => $"{Species}: {Name} (${Price})";
    }
}