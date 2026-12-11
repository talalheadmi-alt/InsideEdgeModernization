namespace Acuative.InsideEdge.UnitTests.Infrastructure.Sql;

/// <summary>The SQL comparison hides layout only: anything SQL Server would read differently still differs.</summary>
public sealed class SqlTextTests
{
    [Theory]
    [InlineData("SELECT a, b FROM t WHERE x = @x;", "SELECT\n    a,\n    b\nFROM t\nWHERE x = @x\n;")]
    [InlineData("SELECT COUNT(*) FROM [dbo].[trucks] t ;", "SELECT COUNT(*)\r\nFROM [dbo].[trucks] t;")]
    [InlineData("OUTER APPLY (SELECT TOP (1) e.[id] FROM e ORDER BY e.[id]) a", "OUTER APPLY (\n  SELECT TOP (1) e.[id]\n  FROM e\n  ORDER BY e.[id]\n) a")]
    [InlineData("SELECT 1, 2", "SELECT 1 -- the first\n, 2 /* the second */")]
    [InlineData("SELECT 1", "/* outer /* nested */ still a comment */ SELECT 1")]
    public void Layout_and_comments_do_not_count(string original, string formatted) =>
        Assert.Equal(SqlText.Normalize(original), SqlText.Normalize(formatted));

    [Theory]
    [InlineData("SELECT ', '", "SELECT ','")]
    [InlineData("SELECT ' - '", "SELECT '  -  '")]
    [InlineData("SELECT [a b]", "SELECT [a  b]")]
    [InlineData("SELECT \"a b\"", "SELECT \"a  b\"")]
    [InlineData("SELECT '--x', 1", "SELECT '', 1")]
    [InlineData("SELECT 'it''s /* not a comment */'", "SELECT 'it''s '")]
    [InlineData("WHERE a LIKE @p ESCAPE '\\'", "WHERE a LIKE @p ESCAPE '/'")]
    [InlineData("SELECT a FROM t", "SELECT a FROM u")]
    [InlineData("ORDER BY a ASC", "ORDER BY a DESC")]
    [InlineData("SELECT a = b", "SELECT a=b")]
    public void Literals_identifiers_and_tokens_still_count(string original, string changed) =>
        Assert.NotEqual(SqlText.Normalize(original), SqlText.Normalize(changed));

    [Fact]
    public void A_comment_marker_inside_a_literal_is_text() =>
        Assert.Equal("SELECT '--keep' AS [x--y]", SqlText.Normalize("SELECT  '--keep'  AS  [x--y] -- drop"));
}
