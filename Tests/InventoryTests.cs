using System;
using MySimpleTestFramework;
using ZooShopApp;

namespace ZooShopTests
{
    [TestClass("Basic Inventory Operations")]
    public class InventoryTests
    {
        private ZooManager _zoo;

        // Контекст: Создается новый магазин перед каждым тестом
        [TestSetup]
        public void Setup()
        {
            _zoo = new ZooManager();
            _zoo.AddAnimal("Barsik", "Cat", 100);
            _zoo.AddAnimal("Rex", "Dog", 200);
        }

        [TestCleanup]
        public void TearDown()
        {
            _zoo = null;
        }

        [TestMethod("Check initial stock count")]
        public void Test_InitialStock()
        {
            Assert.AreEqual(2, _zoo.GetStockCount());
            Assert.IsNotEmpty(_zoo.Inventory);
        }

        [TestMethod("Sell existing animal")]
        public void Test_SellAnimal_Success()
        {
            _zoo.SellAnimal("Barsik");

            Assert.AreEqual(1, _zoo.GetStockCount());
            Assert.AreEqual(100m, _zoo.TotalCash, "Cash should increase by animal price");
            Assert.IsNull(_zoo.FindAnimal("Barsik")); // Барсика больше нет
        }

        [TestMethod("Try to sell missing animal")]
        public void Test_SellAnimal_Exception()
        {
            // Пытаемся продать Слона, которого нет -> ждем ошибку InvalidOperationException
            Assert.Throws<InvalidOperationException>(() => _zoo.SellAnimal("Elephant"));
        }

        [TestMethod("Check object types")]
        public void Test_Types()
        {
            var animal = _zoo.FindAnimal("Rex");
            Assert.IsNotNull(animal);
            Assert.IsInstanceOfType(animal, typeof(Animal));
        }

        // Параметризованный тест: добавление разных животных
        [TestCase("Parrot", "Bird", 50)]
        [TestCase("Hamster", "Rodent", 10)]
        public void Test_Add_Params(string name, string species, int price)
        {
            int initialCount = _zoo.GetStockCount();
            _zoo.AddAnimal(name, species, price);

            Assert.AreNotEqual(initialCount, _zoo.GetStockCount());
            Assert.StringContains(_zoo.FindAnimal(name).Species, species);
        }
    }
}