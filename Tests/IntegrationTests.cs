using MySimpleTestFramework;

namespace ZooShopTests
{
    public class SupplierContext : ISharedContext
    {
        public bool IsSupplierAvailable { get; private set; }
        public string SupplierName { get; private set; }

        public void Init()
        {
            IsSupplierAvailable = true;
            SupplierName = "Global Zoo Supplies Ltd";
        }

        public void Cleanup()
        {
            IsSupplierAvailable = false;
        }
    }
    [TestClass]
    [Category("Integration")]
    public class IteratorTests
    {
        // Тот самый итератор (yield return)
        public static IEnumerable<object[]> GetTestData()
        {
            yield return new object[] { "Buddy", "Dog", 100m };
            yield return new object[] { "Kitty", "Cat", 50m };
            yield return new object[] { "Goldy", "Fish", 10m };
        }

        [TestMethod]
        [MemberData(nameof(GetTestData))]
        [Priority(1)] // Высокий приоритет
        public void Test_With_Iterator(string name, string species, decimal price)
        {
            Assert.IsNotNull(name);
            Assert.IsTrue(price > 0);
        }
    }
    [TestClass("Integration with Supplier")]
    public class IntegrationTests : IUseSharedContext<SupplierContext>
    {
        private SupplierContext _supplier;

        public void SetContext(SupplierContext context)
        {
            _supplier = context;
        }

        [TestMethod]
        public void Test_SupplierConnection()
        {
            Assert.IsNotNull(_supplier);
            Assert.IsTrue(_supplier.IsSupplierAvailable);
            Assert.StringContains(_supplier.SupplierName, "Zoo Supplies");
        }

        [TestMethod]
        public void Test_SimpleBoolCheck()
        {
            Assert.IsFalse(string.IsNullOrEmpty(_supplier.SupplierName));
        }
    }
}