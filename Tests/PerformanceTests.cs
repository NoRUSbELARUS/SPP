using System;
using System.Threading.Tasks;
using MySimpleTestFramework;
using ZooShopApp;

namespace ZooShopTests
{
    [TestClass("Performance & Timeout Tests")]
    public class PerformanceTests
    {
        private ZooManager _zoo;

        [TestSetup]
        public void Setup() => _zoo = new ZooManager();

        [TestMethod("Wash Elephant")]
        public async Task Test_WashElephant() => await _zoo.WashAnimalAsync("Elephant");

        [TestMethod("Wash Tiger")]
        public async Task Test_WashTiger() => await _zoo.WashAnimalAsync("Tiger");

        [TestMethod("Wash Lion")]
        public async Task Test_WashLion() => await _zoo.WashAnimalAsync("Lion");

        [TestMethod("Diet Calc (Should Timeout)")]
        [TestTimeout(500)]
        public void Test_DietCalculation_Timeout()
        {
            _zoo.CalculateDiet();
        }
    }
}