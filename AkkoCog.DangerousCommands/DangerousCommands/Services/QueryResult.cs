using AkkoCore.Extensions;
using System;
using System.Collections.Generic;
using System.Linq;

namespace AkkoCog.DangerousCommands.DangerousCommands.Services;

/// <summary>
/// Represents the result of a SELECT query.
/// </summary>
/// <param name="Columns">The names of the columns.</param>
/// <param name="Rows">The rows, with one value for each column.</param>
/// <param name="Time">The time the query took to run, in milliseconds.</param>
public sealed record QueryResult(IReadOnlyList<string> Columns, IReadOnlyList<IReadOnlyList<string>> Rows, double Time)
{
    /// <summary>
    /// Formats the result as a text table.
    /// </summary>
    /// <returns>The table, with a header even if there are no rows.</returns>
    public string ToTable()
    {
        // If there is only one column, there is no need to align its values
        if (Columns.Count is 1)
        {
            return string.Join(
                '\n',
                Rows.Select(row => string.Join('\n', SplitLines(row[0])))
                    .Prepend(new string('-', Columns[0].Length + 4))
                    .Prepend($"| {Columns[0]} |")
            );
        }

        // Values with multiple lines take multiple lines of the table
        var lines = Rows
            .Select(row => row.Select(SplitLines).ToArray())
            .SelectMany(row => Enumerable.Range(0, row.Max(value => value.Length)).Select(line => row.Select(value => value.ElementAtOrDefault(line) ?? string.Empty).ToArray()))
            .Prepend(Columns.ToArray())
            .ToList();

        var lengths = Enumerable.Range(0, Columns.Count)
            .Select(column => lines.Max(line => line[column].Length) + 2)
            .ToArray();

        var table = lines
            .Select(line => '|' + string.Join('|', line.Select((value, column) => value.HardPad(lengths[column]))) + '|')
            .ToList();

        table.Insert(1, new string('-', table[0].Length));

        return string.Join('\n', table);
    }

    /// <summary>
    /// Splits a value into its lines.
    /// </summary>
    private static string[] SplitLines(string value)
        => value.Replace("\r", string.Empty, StringComparison.Ordinal).Split('\n');
}
