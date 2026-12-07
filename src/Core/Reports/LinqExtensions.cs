using System;
using System.Collections.Generic;
using System.Linq;

namespace Core.Reports;

public static class LinqExtensions
{
    public static IEnumerable<T> TopBy<T>(
        this IEnumerable<T> source,
        Func<T, decimal> scoreSelector,
        Func<T, string> tieBreakerSelector,
        int n)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(scoreSelector);
        ArgumentNullException.ThrowIfNull(tieBreakerSelector);

        if (n <= 0)
            return [];

        return source
            .OrderByDescending(scoreSelector)
            .ThenBy(tieBreakerSelector, StringComparer.Ordinal)
            .Take(n);
    }
}