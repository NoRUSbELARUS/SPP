using System;
using System.Collections.Generic;
using System.Linq;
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
        private static readonly object _consoleLock = new object();
        private static int _testsCompleted = 0;

        static void Main(string[] args)
        {
            Console.WriteLine("=== CUSTOM THREAD POOL TEST RUNNER ===");

            // Инициализация пула
            _pool = new CustomThreadPool(minThreads: 2, maxThreads: 10, idleTimeoutMs: 3000);

            var tests = DiscoverTests();
            Console.WriteLine($"Найдено тестов: {tests.Count}");

            // 1. Единичные подачи
            Console.WriteLine("\n>>> Сценарий 1: Единичные подачи");
            RunBatch(tests.Take(3).ToList());
            Thread.Sleep(5000);

            // 2. Пиковая нагрузка (не менее 50 запусков)
            Console.WriteLine("\n>>> Сценарий 2: Пиковая нагрузка (50+ тестов)");
            List<WorkItem> peakLoad = new List<WorkItem>();
            for (int i = 0; i < 55; i++)
            {
                // Берем случайный тест из найденных
                peakLoad.Add(tests[i % tests.Count]);
            }
            RunBatch(peakLoad);

            // 3. Интервал бездействия и завершение
            while (_testsCompleted < 58)
            {
                Thread.Sleep(500);
            }

            Console.WriteLine("\n>>> Все тесты завершены.");
            Console.WriteLine($"Финальное кол-во потоков: {_pool.ActiveThreads}");
            _pool.Dispose();
            Console.WriteLine("Нажмите любую клавишу для выхода...");
            Console.ReadKey();
        }

        static List<WorkItem> DiscoverTests()
        {
            var workItems = new List<WorkItem>();
            var testClasses = Assembly.GetExecutingAssembly().GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() != null);

            foreach (var type in testClasses)
            {
                var methods = type.GetMethods()
                    .Where(m => m.GetCustomAttribute<TestMethodAttribute>() != null ||
                                m.GetCustomAttributes<TestCaseAttribute>().Any());

                foreach (var method in methods)
                {
                    // Обработка TestCase или обычного метода
                    var cases = method.GetCustomAttributes<TestCaseAttribute>().ToList();
                    var executions = cases.Any() ? cases.Select(c => c.Arguments).ToList() : new List<object[]> { null };

                    foreach (var args in executions)
                    {
                        var timeoutAttr = method.GetCustomAttribute<TestTimeoutAttribute>();
                        int timeout = timeoutAttr?.TimeoutMilliseconds ?? -1;

                        workItems.Add(new WorkItem(() =>
                        {
                            ExecuteTest(type, method, args, timeout);
                        }, method.Name, timeout));
                    }
                }
            }
            return workItems;
        }

        static void RunBatch(List<WorkItem> items)
        {
            foreach (var item in items)
            {
                _pool.QueueUserWorkItem(item);
            }
        }

        static void ExecuteTest(Type classType, MethodInfo method, object[] args, int timeout)
        {
            object instance = Activator.CreateInstance(classType);

            // Поиск Setup/Cleanup
            var setup = classType.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<TestSetupAttribute>() != null);
            var cleanup = classType.GetMethods().FirstOrDefault(m => m.GetCustomAttribute<TestCleanupAttribute>() != null);

            try
            {
                setup?.Invoke(instance, null);

                // Реализация механизма замены зависших потоков:
                // Мы запускаем тест с контролем времени. 
                // Если тест висит долго (CalculateDiet), пул создаст новые потоки для других задач.

                var task = Task.Run(() => {
                    var result = method.Invoke(instance, args);
                    if (result is Task t) t.Wait();
                });

                if (timeout > 0)
                {
                    if (!task.Wait(timeout)) throw new TimeoutException($"Тест превысил {timeout}ms");
                }
                else
                {
                    task.Wait();
                }

                LogResult(method.Name, "PASSED", ConsoleColor.Green);
            }
            catch (Exception ex)
            {
                var inner = ex.InnerException?.InnerException ?? ex.InnerException ?? ex;
                LogResult(method.Name, $"FAILED: {inner.Message}", ConsoleColor.Red);
            }
            finally
            {
                try { cleanup?.Invoke(instance, null); } catch { }
                Interlocked.Increment(ref _testsCompleted);
            }
        }

        static void LogResult(string name, string status, ConsoleColor color)
        {
            lock (_consoleLock)
            {
                Console.Write($"[{DateTime.Now:HH:mm:ss}] [Thread {Thread.CurrentThread.ManagedThreadId:D2}] {name,-30} -> ");
                Console.ForegroundColor = color;
                Console.WriteLine(status);
                Console.ResetColor();
            }
        }
    }
}