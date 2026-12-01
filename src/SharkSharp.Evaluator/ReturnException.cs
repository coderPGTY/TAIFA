namespace SharkSharp.Evaluator
{
    using System;
    using System.Diagnostics.CodeAnalysis;

    /// <summary>
    /// Исключение, используемое для реализации return.
    /// Переносит возвращаемое значение из глубины стека вызовов.
    /// </summary>
    [SuppressMessage(
        "Roslynator",
        "RCS1194:Implement exception constructors",
        Justification = "Внутреннее исключение для управления потоком выполнения.")]
    internal sealed class ReturnException : Exception
    {
        public ReturnException(long? value)
        {
            this.Value = value;
        }

        public long? Value { get; }
    }
}