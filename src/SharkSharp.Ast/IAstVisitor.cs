namespace SharkSharp.Ast
{
    /// <summary>
    /// Интерфейс посетителя для обхода узлов AST (паттерн Visitor).
    /// </summary>
    public interface IAstVisitor
    {
        void VisitIntegerLiteral(IntegerLiteralExpression node);

        void VisitBinary(BinaryExpression node);

        void VisitUnary(UnaryExpression node);

        void VisitFunctionCall(FunctionCallExpression node);

        void VisitVariableReference(VariableReferenceExpression node);

        void VisitAssignmentExpression(AssignmentExpression node);

        void VisitExpressionStatement(ExpressionStatement node);

        void VisitPrintStatement(PrintStatement node);

        void VisitReturn(ReturnStatement node);

        void VisitVariableStatement(VariableStatement node);

        void VisitAssignmentStatement(AssignmentStatement node);

        void VisitBlock(BlockStatement node);

        void VisitMainFunction(MainFunctionDeclaration node);

        void VisitFunctionDeclaration(FunctionDeclaration node);

        void VisitParameter(Parameter node);

        void VisitVariableDeclaration(VariableDeclaration node);

        void VisitProgram(ProgramNode node);
    }
}