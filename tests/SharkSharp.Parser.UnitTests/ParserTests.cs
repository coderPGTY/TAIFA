namespace SharkSharp.Parser.UnitTests
{
    using System;
    using System.Collections.Generic;

    using SharkSharp.Ast;
    using SharkSharp.Lexer;
    using Xunit;

    public class ParserTests
    {
        public static TheoryData<string, Type> ValidProgramData => new TheoryData<string, Type>
        {
            { "func main() { 42; }", typeof(IntegerLiteralExpression) },
            { "func main() { 10 + 2 * 3; }", typeof(BinaryExpression) },
            { "func main() { -5; }", typeof(UnaryExpression) },
            { "func main() { 10 - 3; }", typeof(BinaryExpression) },
            { "func main() { (2 + 3) * 4; }", typeof(BinaryExpression) },
            { "func main() { 7 / 2; }", typeof(BinaryExpression) },
            { "func main() { -7 % 2; }", typeof(BinaryExpression) },
            { "func main() { abs(-10); }", typeof(FunctionCallExpression) },
            { "func main() { min(5, 10); }", typeof(FunctionCallExpression) },
            { "func main() { max(5, 10); }", typeof(FunctionCallExpression) },
            { "func main() { 10 + 7 * (2 * 3 + 4) + 5 + -5; }", typeof(BinaryExpression) },
            { "func main() { 9223372036854775807; }", typeof(IntegerLiteralExpression) },
        };

        public static TheoryData<string, string> ErrorProgramData => new TheoryData<string, string>
        {
            { "func main() { 42 }", "Ожидался токен Semicolon" },
            { "func test() { }", "Ожидался токен Func, но встречен Eof" },
            { "func main() { ( }", "Ожидалось число, скобка или идентификатор" },
        };

        [Theory]
        [MemberData(nameof(ValidProgramData))]
        public void ParseProgram_ValidExpressions_BuildsCorrectAst(string source, Type expectedExpressionType)
        {
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);

            ProgramNode ast = parser.ParseProgram();

            Assert.NotNull(ast);
            Assert.IsType<MainFunctionDeclaration>(ast.MainFunction);
            BlockStatement block = ast.MainFunction.Body;
            Assert.Single(block.Statements);

            Statement statement = block.Statements[0];
            ExpressionStatement exprStmt = Assert.IsType<ExpressionStatement>(statement);
            Assert.IsType(expectedExpressionType, exprStmt.Expression);
        }

        [Fact]
        public void ParseProgram_PrintStatement_BuildsPrintNode()
        {
            string source = "func main() { print(42); }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);

            ProgramNode ast = parser.ParseProgram();

            Statement statement = ast.MainFunction.Body.Statements[0];
            Assert.IsType<PrintStatement>(statement);
        }

        [Fact]
        public void ParseProgram_MultiplicativeHasHigherPriorityThanAdditive()
        {
            string source = "func main() { 10 + 2 * 3; }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);

            ProgramNode ast = parser.ParseProgram();
            ExpressionStatement exprStmt = Assert.IsType<ExpressionStatement>(ast.MainFunction.Body.Statements[0]);
            BinaryExpression root = Assert.IsType<BinaryExpression>(exprStmt.Expression);

            Assert.Equal(TokenType.Plus, root.Operator);
            Assert.IsType<IntegerLiteralExpression>(root.Left);
            Assert.IsType<BinaryExpression>(root.Right);

            BinaryExpression right = Assert.IsType<BinaryExpression>(root.Right);
            Assert.Equal(TokenType.Star, right.Operator);
        }

        [Fact]
        public void ParseProgram_SubtractionIsLeftAssociative()
        {
            string source = "func main() { 10 - 3 - 2; }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);

            ProgramNode ast = parser.ParseProgram();
            ExpressionStatement exprStmt = Assert.IsType<ExpressionStatement>(ast.MainFunction.Body.Statements[0]);
            BinaryExpression root = Assert.IsType<BinaryExpression>(exprStmt.Expression);

            Assert.Equal(TokenType.Minus, root.Operator);
            Assert.IsType<BinaryExpression>(root.Left);
            Assert.IsType<IntegerLiteralExpression>(root.Right);
        }

        [Fact]
        public void ParseProgram_EmptyBlock_BuildsEmptyBody()
        {
            string source = "func main() { }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);

            ProgramNode ast = parser.ParseProgram();
            Assert.Empty(ast.MainFunction.Body.Statements);
        }

        [Fact]
        public void ParseProgram_MultipleStatements_BuildsAllNodes()
        {
            string source = "func main() { 1; 2; print(3); }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);

            ProgramNode ast = parser.ParseProgram();
            Assert.Equal(3, ast.MainFunction.Body.Statements.Count);
            Assert.IsType<ExpressionStatement>(ast.MainFunction.Body.Statements[0]);
            Assert.IsType<ExpressionStatement>(ast.MainFunction.Body.Statements[1]);
            Assert.IsType<PrintStatement>(ast.MainFunction.Body.Statements[2]);
        }

        [Fact]
        public void ParseProgram_VariableDeclaration_BuildsVariableNode()
        {
            string source = "let x: int = 42; func main() { }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            Assert.Single(ast.Declarations);
            Assert.IsType<VariableDeclaration>(ast.Declarations[0]);
        }

        [Fact]
        public void ParseProgram_FunctionDeclaration_BuildsFunctionNode()
        {
            string source = "func add(a: int, b: int): int { return a + b; } func main() { }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            Assert.Single(ast.Declarations);
            FunctionDeclaration func = Assert.IsType<FunctionDeclaration>(ast.Declarations[0]);
            Assert.Equal("add", func.Name);
            Assert.Equal(2, func.Parameters.Count);
        }

        [Fact]
        public void ParseProgram_AssignmentStatement_BuildsAssignmentNode()
        {
            string source = "func main() { let x: int = 0; x = 42; }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            Statement second = ast.MainFunction.Body.Statements[1];
            Assert.IsType<AssignmentStatement>(second);
        }

        [Fact]
        public void ParseProgram_ReturnStatement_BuildsReturnNode()
        {
            string source = "func main() { return 42; }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            Assert.IsType<ReturnStatement>(ast.MainFunction.Body.Statements[0]);
        }

        [Fact]
        public void ParseProgram_VariableReference_BuildsVariableReferenceNode()
        {
            string source = "func main() { let x: int = 5; print(x); }";
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);
            ProgramNode ast = parser.ParseProgram();
            PrintStatement print = Assert.IsType<PrintStatement>(ast.MainFunction.Body.Statements[1]);
            Assert.IsType<VariableReferenceExpression>(print.Expression);
        }

        [Theory]
        [MemberData(nameof(ErrorProgramData))]
        public void ParseProgram_InvalidInput_ThrowsParseException(string source, string expectedMessagePart)
        {
            Lexer lexer = new Lexer(source);
            List<Token> tokens = lexer.Tokenize();
            Parser parser = new Parser(tokens);

            ParseException exception = Assert.Throws<ParseException>(() => parser.ParseProgram());
            Assert.Contains(expectedMessagePart, exception.Message);
        }

        [Fact]
        public void ParseException_PositionConstructor_FormatsMessage()
        {
            SourcePosition position = new SourcePosition(5, 10);
            ParseException exception = new ParseException("error", position);
            Assert.Contains("error", exception.Message);
            Assert.Contains("5", exception.Message);
            Assert.Contains("10", exception.Message);
            Assert.Equal(5, exception.Position.Line);
            Assert.Equal(10, exception.Position.Column);
        }
    }
}