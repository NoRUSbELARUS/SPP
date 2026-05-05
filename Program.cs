using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using MySimpleTestFramework;
using ZooShopTests;

namespace TestRunnerApp
{
    class Program
    {
        private static CustomThreadPool _pool;
        private static int _completedCount = 0;
        private static readonly object _logLock = new object();

        static void Main(string[] args)
        {
            Console.WriteLine("=== TEST RUNNER LR 4 ===");

            // 1. Инициализация пула и подписка на события
            _pool = new CustomThreadPool(2, 6, 4000);
            _pool.OnThreadCreated += (s, e) => LogInfo(e.Message, ConsoleColor.Cyan);
            _pool.OnThreadDestroyed += (s, e) => LogInfo(e.Message, ConsoleColor.DarkYellow);

            // 2. Сбор всех тестов
            var allTests = DiscoverTests();
            Console.WriteLine($"Найдено тестов в сборке: {allTests.Count}");

            // 3. Демонстрация фильтрации через делегаты
            Console.WriteLine("\nВыберите режим фильтрации:");
            Console.WriteLine("1 - Запустить всё");
            Console.WriteLine("2 - Только категория 'Integration'");
            Console.WriteLine("3 - Только высокий приоритет (Priority 1)");

            string input = Console.ReadLine();
            Func<WorkItem, bool> filter = input switch
            {
                "2" => (wi) => wi.Category == "Integration",
                "3" => (wi) => wi.Priority == 1,
                _ => (wi) => true
            };

            var testsToRun = allTests.Where(filter).ToList();
            Console.WriteLine($"Отобрано для запуска: {testsToRun.Count} тестов.");

            // 4. Демонстрация Expression Tree Assert (ручной вызов для примера)
            RunExpressionDemo();

            // 5. Запуск тестов
            foreach (var test in testsToRun)
            {
                _pool.QueueUserWorkItem(test);
            }

            // Ожидание завершения
            while (_completedCount < testsToRun.Count) Thread.Sleep(200);

            Console.WriteLine("\nТестирование завершено.");
            _pool.Dispose();
            Console.ReadKey();
        }

        static List<WorkItem> DiscoverTests()
        {
            var foundItems = new List<WorkItem>();
            var testClasses = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() != null);

            foreach (var type in testClasses)
            {
                var classCat = type.GetCustomAttribute<CategoryAttribute>()?.Name ?? "General";

                foreach (var method in type.GetMethods())
                {
                    var testAttr = method.GetCustomAttribute<TestMethodAttribute>();
                    var priority = method.GetCustomAttribute<PriorityAttribute>()?.Level ?? 5;
                    var category = method.GetCustomAttribute<CategoryAttribute>()?.Name ?? classCat;
                    var timeout = method.GetCustomAttribute<TestTimeoutAttribute>()?.TimeoutMilliseconds ?? -1;

                    // Логика параметров
                    List<object[]> dataRows = new List<object[]>();

                    // Проверка на TestCase
                    var testCases = method.GetCustomAttributes<TestCaseAttribute>();
                    if (testCases.Any()) dataRows.AddRange(testCases.Select(c => c.Arguments));

                    // Проверка на MemberData (Итератор yield return)
                    var memberData = method.GetCustomAttribute<MemberDataAttribute>();
                    if (memberData != null)
                    {
                        var dataMethod = type.GetMethod(memberData.MethodName, BindingFlags.Static | BindingFlags.Public);
                        if (dataMethod != null)
                        {
                            var iterator = (IEnumerable<object[]>)dataMethod.Invoke(null, null);
                            dataRows.AddRange(iterator);
                        }
                    }

                    // Если нет параметров - один запуск с null
                    if (dataRows.Count == 0 && testAttr != null) dataRows.Add(null);

                    foreach (var row in dataRows)
                    {
                        string displayName = row != null ? $"{method.Name}({string.Join(",", row)})" : method.Name;
                        var wi = new WorkItem(() => ExecuteTest(type, method, row, timeout), displayName, timeout)
                        {
                            Category = category,
                            Priority = priority
                        };
                        foundItems.Add(wi);
                    }
                }
            }
            return foundItems;
        }

        static void ExecuteTest(Type type, MethodInfo method, object[] args, int timeout)
        {
            object instance = Activator.CreateInstance(type);
            var setup = type.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<TestSetupAttribute>() != null);
            var cleanup = type.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<TestCleanupAttribute>() != null);

            try
            {
                setup?.Invoke(instance, null);
                var task = Task.Run(() => {
                    var res = method.Invoke(instance, args);
                    if (res is Task t) t.Wait();
                });

                if (timeout > 0) { if (!task.Wait(timeout)) throw new Exception("Timeout!"); }
                else task.Wait();

                LogResult(method.Name, "PASSED", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                var msg = ex.InnerException?.InnerException?.Message ?? ex.InnerException?.Message ?? ex.Message;
                LogResult(method.Name, $"FAILED: {msg}", ConsoleColor.Red);
            }
            finally
            {
                cleanup?.Invoke(instance, null);
                Interlocked.Increment(ref _completedCount);
            }
        }

        static void RunExpressionDemo()
        {
            Console.WriteLine("\n--- DEMO: Expression Tree Assert ---");
            int actualStock = 10;
            int expectedStock = 10;
            try
            {
                // Демонстрация успешной проверки выражения
                Assert.That(() => actualStock == expectedStock);
            }
            catch (Exception ex)
            {
                LogInfo(ex.Message, ConsoleColor.Magenta);
            }
        }

        static void LogResult(string name, string status, ConsoleColor color)
        {
            lock (_logLock)
            {
                Console.Write($"[{Thread.CurrentThread.ManagedThreadId:D2}] {name,-35} -> ");
                Console.ForegroundColor = color;
                Console.WriteLine(status);
                Console.ResetColor();
            }
        }

        static void LogInfo(string msg, ConsoleColor color)
        {
            lock (_logLock)
            {
                Console.ForegroundColor = color;
                Console.WriteLine($">>> {msg}");
                Console.ResetColor();
            }
        }
    }

    // Расширение для Assert в ЛР 4
    public static partial class Assert
    {
        public static void That(Expression<Func<bool>> expr)
        {
            if (!expr.Compile()())
            {
                string details = ParseExpression(expr.Body);
                throw new TestFailedException($"Expression failed: {expr}\nDetailed breakdown: {details}");
            }
        }

        private static string ParseExpression(Expression e)
        {
            if (e is BinaryExpression b)
            {
                var left = Expression.Lambda(b.Left).Compile().DynamicInvoke();
                var right = Expression.Lambda(b.Right).Compile().DynamicInvoke();
                return $"Left side: [{left}], Right side: [{right}], Operator: [{b.NodeType}]";
            }
            return e.ToString();
        }
    }
}