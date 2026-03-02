using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using MySimpleTestFramework;

namespace TestRunnerApp
{
    class Program
    {
        static async Task Main(string[] args)
        {
            Console.WriteLine("=== Zoo Shop Test Runner ===\n");

            var testAssembly = Assembly.GetExecutingAssembly();

            // Ищем все классы с атрибутом [TestClass]
            var testClasses = testAssembly.GetTypes()
                .Where(t => t.GetCustomAttribute<TestClassAttribute>() != null)
                .ToList();

            int totalTests = 0;
            int passedTests = 0;
            int failedTests = 0;

            foreach (var classType in testClasses)
            {
                var classAttr = classType.GetCustomAttribute<TestClassAttribute>();
                Console.WriteLine($"Running Class: {classType.Name} {(string.IsNullOrEmpty(classAttr.Description) ? "" : $"({classAttr.Description})")}");

                // --- Shared Context Logic ---
                object sharedContext = null;
                bool usesSharedContext = false;

                var interfaceType = classType.GetInterfaces()
                    .FirstOrDefault(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IUseSharedContext<>));

                if (interfaceType != null)
                {
                    usesSharedContext = true;
                    var contextType = interfaceType.GetGenericArguments()[0];
                    sharedContext = Activator.CreateInstance(contextType);
                    ((ISharedContext)sharedContext).Init();
                }

                // Получаем методы
                var methods = classType.GetMethods();
                var setupMethod = methods.FirstOrDefault(m => m.GetCustomAttribute<TestSetupAttribute>() != null);
                var cleanupMethod = methods.FirstOrDefault(m => m.GetCustomAttribute<TestCleanupAttribute>() != null);

                // === ИСПРАВЛЕНИЕ ЗДЕСЬ ===
                // Используем GetCustomAttributes (множественное число) + Any() для TestCase,
                // так как атрибутов TestCase может быть много на одном методе.
                var testMethods = methods.Where(m =>
                    m.GetCustomAttribute<TestMethodAttribute>() != null ||
                    m.GetCustomAttributes<TestCaseAttribute>().Any()
                ).ToList();
                // ==========================

                foreach (var method in testMethods)
                {
                    var executions = new List<object[]>();
                    // Здесь мы уже корректно получали список всех атрибутов
                    var testCases = method.GetCustomAttributes<TestCaseAttribute>().ToList();

                    if (testCases.Any())
                    {
                        foreach (var tc in testCases) executions.Add(tc.Arguments);
                    }
                    else
                    {
                        executions.Add(null);
                    }

                    foreach (var argsData in executions)
                    {
                        totalTests++;
                        Console.Write($"  * Method: {method.Name} ");
                        if (argsData != null) Console.Write($"[{string.Join(", ", argsData)}] ");

                        object testInstance = Activator.CreateInstance(classType);

                        if (usesSharedContext)
                        {
                            method.DeclaringType.GetMethod("SetContext").Invoke(testInstance, new[] { sharedContext });
                        }

                        bool testPassed = true;
                        string errorMessage = "";

                        try
                        {
                            setupMethod?.Invoke(testInstance, null); // Setup

                            object result = method.Invoke(testInstance, argsData); // Run Test

                            if (result is Task task) await task; // Await async
                        }
                        catch (TargetInvocationException ex)
                        {
                            testPassed = false;
                            errorMessage = ex.InnerException?.Message ?? ex.Message;
                        }
                        catch (Exception ex)
                        {
                            testPassed = false;
                            errorMessage = ex.Message;
                        }
                        finally
                        {
                            try { cleanupMethod?.Invoke(testInstance, null); } catch { } // Cleanup
                        }

                        if (testPassed)
                        {
                            passedTests++;
                            Console.ForegroundColor = ConsoleColor.Green;
                            Console.WriteLine("-> PASSED");
                        }
                        else
                        {
                            failedTests++;
                            Console.ForegroundColor = ConsoleColor.Red;
                            Console.WriteLine($"-> FAILED: {errorMessage}");
                        }
                        Console.ResetColor();
                    }
                }

                if (usesSharedContext)
                {
                    ((ISharedContext)sharedContext).Cleanup();
                }

                Console.WriteLine();
            }

            Console.WriteLine("============================");
            Console.WriteLine($"Total: {totalTests}, Passed: {passedTests}, Failed: {failedTests}");
            Console.ReadKey();
        }
    }
}