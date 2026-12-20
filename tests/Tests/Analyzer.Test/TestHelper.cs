using System;
using System.Collections.Generic;

namespace Analyzer.Test
{
    public static class TestHelper
    {


        public static IEnumerable<int> GetSequenceIds(IEnumerable<(int center, int n)> ranges, Func<int, bool> exclude)
        {
            exclude ??= _ => false;
            var seen = new HashSet<int>();

            foreach (var (c, n) in ranges)
            {
                int r = n < 0 ? 0 : n;
                for (int i = c - r; i <= c + r; i++)
                {
                    if (exclude(i)) continue;
                    if (seen.Add(i)) yield return i;
                }
            }
        }
    }
}