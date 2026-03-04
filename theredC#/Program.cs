using System;
using System.Collections.Generic;
using System.Threading;

namespace Lab1
{
    class Summator
    {
        private readonly int _id;
        private readonly int _step;
        private long _sum = 0;
        private long _count = 0;
        private volatile bool _isRunning = true;
        private static readonly object _consoleLock = new object();
        // Додаємо посилання на лічильник
        private readonly CountdownEvent _countdown;

        public Summator(int id, int step, CountdownEvent countdown)
        {
            _id = id;
            _step = step;
            _countdown = countdown;
        }

        public void Stop() => _isRunning = false;

        public void Run()
        {
            try
            {
                while (_isRunning)
                {
                    _sum += _step;
                    _count++;
                }

                lock (_consoleLock)
                {
                    Console.WriteLine($"[Потік №{_id}] Сума: {_sum} | Крок: {_step} | Кількість доданків: {_count}");
                }
            }
            finally
            {
                // ЗАМІСТЬ Join: Потік сам каже "Я закінчив", зменшуючи лічильник
                _countdown.Signal();
            }
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            while (true)
            {
                Console.WriteLine("\n=== Новий розрахунок ===");
                Console.Write("Вкажіть крок: ");
                if (!int.TryParse(Console.ReadLine(), out int step) || step <= 0) break;

                Console.WriteLine("Вкажіть час роботи (через пробіл):");
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input)) continue;

                string[] timeValues = input.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

                // Створюємо лічильник на кількість введених значень часу
                using (CountdownEvent countdown = new CountdownEvent(timeValues.Length))
                {
                    for (int i = 0; i < timeValues.Length; i++)
                    {
                        if (double.TryParse(timeValues[i], out double seconds))
                        {
                            Summator worker = new Summator(i + 1, step, countdown);
                            new Thread(worker.Run).Start();
                            StartControlTimer(worker, seconds);
                        }
                        else
                        {
                            // Якщо парсинг не вдався, зменшуємо лічильник вручну
                            countdown.Signal();
                        }
                    }

                    // ЗАМІСТЬ Join у циклі: чекаємо сигналу від усіх
                    countdown.Wait();
                }

                Console.WriteLine("\n[OK] Усі завершили. Очікування наступного вводу...");
            }
        }

        static void StartControlTimer(Summator worker, double seconds)
        {
            Thread timer = new Thread(() =>
            {
                Thread.Sleep(TimeSpan.FromSeconds(seconds));
                worker.Stop();
            })
            { IsBackground = true };
            timer.Start();
        }
    }
}