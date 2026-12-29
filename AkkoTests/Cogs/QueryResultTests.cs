using AkkoCog.DangerousCommands.DangerousCommands.Services;
using System.Linq;
using Xunit;

namespace AkkoTests.Cogs;

public sealed class QueryResultTests
{
    [Theory]
    [InlineData("| id |\n------")]
    [InlineData("| id |\n------\n1", "1")]
    [InlineData("| id |\n------\n1\n2\n3", "1", "2", "3")]
    [InlineData("| id |\n------\n1\n\n", "1", "", "")]          // Last rows are empty
    [InlineData("| id |\n------\na\nb\n3", "a\r\nb", "3")]
    internal void SingleColumnTest(string expected, params string[] values)
        => Assert.Equal(expected, Create(["id"], values.Select(x => new string[] { x }).ToArray()).ToTable());

    [Fact]
    internal void MultipleColumnsWithNoRowsTest()
        => Assert.Equal("| id | name |\n-------------", Create(["id", "name"]).ToTable());

    [Fact]
    internal void MultipleColumnsWithOneRowTest()
        => Assert.Equal("| id | name |\n-------------\n| 1  | a    |", Create(["id", "name"], ["1", "a"]).ToTable());

    [Fact]
    internal void MultipleColumnsWithManyRowsTest()
    {
        Assert.Equal(
            """
            | id | name   |
            ---------------
            | 1  | long a |
            | 2  | b      |
            |    |        |
            """.Replace("\r", string.Empty),
            Create(["id", "name"], ["1", "long a"], ["2", "b"], ["", ""]).ToTable()
        );
    }

    [Fact]
    internal void LineBreaksKeepColumnsAlignedTest()
    {
        var result = Create(["text", "id"], ["a\nb", "1"], ["c", "2"]);

        Assert.Equal(2, result.Rows.Count);
        Assert.Equal(
            """
            | text | id |
            -------------
            | a    | 1  |
            | b    |    |
            | c    | 2  |
            """.Replace("\r", string.Empty),
            result.ToTable()
        );
    }

    [Fact]
    internal void LongResultsAreNotTruncatedTest()
    {
        var rows = Enumerable.Range(0, 5000).Select(x => new string[] { x.ToString(), "value" }).ToArray();
        Assert.Equal(5002, Create(["id", "name"], rows).ToTable().Split('\n').Length);
    }

    private static QueryResult Create(string[] columns, params string[][] rows)
        => new(columns, rows, 0);
}
