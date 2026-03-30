using System;
using System.Threading.Tasks;
using MySimpleTestFramework;
using ZooShopApp;

namespace ZooShopTests
{
    // НОВОЕ ДЛЯ ЛР 2: Класс для демонстрации многопоточности и тайм-аутов
    [TestClass("Performance & Timeout Tests")]
    public class PerformanceTests
    {
        private ZooManager _zoo;

        [TestSetup]
        public void Setup() => _zoo = new ZooManager();

        // 3 долгих теста. В один поток они займут 3 секунды. В 3 потока — всего 1 секунду.
        [TestMethod("Wash Elephant")]
        public async Task Test_WashElephant() => await _zoo.WashAnimalAsync("Elephant");

        [TestMethod("Wash Tiger")]
        public async Task Test_WashTiger() => await _zoo.WashAnimalAsync("Tiger");

        [TestMethod("Wash Lion")]
        public async Task Test_WashLion() => await _zoo.WashAnimalAsync("Lion");

        // ТЕСТ НА ТАЙМ-АУТ. Метод работает 2000 мс, но мы разрешаем только 500 мс.
        // Ожидаем, что тест упадет с ошибкой TimeoutException.
        [TestMethod("Diet Calc (Should Timeout)")]
        [TestTimeout(500)]
        public void Test_DietCalculation_Timeout()
        {
            _zoo.CalculateDiet();
        }
    }
}