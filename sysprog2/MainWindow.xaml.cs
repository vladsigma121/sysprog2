using System;
using System.Collections.Generic;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace sysprog2
{
    public partial class MainWindow : Window
    {
        private Queue<string> queue = new Queue<string>();
        private object lockObject = new object();
        private volatile bool isRunning = false;

        private Thread producerThread;
        private Thread consumerThread;

        private int itemsProduced = 0;
        private int itemsConsumed = 0;
        private int maxQueueSize = 0;

        public MainWindow()
        {
            InitializeComponent();
        }

        private void btnStart_Click(object sender, RoutedEventArgs e)
        {
            if (isRunning) return;

            isRunning = true;
            itemsProduced = 0;
            itemsConsumed = 0;
            maxQueueSize = 0;
            queue.Clear();

            txtLog.Text = "=== ЗАПУСК ПОТОКОВ ===\n";

            producerThread = new Thread(ProducerWork);
            producerThread.IsBackground = true;
            producerThread.Start();

            consumerThread = new Thread(ConsumerWork);
            consumerThread.IsBackground = true;
            consumerThread.Start();

            txtStatus.Text = "Потоки запущены...";
            UpdateStats();
        }

        private void btnStop_Click(object sender, RoutedEventArgs e)
        {
            isRunning = false;

            lock (lockObject)
            {
                Monitor.PulseAll(lockObject);
            }

            txtStatus.Text = "Остановка потоков...";
            AddLog("=== ОСТАНОВКА ПОТОКОВ ===");
        }

        private void ProducerWork()
        {
            int itemId = 1;

            while (isRunning)
            {
                try
                {
                    lock (lockObject)
                    {
                        string item = $"Элемент #{itemId} (Время: {DateTime.Now:HH:mm:ss})";
                        queue.Enqueue(item);
                        itemsProduced++;

                        if (queue.Count > maxQueueSize)
                            maxQueueSize = queue.Count;

                        Monitor.Pulse(lockObject);

                        AddLog($"✓ ПРОИЗВОДИТЕЛЬ: создал {item}");
                        UpdateStats();
                    }

                    itemId++;
                    Thread.Sleep(500);
                }
                catch (ThreadInterruptedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    AddLog($"ОШИБКА ПРОИЗВОДИТЕЛЯ: {ex.Message}");
                }
            }

            AddLog("ПРОИЗВОДИТЕЛЬ: завершил работу");
        }

        private void ConsumerWork()
        {
            while (isRunning)
            {
                try
                {
                    string item = null;

                    lock (lockObject)
                    {
                        while (queue.Count == 0 && isRunning)
                        {
                            AddLog("ПОТРЕБИТЕЛЬ: ждет элементы...");
                            Monitor.Wait(lockObject, 1000);
                        }

                        if (queue.Count > 0)
                        {
                            item = queue.Dequeue();
                            itemsConsumed++;
                        }
                    }

                    if (item != null)
                    {
                        AddLog($"➜ ПОТРЕБИТЕЛЬ: обрабатывает {item}");
                        Thread.Sleep(1000);

                        AddLog($"✓ ПОТРЕБИТЕЛЬ: завершил обработку {item}");
                        UpdateStats();
                    }
                }
                catch (ThreadInterruptedException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    AddLog($"ОШИБКА ПОТРЕБИТЕЛЯ: {ex.Message}");
                }
            }

            AddLog("ПОТРЕБИТЕЛЬ: завершил работу");
        }

        private void AddLog(string message)
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                txtLog.Text += $"{DateTime.Now:HH:mm:ss} - {message}\n";
                txtLog.ScrollToEnd();
            }), DispatcherPriority.Normal);
        }

        private void UpdateStats()
        {
            Dispatcher.BeginInvoke(new Action(() =>
            {
                txtProducerStats.Text = $"Произведено элементов: {itemsProduced}";
                txtConsumerStats.Text = $"Обработано элементов: {itemsConsumed}";
                txtQueueStats.Text = $"Текущий размер очереди: {queue.Count} | Максимальный: {maxQueueSize}";

                progressProducer.Value = itemsProduced % 100;
                progressConsumer.Value = itemsConsumed % 100;

                if (!isRunning && producerThread != null && !producerThread.IsAlive &&
                    consumerThread != null && !consumerThread.IsAlive)
                {
                    txtStatus.Text = "Потоки остановлены";
                }
            }), DispatcherPriority.Normal);
        }

        protected override void OnClosed(EventArgs e)
        {
            isRunning = false;

            if (producerThread != null && producerThread.IsAlive)
            {
                producerThread.Interrupt();
            }

            if (consumerThread != null && consumerThread.IsAlive)
            {
                consumerThread.Interrupt();
            }

            base.OnClosed(e);
        }
    }
}