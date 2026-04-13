using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;

namespace MySimpleTestFramework
{
    public class WorkItem
    {
        public Action Action { get; }
        public string Name { get; }
        public DateTime QueuedAt { get; }
        public int TimeoutMs { get; }
        public DateTime? StartedAt { get; set; }

        public WorkItem(Action action, string name, int timeoutMs = Timeout.Infinite)
        {
            Action = action;
            Name = name;
            QueuedAt = DateTime.Now;
            TimeoutMs = timeoutMs;
        }
    }

    public class CustomThreadPool : IDisposable
    {
        private readonly List<Thread> _workers = new List<Thread>();
        private readonly Queue<WorkItem> _taskQueue = new Queue<WorkItem>();
        private readonly object _lock = new object();

        private readonly int _minThreads;
        private readonly int _maxThreads;
        private readonly int _idleTimeoutMs;
        private bool _stopRequested;

        public int ActiveThreads => _workers.Count;
        public int QueueCount { get { lock (_lock) return _taskQueue.Count; } }

        public CustomThreadPool(int minThreads, int maxThreads, int idleTimeoutMs = 5000)
        {
            _minThreads = minThreads;
            _maxThreads = maxThreads;
            _idleTimeoutMs = idleTimeoutMs;

            for (int i = 0; i < _minThreads; i++)
            {
                CreateWorker();
            }

            // Поток-монитор для масштабирования и очистки зависших
            Thread monitor = new Thread(MonitorLoop) { IsBackground = true, Name = "PoolMonitor" };
            monitor.Start();
        }

        private void CreateWorker()
        {
            Thread thread = new Thread(WorkerLoop) { IsBackground = true };
            _workers.Add(thread);
            thread.Start();
            Console.WriteLine($"[Pool] Создан новый поток. Всего: {_workers.Count}");
        }

        public void QueueUserWorkItem(WorkItem item)
        {
            lock (_lock)
            {
                _taskQueue.Enqueue(item);
                Monitor.Pulse(_lock);

                // Динамическое расширение: если очередь растет, а лимит не достигнут
                if (_taskQueue.Count > 2 && _workers.Count < _maxThreads)
                {
                    CreateWorker();
                }
            }
        }

        private void WorkerLoop()
        {
            while (true)
            {
                WorkItem item;
                lock (_lock)
                {
                    while (_taskQueue.Count == 0 && !_stopRequested)
                    {
                        // Адаптивное сжатие: ждем задачу определенное время
                        if (!Monitor.Wait(_lock, _idleTimeoutMs))
                        {
                            // Если вышли по таймауту и потоков больше минимума - завершаем поток
                            if (_workers.Count > _minThreads)
                            {
                                _workers.Remove(Thread.CurrentThread);
                                Console.WriteLine($"[Pool] Поток завершен по простою. Осталось: {_workers.Count}");
                                return;
                            }
                        }
                    }

                    if (_stopRequested) return;
                    item = _taskQueue.Dequeue();
                }

                try
                {
                    item.StartedAt = DateTime.Now;
                    item.Action();
                }
                catch (Exception ex)
                {
                    Console.ForegroundColor = ConsoleColor.DarkRed;
                    Console.WriteLine($"[Pool Error] Ошибка в потоке {Thread.CurrentThread.ManagedThreadId}: {ex.Message}");
                    Console.ResetColor();
                }
                finally
                {
                    item.StartedAt = null;
                }
            }
        }

        private void MonitorLoop()
        {
            while (!_stopRequested)
            {
                Thread.Sleep(1000);
                lock (_lock)
                {
                    // Логирование состояния
                    Console.Title = $"Threads: {ActiveThreads} | Queue: {QueueCount}";

                    // Масштабирование по времени ожидания в очереди
                    if (_taskQueue.Count > 0 && _workers.Count < _maxThreads)
                    {
                        var first = _taskQueue.Peek();
                        if ((DateTime.Now - first.QueuedAt).TotalMilliseconds > 1000)
                        {
                            Console.WriteLine("[Pool] Обнаружено долгое ожидание в очереди!");
                            CreateWorker();
                        }
                    }
                }
            }
        }

        public void Dispose()
        {
            _stopRequested = true;
            lock (_lock) Monitor.PulseAll(_lock);
        }
    }
}