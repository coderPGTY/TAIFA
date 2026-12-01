namespace SharkSharp.Evaluator
{
    using System;
    using System.Collections.Generic;

    using SharkSharp.Ast;
    using SharkSharp.Lexer;
    using SharkSharp.Parser;

    /// <summary>
    /// Интерпретатор AST, выполняющий вычисления стековым методом.
    /// Делегирует ввод-вывод через интерфейс IEnvironment.
    /// Поддерживает переменные, функции и лексические области видимости.
    /// </summary>
    public class AstEvaluator : IAstVisitor
    {
        private readonly Stack<long> stack;
        private readonly IEnvironment env;
        private readonly Scope globalScope;
        private Scope currentScope;

        public AstEvaluator(IEnvironment env)
        {
            this.stack = new Stack<long>();
            this.env = env;
            this.globalScope = new Scope();
            this.currentScope = this.globalScope;
        }

        /// <summary>
        /// Запускает выполнение программы и возвращает результат последнего выражения.
        /// </summary>
        public long Evaluate(ProgramNode program)
        {
            program.Accept(this);
            return this.stack.Count > 0 ? this.stack.Pop() : 0;
        }

        public void VisitIntegerLiteral(IntegerLiteralExpression node)
        {
            this.stack.Push(node.Value);
        }

        public void VisitBinary(BinaryExpression node)
        {
            node.Left.Accept(this);
            node.Right.Accept(this);
            long right = this.stack.Pop();
            long left = this.stack.Pop();
            this.stack.Push(CheckedArithmetic(left, right, node.Operator));
        }

        public void VisitUnary(UnaryExpression node)
        {
            node.Operand.Accept(this);
            long value = this.stack.Pop();
            try
            {
                this.stack.Push(checked(-value));
            }
            catch (OverflowException)
            {
                throw new ParseException("Результат арифметической операции вне диапазона типа int", new SourcePosition(0, 0));
            }
        }

        public void VisitFunctionCall(FunctionCallExpression node)
        {
            List<long> arguments = new List<long>();
            foreach (Expression arg in node.Arguments)
            {
                arg.Accept(this);
                arguments.Add(this.stack.Pop());
            }

            if (IsBuiltinFunction(node.Name))
            {
                long builtinResult = this.EvaluateBuiltin(node.Name, arguments);
                this.stack.Push(builtinResult);
                return;
            }

            FunctionDeclaration? funcDecl = this.currentScope.GetFunction(node.Name);
            if (funcDecl == null)
            {
                throw new ParseException($"Неизвестная функция '{node.Name}'", new SourcePosition(0, 0));
            }

            if (funcDecl.Parameters.Count != arguments.Count)
            {
                throw new ParseException(
                    $"Функция '{node.Name}' ожидает {funcDecl.Parameters.Count} аргументов, получено {arguments.Count}",
                    new SourcePosition(0, 0));
            }

            Scope callScope = new Scope(this.globalScope);
            for (int i = 0; i < funcDecl.Parameters.Count; i++)
            {
                callScope.DefineVariable(funcDecl.Parameters[i].Name, arguments[i]);
            }

            Scope previousScope = this.currentScope;
            this.currentScope = callScope;

            int stackSizeBeforeCall = this.stack.Count;

            try
            {
                funcDecl.Body.Accept(this);
            }
            catch (ReturnException ret)
            {
                this.currentScope = previousScope;

                while (this.stack.Count > stackSizeBeforeCall)
                {
                    this.stack.Pop();
                }

                this.stack.Push(ret.Value ?? 0);
                return;
            }

            this.currentScope = previousScope;

            long result = 0;
            if (this.stack.Count > stackSizeBeforeCall)
            {
                result = this.stack.Pop();
            }

            while (this.stack.Count > stackSizeBeforeCall)
            {
                this.stack.Pop();
            }

            this.stack.Push(result);
        }

        public void VisitVariableReference(VariableReferenceExpression node)
        {
            long value = this.currentScope.GetVariable(node.Name);
            this.stack.Push(value);
        }

        public void VisitAssignmentExpression(AssignmentExpression node)
        {
            node.Value.Accept(this);
            long value = this.stack.Pop();
            this.currentScope.SetVariable(node.Name, value);
            this.stack.Push(value);
        }

        public void VisitExpressionStatement(ExpressionStatement node)
        {
            node.Expression.Accept(this);
        }

        public void VisitPrintStatement(PrintStatement node)
        {
            node.Expression.Accept(this);
            long value = this.stack.Pop();
            this.env.WriteLine(value);
            this.stack.Push(value);
        }

        public void VisitReturn(ReturnStatement node)
        {
            long? value = null;
            if (node.Value != null)
            {
                node.Value.Accept(this);
                value = this.stack.Pop();
            }

            throw new ReturnException(value);
        }

        public void VisitVariableStatement(VariableStatement node)
        {
            node.Initializer.Accept(this);
            long value = this.stack.Pop();
            this.currentScope.DefineVariable(node.Name, value);
        }

        public void VisitAssignmentStatement(AssignmentStatement node)
        {
            node.Value.Accept(this);
            long value = this.stack.Pop();
            this.currentScope.SetVariable(node.Name, value);
        }

        public void VisitBlock(BlockStatement node)
        {
            foreach (Statement statement in node.Statements)
            {
                statement.Accept(this);
            }
        }

        public void VisitMainFunction(MainFunctionDeclaration node)
        {
            node.Body.Accept(this);
        }

        public void VisitFunctionDeclaration(FunctionDeclaration node)
        {
            this.globalScope.DefineFunction(node.Name, node);
        }

        public void VisitParameter(Parameter node)
        {
        }

        public void VisitVariableDeclaration(VariableDeclaration node)
        {
            node.Initializer.Accept(this);
            long value = this.stack.Pop();
            this.globalScope.DefineVariable(node.Name, value);
        }

        public void VisitProgram(ProgramNode node)
        {
            foreach (Declaration decl in node.Declarations)
            {
                if (decl is FunctionDeclaration funcDecl)
                {
                    this.globalScope.DefineFunction(funcDecl.Name, funcDecl);
                }
            }

            foreach (Declaration decl in node.Declarations)
            {
                if (decl is VariableDeclaration varDecl)
                {
                    varDecl.Accept(this);
                }
            }

            node.MainFunction.Accept(this);
        }

        private static bool IsBuiltinFunction(string name)
        {
            return name is "readInt" or "abs" or "min" or "max";
        }

        private long EvaluateBuiltin(string functionName, List<long> arguments)
        {
            switch (functionName)
            {
                case "readInt":
                    if (arguments.Count != 0)
                    {
                        throw new ParseException("Функция readInt не принимает аргументов", new SourcePosition(0, 0));
                    }

                    string input = this.env.ReadLine() ?? string.Empty;
                    if (!long.TryParse(input, out long parsedValue))
                    {
                        throw new ParseException("Ошибка ввода: ожидалось целое число", new SourcePosition(0, 0));
                    }

                    return parsedValue;

                case "abs":
                    if (arguments.Count != 1)
                    {
                        throw new ParseException("Функция abs принимает ровно 1 аргумент", new SourcePosition(0, 0));
                    }

                    return Math.Abs(arguments[0]);

                case "min":
                    if (arguments.Count < 2)
                    {
                        throw new ParseException("Функция min принимает минимум 2 аргумента", new SourcePosition(0, 0));
                    }

                    long minVal = arguments[0];
                    for (int i = 1; i < arguments.Count; i++)
                    {
                        minVal = Math.Min(minVal, arguments[i]);
                    }

                    return minVal;

                case "max":
                    if (arguments.Count < 2)
                    {
                        throw new ParseException("Функция max принимает минимум 2 аргумента", new SourcePosition(0, 0));
                    }

                    long maxVal = arguments[0];
                    for (int i = 1; i < arguments.Count; i++)
                    {
                        maxVal = Math.Max(maxVal, arguments[i]);
                    }

                    return maxVal;

                default:
                    throw new ParseException($"Неизвестная функция '{functionName}'", new SourcePosition(0, 0));
            }
        }

        private static long CheckedArithmetic(long left, long right, TokenType operatorType)
        {
            try
            {
                if ((operatorType == TokenType.Slash || operatorType == TokenType.Percent) && right == 0)
                {
                    throw new DivideByZeroException();
                }

                return operatorType switch
                {
                    TokenType.Plus => checked(left + right),
                    TokenType.Minus => checked(left - right),
                    TokenType.Star => checked(left * right),
                    TokenType.Slash => checked(left / right),
                    TokenType.Percent => checked(left % right),
                    _ => throw new ParseException("Неизвестный оператор", new SourcePosition(0, 0)),
                };
            }
            catch (OverflowException)
            {
                throw new ParseException("Результат арифметической операции вне диапазона типа int", new SourcePosition(0, 0));
            }
            catch (DivideByZeroException)
            {
                throw new ParseException("Деление на ноль", new SourcePosition(0, 0));
            }
        }
    }
}