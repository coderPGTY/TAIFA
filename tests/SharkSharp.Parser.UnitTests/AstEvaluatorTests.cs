namespace SharkSharp.Parser.UnitTests
{
    using System.Collections.Generic;

    using SharkSharp.Ast;
    using SharkSharp.Evaluator;
    using SharkSharp.Lexer;
    using SharkSharp.Parser;
    using Xunit;

    public class AstEvaluatorTests
    {
        [Fact]
        public void Evaluate_VariableDeclarationAndReference_ProducesCorrectValue()
        {
            string source = "func main() { let x: int = 42; print(x); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 42 }, outputs);
        }

        [Fact]
        public void Evaluate_Assignment_UpdatesVariableValue()
        {
            string source = "func main() { let x: int = 5; x = 10; print(x); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 10 }, outputs);
        }

        [Fact]
        public void Evaluate_ChainedAssignment_AllVariablesGetSameValue()
        {
            string source = "func main() { let a: int = 0; let b: int = 0; let c: int = 0; a = b = c = 42; print(a); print(b); print(c); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 42, 42, 42 }, outputs);
        }

        [Fact]
        public void Evaluate_UserDefinedFunction_ReturnsCorrectValue()
        {
            string source = "func add(a: int, b: int): int { return a + b; } func main() { print(add(3, 4)); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 7 }, outputs);
        }

        [Fact]
        public void Evaluate_FunctionWithoutReturn_ReturnsLastExpression()
        {
            string source = "func square(x: int): int { x * x; } func main() { print(square(5)); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 25 }, outputs);
        }

        [Fact]
        public void Evaluate_GlobalVariable_AccessibleFromFunction()
        {
            string source = "let global_x: int = 100; func get_x(): int { return global_x; } func main() { print(get_x()); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 100 }, outputs);
        }

        [Fact]
        public void Evaluate_NestedFunctionCall_ReadsGlobalVariable()
        {
            string source = "let g: int = 50; func inner(): int { return g; } func outer(): int { return inner(); } func main() { print(outer()); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 50 }, outputs);
        }

        [Fact]
        public void Evaluate_FunctionArgumentsEvaluatedLeftToRight()
        {
            string source = "func subtract(a: int, b: int): int { return a - b; } func main() { print(subtract(10, 3)); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 7 }, outputs);
        }

        [Fact]
        public void Evaluate_FunctionWithMultipleExpressions_ReturnsLastValue()
        {
            string source = "func calculate(): int { 10; 20; 30; } func main() { print(calculate() + 5); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 35 }, outputs);
        }

        [Fact]
        public void Evaluate_EmptyFunction_ReturnsZero()
        {
            string source = "func empty(): int { } func main() { print(empty()); }";
            List<long> outputs = EvaluateProgramOutputs(source);
            Assert.Equal(new List<long> { 0 }, outputs);
        }

        [Fact]
        public void Evaluate_UndefinedVariable_ThrowsParseException()
        {
            string source = "func main() { print(unknown_var); }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            FakeEnvironment env = new FakeEnvironment(new List<string>());
            AstEvaluator evaluator = new AstEvaluator(env);

            ParseException exception = Assert.Throws<ParseException>(() => evaluator.Evaluate(ast));
            Assert.Contains("unknown_var", exception.Message);
        }

        [Fact]
        public void Evaluate_AssignToUndefinedVariable_ThrowsParseException()
        {
            string source = "func main() { unknown_var = 42; }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            FakeEnvironment env = new FakeEnvironment(new List<string>());
            AstEvaluator evaluator = new AstEvaluator(env);

            ParseException exception = Assert.Throws<ParseException>(() => evaluator.Evaluate(ast));
            Assert.Contains("unknown_var", exception.Message);
        }

        [Fact]
        public void Evaluate_WrongArgumentCount_ThrowsParseException()
        {
            string source = "func add(a: int, b: int): int { return a + b; } func main() { print(add(1)); }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            FakeEnvironment env = new FakeEnvironment(new List<string>());
            AstEvaluator evaluator = new AstEvaluator(env);

            ParseException exception = Assert.Throws<ParseException>(() => evaluator.Evaluate(ast));
            Assert.Contains("add", exception.Message);
        }

        [Fact]
        public void Evaluate_UnknownFunction_ThrowsParseException()
        {
            string source = "func main() { print(unknown_func()); }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            FakeEnvironment env = new FakeEnvironment(new List<string>());
            AstEvaluator evaluator = new AstEvaluator(env);

            ParseException exception = Assert.Throws<ParseException>(() => evaluator.Evaluate(ast));
            Assert.Contains("unknown_func", exception.Message);
        }

        [Fact]
        public void Evaluate_ReadIntWithInvalidInput_ThrowsParseException()
        {
            string source = "func main() { let x: int = readInt(); print(x); }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            FakeEnvironment env = new FakeEnvironment(new List<string> { "not_a_number" });
            AstEvaluator evaluator = new AstEvaluator(env);

            Assert.Throws<ParseException>(() => evaluator.Evaluate(ast));
        }

        private static long EvaluateProgram(string source, List<string>? inputs = null)
        {
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            FakeEnvironment env = new FakeEnvironment(inputs ?? new List<string>());
            AstEvaluator evaluator = new AstEvaluator(env);
            return evaluator.Evaluate(ast);
        }

        private static List<long> EvaluateProgramOutputs(string source, List<string>? inputs = null)
        {
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            FakeEnvironment env = new FakeEnvironment(inputs ?? new List<string>());
            AstEvaluator evaluator = new AstEvaluator(env);
            evaluator.Evaluate(ast);
            return env.Outputs;
        }
    }
}