namespace SharkSharp.Evaluator
{
    using System.Collections.Generic;

    using SharkSharp.Ast;
    using SharkSharp.Lexer;
    using SharkSharp.Parser;

    /// <summary>
    /// Область видимости переменных и функций.
    /// Реализует лексические области видимости.
    /// Переменные и функции находятся в разных пространствах имён.
    /// </summary>
    public class Scope
    {
        private readonly Dictionary<string, long> variables = new();
        private readonly Dictionary<string, FunctionDeclaration> functions = new();
        private readonly Scope? parent;

        public Scope(Scope? parent = null)
        {
            this.parent = parent;
        }

        public void DefineVariable(string name, long value)
        {
            if (this.variables.ContainsKey(name))
            {
                throw new ParseException($"Переменная '{name}' уже объявлена в этой области видимости", new SourcePosition(0, 0));
            }

            this.variables[name] = value;
        }

        public long GetVariable(string name)
        {
            if (this.variables.TryGetValue(name, out long value))
            {
                return value;
            }

            if (this.parent != null)
            {
                return this.parent.GetVariable(name);
            }

            throw new ParseException($"Переменная '{name}' не определена", new SourcePosition(0, 0));
        }

        public void SetVariable(string name, long value)
        {
            if (this.variables.ContainsKey(name))
            {
                this.variables[name] = value;
                return;
            }

            if (this.parent != null)
            {
                this.parent.SetVariable(name, value);
                return;
            }

            throw new ParseException($"Переменная '{name}' не определена", new SourcePosition(0, 0));
        }

        public void DefineFunction(string name, FunctionDeclaration function)
        {
            if (this.functions.ContainsKey(name))
            {
                throw new ParseException($"Функция '{name}' уже объявлена", new SourcePosition(0, 0));
            }

            this.functions[name] = function;
        }

        public FunctionDeclaration? GetFunction(string name)
        {
            if (this.functions.TryGetValue(name, out FunctionDeclaration? func))
            {
                return func;
            }

            return this.parent?.GetFunction(name);
        }
    }
}