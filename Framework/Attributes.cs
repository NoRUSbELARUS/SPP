using System;

namespace MySimpleTestFramework
{

    [AttributeUsage(AttributeTargets.Class)]
    public class TestClassAttribute : Attribute
    {
        public string Description { get; }
        public TestClassAttribute(string description = "") => Description = description;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class TestMethodAttribute : Attribute
    {
        public string Description { get; }
        public TestMethodAttribute(string description = "") => Description = description;
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
    public class TestCaseAttribute : Attribute
    {
        public object[] Arguments { get; }
        public TestCaseAttribute(params object[] args) => Arguments = args;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class TestSetupAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class TestCleanupAttribute : Attribute { }

    [AttributeUsage(AttributeTargets.Method)]
    public class TestTimeoutAttribute : Attribute
    {
        public int TimeoutMilliseconds { get; }
        public TestTimeoutAttribute(int ms) => TimeoutMilliseconds = ms;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class MemberDataAttribute : Attribute
    {
        public string MethodName { get; }
        public MemberDataAttribute(string methodName) => MethodName = methodName;
    }

    [AttributeUsage(AttributeTargets.Method | AttributeTargets.Class)]
    public class CategoryAttribute : Attribute
    {
        public string Name { get; }
        public CategoryAttribute(string name) => Name = name;
    }

    [AttributeUsage(AttributeTargets.Method)]
    public class PriorityAttribute : Attribute
    {
        public int Level { get; }
        public PriorityAttribute(int level) => Level = level;
    }
}