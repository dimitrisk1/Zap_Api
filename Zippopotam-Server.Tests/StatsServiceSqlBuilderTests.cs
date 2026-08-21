using Xunit;
using Zippopotam.Infrastructure.Persistence;

namespace Zippopotam_Server.Tests;

public class StatsServiceSqlBuilderTests
{
    [Fact]
    public void BuildQuery_WithNoCountryCodes_OmitsWhereClauseAndHasNoParameters()
    {
        var (sql, parameters) = StatsService.BuildQuery(null);

        Assert.DoesNotContain("WHERE", sql);
        Assert.Contains("GROUP BY c.Id, c.Name", sql);
        Assert.Empty(parameters);
    }

    [Fact]
    public void BuildQuery_WithEmptyList_OmitsWhereClauseAndHasNoParameters()
    {
        var (sql, parameters) = StatsService.BuildQuery(Array.Empty<string>());

        Assert.DoesNotContain("WHERE", sql);
        Assert.Empty(parameters);
    }

    [Fact]
    public void BuildQuery_WithCountryCodes_AddsParameterizedWhereClause()
    {
        var (sql, parameters) = StatsService.BuildQuery(new[] { "us", "de" });

        Assert.Contains("WHERE c.TwoLetterCode IN (@code0, @code1)", sql);
        Assert.Equal(2, parameters.Count);
        Assert.Equal(("@code0", "US"), parameters[0]);
        Assert.Equal(("@code1", "DE"), parameters[1]);
    }

    [Fact]
    public void BuildQuery_NormalizesDuplicateAndBlankCodes()
    {
        var (sql, parameters) = StatsService.BuildQuery(new[] { "us", "US", " ", "", "de" });

        Assert.Contains("WHERE c.TwoLetterCode IN (@code0, @code1)", sql);
        Assert.Equal(("@code0", "US"), parameters[0]);
        Assert.Equal(("@code1", "DE"), parameters[1]);
    }

    [Fact]
    public void BuildQuery_WhenOnlyBlankCodesGiven_OmitsWhereClause()
    {
        var (sql, parameters) = StatsService.BuildQuery(new[] { " ", "" });

        Assert.DoesNotContain("WHERE", sql);
        Assert.Empty(parameters);
    }
}
