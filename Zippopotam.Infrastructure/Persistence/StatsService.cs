using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using Zippopotam.Application.Interfaces;
using Zippopotam.Application.Models;

namespace Zippopotam.Infrastructure.Persistence;

/// <summary>
///
/// </summary>
public sealed class StatsService : IStatsService
{
    private const string BaseSql = """
        SELECT c.Name AS CountryName,
               COUNT(p.Id) AS PostalCodesCount,
               MAX(p.UpdatedAt) AS LastUpdated
        FROM dbo.Countries c
        LEFT JOIN dbo.PostalCodes p ON p.CountryId = c.Id
        """;

    private readonly string _connectionString;

    public StatsService(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is not configured.");
    }

    public async Task<IReadOnlyList<CountryStat>> GetCountryStatsAsync(
        IReadOnlyList<string>? countryCodes,
        CancellationToken cancellationToken = default)
    {
        var normalizedCodes = NormalizeCountryCodes(countryCodes);

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = BuildSql(normalizedCodes, command);

        var results = new List<CountryStat>();

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new CountryStat
            {
                CountryName = reader.GetString(0),
                PostalCodesCount = reader.GetInt32(1),
                LastUpdated = reader.IsDBNull(2) ? null : reader.GetDateTime(2),
            });
        }

        return results;
    }

    private static string BuildSql(IReadOnlyList<string>? normalizedCodes, SqlCommand command)
    {
        if (normalizedCodes is null || normalizedCodes.Count == 0)
        {
            return $"{BaseSql}\nGROUP BY c.Id, c.Name\nORDER BY c.Name;";
        }

        var placeholders = new string[normalizedCodes.Count];
        for (var i = 0; i < normalizedCodes.Count; i++)
        {
            var parameterName = $"@code{i}";
            placeholders[i] = parameterName;
            command.Parameters.AddWithValue(parameterName, normalizedCodes[i]);
        }

        return $"{BaseSql}\nWHERE c.TwoLetterCode IN ({string.Join(", ", placeholders)})\nGROUP BY c.Id, c.Name\nORDER BY c.Name;";
    }

    private static List<string>? NormalizeCountryCodes(IReadOnlyList<string>? countryCodes)
    {
        if (countryCodes is null || countryCodes.Count == 0)
        {
            return null;
        }

        var normalized = countryCodes
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim().ToUpperInvariant())
            .Distinct()
            .ToList();

        return normalized.Count > 0 ? normalized : null;
    }
}
