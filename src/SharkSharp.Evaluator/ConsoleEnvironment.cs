namespace SharkSharp.Evaluator
{
    using System;

    /// <summary>
    /// Реализация IEnvironment, использующая стандартный ввод-вывод консоли.
    /// </summary>
    public class ConsoleEnvironment : IEnvironment
    {
        public void WriteLine(long value)
        {
            Console.WriteLine(value);
        }

        public string? ReadLine()
        {
            return Console.ReadLine();
        }
    }
}