namespace SharkSharp.Parser
{
    using System.Collections.Generic;

    using SharkSharp.Ast;
    using SharkSharp.Lexer;

    /// <summary>
    /// Парсер языка SharkSharp, строящий абстрактное синтаксическое дерево (AST).
    /// Использует метод рекурсивного спуска.
    /// </summary>
    public class Parser
    {
        private readonly List<Token> tokens;
        private int position;

        public Parser(List<Token> tokens)
        {
            this.tokens = tokens;
            this.position = 0;
        }

        /// <summary>
        /// Разбирает всю программу и возвращает корневой узел AST.
        /// Соответствует правилу EBNF: program
        /// </summary>
        public ProgramNode ParseProgram()
        {
            List<Declaration> declarations = new List<Declaration>();
            while (this.IsAtDeclaration())
            {
                declarations.Add(this.ParseDeclaration());
            }

            MainFunctionDeclaration mainFunc = this.ParseMainFunction();
            this.Match(TokenType.Eof);
            return new ProgramNode(declarations, mainFunc);
        }

        private Declaration ParseDeclaration()
        {
            if (this.Peek().Type == TokenType.Let)
            {
                return this.ParseVariableDeclaration();
            }

            return this.ParseFunctionDeclaration();
        }

        private FunctionDeclaration ParseFunctionDeclaration()
        {
            this.Match(TokenType.Func);
            Token name = this.Match(TokenType.Identifier);
            this.Match(TokenType.LeftParen);

            List<Parameter> parameters = new List<Parameter>();
            if (this.Peek().Type != TokenType.RightParen)
            {
                parameters = this.ParseParameterList();
            }

            this.Match(TokenType.RightParen);

            if (this.Peek().Type == TokenType.Colon)
            {
                this.Advance();
                this.Match(TokenType.Int);
            }

            BlockStatement body = this.ParseBlock();
            return new FunctionDeclaration(name.Lexeme, parameters, body);
        }

        private List<Parameter> ParseParameterList()
        {
            List<Parameter> parameters = new List<Parameter>();
            parameters.Add(this.ParseParameter());
            while (this.Peek().Type == TokenType.Comma)
            {
                this.Advance();
                parameters.Add(this.ParseParameter());
            }

            return parameters;
        }

        private Parameter ParseParameter()
        {
            Token name = this.Match(TokenType.Identifier);
            this.Match(TokenType.Colon);
            this.Match(TokenType.Int);
            return new Parameter(name.Lexeme);
        }

        private VariableDeclaration ParseVariableDeclaration()
        {
            this.Match(TokenType.Let);
            Token name = this.Match(TokenType.Identifier);
            this.Match(TokenType.Colon);
            this.Match(TokenType.Int);
            this.Match(TokenType.Assign);
            Expression initializer = this.ParseExpression();
            this.Match(TokenType.Semicolon);
            return new VariableDeclaration(name.Lexeme, initializer);
        }

        private MainFunctionDeclaration ParseMainFunction()
        {
            this.Match(TokenType.Func);
            Token name = this.Match(TokenType.Identifier);
            if (name.Lexeme != ParserConstants.MainFunctionName)
            {
                throw new ParseException(
                    $"Точкой входа должна быть функция '{ParserConstants.MainFunctionName}'",
                    new SourcePosition(name.Line, name.Column))
                { IsSyntaxError = true };
            }

            this.Match(TokenType.LeftParen);
            this.Match(TokenType.RightParen);
            BlockStatement body = this.ParseBlock();
            return new MainFunctionDeclaration(body);
        }

        private BlockStatement ParseBlock()
        {
            this.Match(TokenType.LeftBrace);
            List<Statement> statements = new List<Statement>();
            while (!this.IsAtEnd() && this.Peek().Type != TokenType.RightBrace)
            {
                statements.Add(this.ParseStatement());
            }

            this.Match(TokenType.RightBrace);
            return new BlockStatement(statements);
        }

        private Statement ParseStatement()
        {
            if (this.Peek().Type == TokenType.Identifier && this.Peek().Lexeme == "print")
            {
                return this.ParsePrintCall();
            }

            if (this.Peek().Type == TokenType.Return)
            {
                return this.ParseReturnStatement();
            }

            if (this.Peek().Type == TokenType.Let)
            {
                return this.ParseLocalVariableStatement();
            }

            if (this.Peek().Type == TokenType.Identifier)
            {
                int savedPosition = this.position;
                this.Advance();
                if (this.Peek().Type == TokenType.Assign)
                {
                    this.position = savedPosition;
                    return this.ParseAssignmentStatement();
                }

                this.position = savedPosition;
            }

            Expression expr = this.ParseExpression();
            this.Match(TokenType.Semicolon);
            return new ExpressionStatement(expr);
        }

        private Statement ParseLocalVariableStatement()
        {
            this.Match(TokenType.Let);
            Token name = this.Match(TokenType.Identifier);
            this.Match(TokenType.Colon);
            this.Match(TokenType.Int);
            this.Match(TokenType.Assign);
            Expression initializer = this.ParseExpression();
            this.Match(TokenType.Semicolon);
            return new VariableStatement(name.Lexeme, initializer);
        }

        private ReturnStatement ParseReturnStatement()
        {
            this.Match(TokenType.Return);
            Expression? value = null;
            if (this.Peek().Type != TokenType.Semicolon)
            {
                value = this.ParseExpression();
            }

            this.Match(TokenType.Semicolon);
            return new ReturnStatement(value);
        }

