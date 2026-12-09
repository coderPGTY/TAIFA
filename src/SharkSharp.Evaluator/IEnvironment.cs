namespace SharkSharp.Evaluator
{
    /// <summary>
    /// Абстракция ввода-вывода для интерпретатора.
    /// Позволяет подменять консольный ввод-вывод в тестах.
    /// </summary>
    public interface IEnvironment
    {
        /// <summary>
        /// Выводит значение в стандартный вывод.
        /// </summary>
        void WriteLine(long value);

        /// <summary>
        /// Читает строку из стандартного ввода.
        /// </summary>
        string? ReadLine();
    }
}