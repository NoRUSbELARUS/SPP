using System;
using System.Collections.Generic;
using System.Threading;

namespace MySimpleTestFramework
{
    // Аргументы для событий пула
    public class PoolEventArgs : EventArgs
    {
        public string Message { get; }
        public int ActiveThreads { get; }
        public int QueueCount { get; }
        public PoolEventArgs(string msg, int threads, int queue)
        {
            Message = msg;
            ActiveThreads = threads;
            QueueCount = queue;
        }
    }

    // Расширенный объект задачи для поддержки фильтрации
    public class WorkItem
    {
        public Action Action { get; }
        public string Name { get; }
        public string Category { get; set; } = "General";
        public int Priority { get; set; } = 0;
        public DateTime QueuedAt { get; }
        public int TimeoutMs { get; }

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

        // События жизненного цикла
        public event EventHandler<PoolEventArgs> OnThreadCreated;
        public event EventHandler<PoolEventArgs> OnThreadDestroyed;
        public event EventHandler<PoolEventArgs> OnTaskStarted;
        public event EventHandler<PoolEventArgs> OnTaskCompleted;

        public int ActiveThreads { get { lock (_lock) return _workers.Count; } }
        public int QueueCount { get { lock (_lock) return _taskQueue.Count; } }

        public CustomThreadPool(int minThreads, int maxThreads, int idleTimeoutMs = 5000)
        {
            _minThreads = minThreads;
            _maxThreads = maxThreads;
            _idleTimeoutMs = idleTimeoutMs;

            for (int i = 0; i < _minThreads; i++) CreateWorker();

            Thread monitor = new Thread(MonitorLoop) { IsBackground = true, Name = "PoolMonitor" };
            monitor.Start();
        }

        private void CreateWorker()
        {
            Thread thread = new Thread(WorkerLoop) { IsBackground = true };
            _workers.Add(thread);
            thread.Start();
            OnThreadCreated?.Invoke(this, new PoolEventArgs("Создан новый поток", _workers.Count, _taskQueue.Count));
        }

        public void QueueUserWorkItem(WorkItem item)
        {
            lock (_lock)
            {
                _taskQueue.Enqueue(item);
                Monitor.Pulse(_lock);

                if (_taskQueue.Count > 2 && _workers.Count < _maxThreads) CreateWorker();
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
                        if (!Monitor.Wait(_lock, _idleTimeoutMs))
                        {
                            if (_workers.Count > _minThreads)
                            {
                                _workers.Remove(Thread.CurrentThread);
                                OnThreadDestroyed?.Invoke(this, new PoolEventArgs("Поток удален по простою", _workers.Count, _taskQueue.Count));
                                return;
                            }
                        }
                    }
                    if (_stopRequested) return;
                    item = _taskQueue.Dequeue();
                }

                OnTaskStarted?.Invoke(this, new PoolEventArgs($"Старт: {item.Name}", ActiveThreads, QueueCount));
                try { item.Action(); }
                catch (Exception ex) { Console.WriteLine($"[Pool Error] {ex.Message}"); }
                finally
                {
                    OnTaskCompleted?.Invoke(this, new PoolEventArgs($"Финиш: {item.Name}", ActiveThreads, QueueCount));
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
                    if (_taskQueue.Count > 0 && _workers.Count < _maxThreads)
                    {
                        var first = _taskQueue.Peek();
                        if ((DateTime.Now - first.QueuedAt).TotalMilliseconds > 1500) CreateWorker();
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