        private Statement ParseAssignmentStatement()
        {
            Token name = this.Match(TokenType.Identifier);
            this.Match(TokenType.Assign);
            Expression value = this.ParseExpression();
            this.Match(TokenType.Semicolon);
            return new AssignmentStatement(name.Lexeme, value);
        }

        private PrintStatement ParsePrintCall()
        {
            this.Match(TokenType.Identifier);
            this.Match(TokenType.LeftParen);
            Expression expr = this.ParseExpression();
            this.Match(TokenType.RightParen);
            this.Match(TokenType.Semicolon);
            return new PrintStatement(expr);
        }

        private Expression ParseExpression()
        {
            return this.ParseAssignmentExpression();
        }

        private Expression ParseAssignmentExpression()
        {
            Expression left = this.ParseAdditiveExpression();
            if (this.Peek().Type == TokenType.Assign)
            {
                this.Advance();
                Expression right = this.ParseAssignmentExpression();
                if (left is VariableReferenceExpression varRef)
                {
                    return new AssignmentExpression(varRef.Name, right);
                }

                throw new ParseException(
                    "Левая часть присваивания должна быть идентификатором",
                    new SourcePosition(0, 0));
            }

            return left;
        }

        private Expression ParseAdditiveExpression()
        {
            Expression left = this.ParseMultiplicativeExpression();
            while (this.Peek().Type == TokenType.Plus || this.Peek().Type == TokenType.Minus)
            {
                Token op = this.Advance();
                Expression right = this.ParseMultiplicativeExpression();
                left = new BinaryExpression(left, op.Type, right);
            }

            return left;
        }

        private Expression ParseMultiplicativeExpression()
        {
            Expression left = this.ParseUnaryExpression();
            while (this.Peek().Type == TokenType.Star || this.Peek().Type == TokenType.Slash || this.Peek().Type == TokenType.Percent)
            {
                Token op = this.Advance();
                Expression right = this.ParseUnaryExpression();
                left = new BinaryExpression(left, op.Type, right);
            }

            return left;
        }

        private Expression ParseUnaryExpression()
        {
            if (this.Peek().Type == TokenType.Minus)
            {
                Token op = this.Advance();
                Expression operand = this.ParseUnaryExpression();
                return new UnaryExpression(op.Type, operand);
            }

            return this.ParsePrimaryExpression();
        }

        private Expression ParsePrimaryExpression()
        {
            Token current = this.Peek();
            if (current.Type == TokenType.IntegerLiteral)
            {
                this.Advance();
                return new IntegerLiteralExpression(long.Parse(current.Lexeme));
            }

            if (current.Type == TokenType.LeftParen)
            {
                this.Advance();
                Expression expr = this.ParseExpression();
                this.Match(TokenType.RightParen);
                return expr;
            }

            if (current.Type == TokenType.Identifier)
            {
                if (this.position + 1 < this.tokens.Count && this.tokens[this.position + 1].Type == TokenType.LeftParen)
                {
                    return this.ParseFunctionCall();
                }

                this.Advance();
                return new VariableReferenceExpression(current.Lexeme);
            }

            throw new ParseException(
                $"Ожидалось число, скобка или идентификатор, но встречено '{current.Lexeme}'",
                new SourcePosition(current.Line, current.Column))
            { IsSyntaxError = true };
        }

        private FunctionCallExpression ParseFunctionCall()
        {
            Token name = this.Advance();
            this.Match(TokenType.LeftParen);
            List<Expression> arguments = new List<Expression>();
            if (this.Peek().Type != TokenType.RightParen)
            {
                arguments = this.ParseArgumentList();
            }

            this.Match(TokenType.RightParen);
            return new FunctionCallExpression(name.Lexeme, arguments);
        }

        private List<Expression> ParseArgumentList()
        {
            List<Expression> arguments = new List<Expression>();
            arguments.Add(this.ParseExpression());
            while (this.Peek().Type == TokenType.Comma)
            {
                this.Advance();
                arguments.Add(this.ParseExpression());
            }

            return arguments;
        }

        private bool IsAtDeclaration()
        {
            if (this.IsAtEnd())
            {
                return false;
            }

            if (this.Peek().Type == TokenType.Let)
            {
                return true;
            }

            if (this.Peek().Type == TokenType.Func)
            {
                if (this.position + 1 < this.tokens.Count && this.tokens[this.position + 1].Lexeme != ParserConstants.MainFunctionName)
                {
                    return true;
                }
            }

            return false;
        }

        private Token Peek()
        {
            if (this.IsAtEnd())
            {
                return this.tokens[this.tokens.Count - 1];
            }

            return this.tokens[this.position];
        }

        private Token Advance()
        {
            if (!this.IsAtEnd())
            {
                this.position++;
            }

            return this.tokens[this.position - 1];
        }

        private Token Match(TokenType type)
        {
            if (this.Peek().Type == type)
            {
                return this.Advance();
            }

            throw new ParseException(
                $"Ожидался токен {type}, но встречен {this.Peek().Type}",
                new SourcePosition(this.Peek().Line, this.Peek().Column))
            { IsSyntaxError = true };
        }

        private bool IsAtEnd()
        {
            return this.position >= this.tokens.Count || this.tokens[this.position].Type == TokenType.Eof;
        }
    }
}