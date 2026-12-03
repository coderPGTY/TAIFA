namespace SharkSharp.Evaluator
{
    /// <summary>
    /// Константы имён встроенных функций.
    /// Единое место для всех "магических строк" встроенных функций.
    /// </summary>
    internal static class Builtins
    {
        public const string ReadInt = "readInt";
        public const string Abs = "abs";
        public const string Min = "min";
        public const string Max = "max";

        public static bool IsBuiltin(string name)
        {
            return name is ReadInt or Abs or Min or Max;
        }
    }
}