using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;

namespace MySimpleTestFramework
{

    public static class Assert
    {
        // Дополнительное задание: Дерево выражений
        public static void That(Expression<Func<bool>> expression)
        {
            Func<bool> compiled = expression.Compile();
            if (!compiled())
            {
                string detail = ParseExpression(expression.Body);
                throw new TestFailedException($"Expression failed: {expression}\nDetailed breakdown: {detail}");
            }
        }
        private static string ParseExpression(Expression expr)
        {
            if (expr is BinaryExpression binary)
            {
                var left = Expression.Lambda(binary.Left).Compile().DynamicInvoke();
                var right = Expression.Lambda(binary.Right).Compile().DynamicInvoke();
                return $"[{left}] {binary.NodeType} [{right}]";
            }
            if (expr is MemberExpression member)
            {
                var val = Expression.Lambda(member).Compile().DynamicInvoke();
                return $"{member.Member.Name} = {val}";
            }
            return expr.ToString();
        }
        public static void AreEqual(object expected, object actual, string msg = "")
        {
            if (!Equals(expected, actual))
                throw new TestFailedException($"Fail: Expected <{expected}>, but was <{actual}>. {msg}");
        }

        public static void AreNotEqual(object expected, object actual)
        {
            if (Equals(expected, actual))
                throw new TestFailedException($"Fail: Values are equal <{actual}>.");
        }

        public static void IsTrue(bool condition, string msg = "")
        {
            if (!condition) throw new TestFailedException($"Fail: Expected True. {msg}");
        }

        public static void IsFalse(bool condition)
        {
            if (condition) throw new TestFailedException("Fail: Expected False.");
        }

        public static void IsNull(object obj)
        {
            if (obj != null) throw new TestFailedException($"Fail: Expected Null, but was <{obj}>.");
        }

        public static void IsNotNull(object obj)
        {
            if (obj == null) throw new TestFailedException("Fail: Expected Not Null.");
        }

        public static void IsInstanceOfType(object value, Type expectedType)
        {
            if (value == null || !expectedType.IsInstanceOfType(value))
                throw new TestFailedException($"Fail: Expected type <{expectedType.Name}>, but was <{value?.GetType().Name ?? "null"}>.");
        }

        public static void StringContains(string actual, string substring)
        {
            if (actual == null || !actual.Contains(substring))
                throw new TestFailedException($"Fail: String <{actual}> does not contain <{substring}>.");
        }

        public static void IsNotEmpty<T>(IEnumerable<T> collection)
        {
            if (collection == null || !collection.Any())
                throw new TestFailedException("Fail: Collection is empty or null.");
        }

        public static void Throws<T>(Action action) where T : Exception
        {
            try
            {
                action();
            }
            catch (T) { return; }
            catch (Exception ex)
            {
                throw new TestFailedException($"Fail: Expected exception <{typeof(T).Name}> but got <{ex.GetType().Name}>.");
            }
            throw new TestFailedException($"Fail: Expected exception <{typeof(T).Name}> but no exception was thrown.");
        }
    }
}