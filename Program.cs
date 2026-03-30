using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Threading.Tasks;
using MySimpleTestFramework;

namespace TestRunnerApp
{
    class Program
    {
        // КОНФИГУРАЦИЯ : Максимальное количество параллельных тестов
        private const int MaxDegreeOfParallelism = 4;

        // Объект-замок для синхронизации вывода в консоль
        private static readonly object _consoleLock = new object();

        static async Task Main(string[] args)
        {
            Console.WriteLine("=== MULTITHREADED TEST RUNNER (LR 2) ===\n");

            // Запуск в один поток (Последовательно)
            Console.WriteLine("--- RUNNING SEQUENTIALLY ---");
            long seqTime = await RunTestsAsync(runInParallel: false);

            // Запуск в несколько потоков (Параллельно)
            Console.WriteLine("\n--- RUNNING IN PARALLEL ---");
            long parTime = await RunTestsAsync(runInParallel: true);

            // Сравнение эффективности
            Console.WriteLine("\n======================================");
            Console.WriteLine("        PERFORMANCE COMPARISON        ");
            Console.WriteLine("======================================");
            Console.WriteLine($"Sequential Time: {seqTime} ms");
            Console.WriteLine($"Parallel Time:   {parTime} ms");

            if (parTime < seqTime)
            {
                Console.ForegroundColor = ConsoleColor.Green;
                Console.WriteLine($"\nSUCCESS: Parallel execution was faster by {seqTime - parTime} ms!");
            }
            Console.ResetColor();

            Console.WriteLine("\nPress any key to exit...");
            Console.ReadKey();
        }

        // Главный метод выполнения тестов. Принимает флаг: распараллеливать или нет.
        static async Task<long> RunTestsAsync(bool runInParallel)
        {
            var testAssembly = Assembly.GetExecutingAssembly();
            var testClasses = testAssembly.GetTypes().Where(t => t.GetCustomAttribute<TestClassAttribute>() != null).ToList();

            var stopwatch = Stopwatch.StartNew(); // Запускаем секундомер
            var allTestTasks = new List<Task>();  // Список задач-тестов

            // Семафор: сколько потоков пускать одновременно (1 или MaxDegreeOfParallelism)
            var semaphore = new SemaphoreSlim(runInParallel ? MaxDegreeOfParallelism : 1);

            int totalPassed = 0, totalFailed = 0, totalTimedOut = 0;

            foreach (var classType in testClasses)
            {
                var methods = classType.GetMethods();
                var setupMethod = methods.FirstOrDefault(m => m.GetCustomAttribute<TestSetupAttribute>() != null);
                var cleanupMethod = methods.FirstOrDefault(m => m.GetCustomAttribute<TestCleanupAttribute>() != null);

                var testMethods = methods.Where(m => m.GetCustomAttribute<TestMethodAttribute>() != null || m.GetCustomAttributes<TestCaseAttribute>().Any()).ToList();

                foreach (var method in testMethods)
                {
                    var executions = new List<object[]>();
                    var testCases = method.GetCustomAttributes<TestCaseAttribute>().ToList();
                    if (testCases.Any()) foreach (var tc in testCases) executions.Add(tc.Arguments);
                    else executions.Add(null);

                    foreach (var argsData in executions)
                    {
                        // МАГИЯ МНОГОПОТОЧНОСТИ: Оборачиваем каждый тест в отдельную задачу
                        allTestTasks.Add(Task.Run(async () =>
                        {
                            // 1. Ждем очереди в семафоре
                            await semaphore.WaitAsync();

                            int threadId = Environment.CurrentManagedThreadId;
                            bool isPassed = true;
                            bool isTimedOut = false;
                            string errorMsg = "";

                            object testInstance = Activator.CreateInstance(classType);

                            try
                            {
                                // Читаем атрибут тайм-аута
                                var timeoutAttr = method.GetCustomAttribute<TestTimeoutAttribute>();
                                int timeoutMs = timeoutAttr?.TimeoutMilliseconds ?? Timeout.Infinite;

                                // 2. ЗАДАЧА ВЫПОЛНЕНИЯ ТЕСТА (Setup -> Act -> Cleanup)
                                Task executionTask = Task.Run(async () =>
                                {
                                    setupMethod?.Invoke(testInstance, null);

                                    object result = method.Invoke(testInstance, argsData);
                                    if (result is Task t) await t; // Ждем async тесты

                                    try { cleanupMethod?.Invoke(testInstance, null); } catch { }
                                });

                                // 3. ЛОГИКА ТАЙМ-АУТА (Гонка задач)
                                if (timeoutMs != Timeout.Infinite)
                                {
                                    Task timeoutTask = Task.Delay(timeoutMs); // Задача-таймер

                                    // Ждем ту задачу, которая завершится первой
                                    Task firstCompleted = await Task.WhenAny(executionTask, timeoutTask);

                                    if (firstCompleted == timeoutTask)
                                    {
                                        isTimedOut = true;
                                        throw new TimeoutException($"Exceeded {timeoutMs}ms limit.");
                                    }
                                }
                                else
                                {
                                    // Если тайм-аута нет, просто ждем завершения теста
                                    await executionTask;
                                }
                            }
                            catch (Exception ex)
                            {
                                isPassed = false;
                                Exception realEx = ex.InnerException?.InnerException ?? ex.InnerException ?? ex;
                                errorMsg = realEx.Message;
                            }
                            finally
                            {
                                semaphore.Release(); // Освобождаем место для следующего теста

                                // 4. СИНХРОНИЗАЦИЯ ВЫВОДА
                                lock (_consoleLock)
                                {
                                    string testName = method.Name + (argsData != null ? $"[{string.Join(",", argsData)}]" : "");
                                    Console.Write($"[Thread {threadId:D2}] {testName,-35} -> ");

                                    if (isTimedOut)
                                    {
                                        totalTimedOut++;
                                        Console.ForegroundColor = ConsoleColor.Yellow;
                                        Console.WriteLine("TIMEOUT: " + errorMsg);
                                    }
                                    else if (isPassed)
                                    {
                                        totalPassed++;
                                        Console.ForegroundColor = ConsoleColor.Green;
                                        Console.WriteLine("PASSED");
                                    }
                                    else
                                    {
                                        totalFailed++;
                                        Console.ForegroundColor = ConsoleColor.Red;
                                        Console.WriteLine("FAILED: " + errorMsg);
                                    }
                                    Console.ResetColor();
                                }
                            }
                        }));
                    }
                }
            }

            await Task.WhenAll(allTestTasks);
            stopwatch.Stop();

            lock (_consoleLock)
            {
                Console.WriteLine($"--- Result: {totalPassed} Passed, {totalFailed} Failed, {totalTimedOut} Timed Out. ---");
            }

            return stopwatch.ElapsedMilliseconds;
        }
    }
}