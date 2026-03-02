using System.Threading.Tasks;
using MySimpleTestFramework;
using ZooShopApp;

namespace ZooShopTests
{
    [TestClass("Async Operations")]
    public class AsyncTests
    {
        [TestMethod("Async Feeding Simulation")]
        public async Task Test_FeedAsync()
        {
            var zoo = new ZooManager();
            zoo.AddAnimal("Lion", "Wild", 5000);
            zoo.AddAnimal("Tiger", "Wild", 6000);

            // Проверяем асинхронный метод
            string result = await zoo.FeedAnimalsAsync(100);

            Assert.StringContains(result, "Fed 2 animals");
            Assert.IsTrue(zoo.GetStockCount() == 2);
        }
    }
}