using System;

namespace CalculatorPattern
{
    // Спільний інтерфейс для обох калькуляторів
    public interface ICalculator
    {
        double Add(double a, double b);
        double Subtract(double a, double b);
        double Multiply(double a, double b);
        double Divide(double a, double b);
    }

    // Клас, що виконує повноцінні обчислення
    public class FullCalculator : ICalculator
    {
        public double Add(double a, double b) => a + b;

        public double Subtract(double a, double b) => a - b;

        public double Multiply(double a, double b) => a * b;

        public double Divide(double a, double b)
        {
            if (b == 0)
                throw new DivideByZeroException("Ділення на нуль!");
            return a / b;
        }
    }

    // Клас-обгортка, що оптимізує базові обчислення за участю нуля
    public class LightCalculator : ICalculator
    {
        private readonly ICalculator _fullCalculator;

        public LightCalculator(ICalculator fullCalculator)
        {
            _fullCalculator = fullCalculator;
        }

        public double Add(double a, double b)
        {
            if (b == 0) return a;      // A + 0 = A
            if (a == 0) return b;      // 0 + A = A

            return _fullCalculator.Add(a, b);
        }

        public double Subtract(double a, double b)
        {
            if (b == 0) return a;      // A - 0 = A
            if (a == 0) return -b;     // 0 - A = -A

            return _fullCalculator.Subtract(a, b);
        }

        public double Multiply(double a, double b)
        {
            if (a == 0 || b == 0) return 0; // A * 0 = 0, 0 * A = 0

            return _fullCalculator.Multiply(a, b);
        }

        public double Divide(double a, double b)
        {
            if (b == 0)                     // A / B = exception, якщо B = 0
                throw new DivideByZeroException("Ділення на нуль заборонено.");

            if (a == 0) return 0;           // A / B = 0, якщо A = 0 і B != 0

            return _fullCalculator.Divide(a, b);
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            ICalculator fullCalc = new FullCalculator();
            ICalculator lightCalc = new LightCalculator(fullCalc);

            Console.WriteLine($"Додавання (5 + 0): {lightCalc.Add(5, 0)}");       // Обробить LightCalculator
            Console.WriteLine($"Додавання (5 + 3): {lightCalc.Add(5, 3)}");       // Делегує до FullCalculator

            Console.WriteLine($"Віднімання (0 - 8): {lightCalc.Subtract(0, 8)}"); // Обробить LightCalculator
            Console.WriteLine($"Множення (9 * 0): {lightCalc.Multiply(9, 0)}");   // Обробить LightCalculator

            Console.WriteLine($"Ділення (0 / 4): {lightCalc.Divide(0, 4)}");      // Обробить LightCalculator

            try
            {
                Console.WriteLine($"Ділення (4 / 0): {lightCalc.Divide(4, 0)}");  // Викличе виняток
            }
            catch (DivideByZeroException e)
            {
                Console.WriteLine($"Помилка: {e.Message}");
            }
        }
    }
}