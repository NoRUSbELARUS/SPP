using System;

namespace MySimpleTestFramework
{
    public class TestFailedException : Exception
    {
        public TestFailedException(string message) : base(message) { }
    }
}