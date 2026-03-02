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