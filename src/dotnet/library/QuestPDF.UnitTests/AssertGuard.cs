using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using NUnit.Framework;
using QuestPDF.Helpers;

namespace QuestPDF.UnitTests;

/// <summary>
/// Verifies that a public method checks its numeric argument with the corresponding <see cref="Guard"/> method.
/// Each assertion covers both the rejected and the accepted values.
/// </summary>
/// <remarks>
/// The lambda runs once for each value. Containers accept only one child, so create them inside the lambda,
/// for example <c>x => EmptyContainer.Create().Padding(x)</c>.
/// </remarks>
internal static class AssertGuard
{
    private static readonly float[] NotFiniteValues = [float.NaN, float.PositiveInfinity, float.NegativeInfinity];
    private static readonly float[] NegativeValues = [float.MinValue, -1, -float.Epsilon];
    private static readonly float[] ZeroValues = [-0f, 0f];
    private static readonly float[] PositiveValues = [float.Epsilon, 1, float.MaxValue];

    public static void Finite(Expression<Action<float>> call)
    {
        Verify(call,
            accepted: [..NegativeValues, ..ZeroValues, ..PositiveValues],
            (NotFiniteValues, "must be a finite number."));
    }

    /// <param name="allowInfinity">Set to true when the tested method accepts the positive infinity, for example as no limit.</param>
    public static void NotNegative(Expression<Action<float>> call, bool allowInfinity = false)
    {
        if (allowInfinity)
        {
            Verify(call,
                accepted: [..ZeroValues, ..PositiveValues, float.PositiveInfinity],
                ([float.NaN], "must be a number."),
                ([float.NegativeInfinity, ..NegativeValues], "cannot be negative."));
        }
        else
        {
            Verify(call,
                accepted: [..ZeroValues, ..PositiveValues],
                (NotFiniteValues, "must be a finite number."),
                (NegativeValues, "cannot be negative."));
        }
    }

    public static void Positive(Expression<Action<float>> call)
    {
        Verify(call,
            accepted: PositiveValues,
            (NotFiniteValues, "must be a finite number."),
            ([..NegativeValues, ..ZeroValues], "must be greater than zero."));
    }

    public static void NotZero(Expression<Action<float>> call)
    {
        Verify(call,
            accepted: [..NegativeValues, ..PositiveValues],
            (NotFiniteValues, "must be a finite number."),
            (ZeroValues, "cannot be zero."));
    }

    private static void Verify(Expression<Action<float>> expression, float[] accepted, params (float[] Values, string Message)[] rejected)
    {
        var (method, parameter) = FindTestedArgument(expression);
        var call = expression.Compile();

        using (Assert.EnterMultipleScope())
        {
            foreach (var value in accepted)
                Assert.That(() => call(value), Throws.Nothing, $"{method}({value}) should be accepted");

            foreach (var (values, message) in rejected)
            {
                foreach (var value in values)
                {
                    var expectedException = Throws.TypeOf<ArgumentOutOfRangeException>()
                        .With.Message.StartsWith($"The {method} value {message}")
                        .And.Property(nameof(ArgumentOutOfRangeException.ParamName)).EqualTo(parameter)
                        .And.Property(nameof(ArgumentOutOfRangeException.ActualValue)).EqualTo(value);

                    Assert.That(() => call(value), expectedException, $"{method}({value}) should be rejected");
                }
            }
        }
    }

    /// <summary>
    /// Finds the method that receives the tested value, also when it is called inside a nested lambda.
    /// </summary>
    private static (string Method, string Parameter) FindTestedArgument(Expression<Action<float>> expression)
    {
        var finder = new TestedArgumentFinder(expression.Parameters.Single());
        finder.Visit(expression.Body);

        if (finder.Results.Count != 1)
            throw new ArgumentException($"Exactly one method should receive the tested value directly, but found {finder.Results.Count} in: {expression}");

        return finder.Results.Single();
    }

    private class TestedArgumentFinder(ParameterExpression testedValue) : ExpressionVisitor
    {
        public List<(string Method, string Parameter)> Results { get; } = [];

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            foreach (var (argument, parameter) in node.Arguments.Zip(node.Method.GetParameters()))
            {
                if (IsTestedValue(argument))
                    Results.Add((node.Method.Name, parameter.Name));
            }

            return base.VisitMethodCall(node);
        }

        private bool IsTestedValue(Expression argument)
        {
            // the compiler adds a conversion when the parameter type is different, for example float?
            if (argument is UnaryExpression { NodeType: ExpressionType.Convert } conversion)
                argument = conversion.Operand;

            return argument == testedValue;
        }
    }
}
