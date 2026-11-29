using System.Globalization;
using System.Text;

namespace OneGTMLab.WaterfallFillRate;

/// <summary>Parsed input: provider labels in waterfall order and, per record, whether each provider found a value.</summary>
public sealed record WaterfallData(IReadOnlyList<string> Providers, IReadOnlyList<string> RecordIds, IReadOnlyList<bool[]> Found);

/// <summary>Numbers for one provider in the waterfall.</summary>
public sealed record ProviderStats(string Provider, int Found, double FillRate, int Added, int Repeated, int CumulativeFilled, double CumulativeFillRate);

/// <summary>Result of a waterfall: one row per provider plus the footer totals.</summary>
public sealed record WaterfallResult(IReadOnlyList<ProviderStats> Providers, int Records, int Filled, int Unfilled, double FillRate);

public static class Waterfall
{
    /// <summary>Split one CSV line. Double quotes may wrap a cell, and "" inside quotes is a quote.</summary>
    public static List<string> SplitLine(string line)
    {
        var cells = new List<string>();
        var sb = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < line.Length; i++)
        {
            char c = line[i];
            if (quoted)
            {
                if (c == '"' && i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; }
                else if (c == '"') quoted = false;
                else sb.Append(c);
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { cells.Add(sb.ToString()); sb.Clear(); }
            else sb.Append(c);
        }
        cells.Add(sb.ToString());
        return cells;
    }

    /// <summary>Parse CSV text: first column is the record id, every other column is one provider, left to right in waterfall order. A cell counts as found when it is not empty after trimming.</summary>
    public static WaterfallData ParseCsv(string text)
    {
        var lines = text.Replace("\r", "").Split('\n').Where(l => l.Trim().Length > 0).ToList();
        if (lines.Count == 0) throw new ArgumentException("empty input");
        var head = SplitLine(lines[0]).Select(h => h.Trim()).ToList();
        if (head.Count < 2) throw new ArgumentException("need at least two columns: a record id and one provider (found " + head.Count + ")");
        var providers = head.Skip(1).ToList();
        for (int i = 0; i < providers.Count; i++)
            if (providers[i].Length == 0) throw new ArgumentException($"column {i + 2} has an empty provider label");
        if (lines.Count < 2) throw new ArgumentException("no data rows");
        var ids = new List<string>();
        var found = new List<bool[]>();
        int row = 1;
        foreach (var l in lines.Skip(1))
        {
            row++;
            var f = SplitLine(l);
            if (f.Count != head.Count) throw new ArgumentException($"row {row}: expected {head.Count} cells but found {f.Count}");
            ids.Add(f[0].Trim());
            found.Add(f.Skip(1).Select(c => c.Trim().Length > 0).ToArray());
        }
        return new WaterfallData(providers, ids, found);
    }

    /// <summary>Compute standalone, added, repeated and cumulative numbers for each provider in order.</summary>
    public static WaterfallResult Compute(WaterfallData data)
    {
        int n = data.Found.Count;
        if (n == 0) throw new ArgumentException("no data rows");
        var filled = new bool[n];
        var stats = new List<ProviderStats>();
        int cumulative = 0;
        for (int p = 0; p < data.Providers.Count; p++)
        {
            int found = 0, added = 0, repeated = 0;
            for (int r = 0; r < n; r++)
            {
                if (!data.Found[r][p]) continue;
                found++;
                if (filled[r]) repeated++;
                else { added++; filled[r] = true; }
            }
            cumulative += added;
            stats.Add(new ProviderStats(data.Providers[p], found, Pct(found, n), added, repeated, cumulative, Pct(cumulative, n)));
        }
        return new WaterfallResult(stats, n, cumulative, n - cumulative, Pct(cumulative, n));
    }

    static double Pct(int part, int whole) => part * 100.0 / whole;

    /// <summary>Plain text report.</summary>
    public static string Format(WaterfallResult r)
    {
        var rows = new List<string[]> { new[] { "provider", "found", "fill rate", "added", "repeated", "cumulative", "cum fill rate" } };
        foreach (var s in r.Providers)
            rows.Add(new[] { s.Provider, s.Found.ToString(CultureInfo.InvariantCulture), P(s.FillRate), s.Added.ToString(CultureInfo.InvariantCulture), s.Repeated.ToString(CultureInfo.InvariantCulture), s.CumulativeFilled.ToString(CultureInfo.InvariantCulture), P(s.CumulativeFillRate) });
        var w = new int[7];
        foreach (var row in rows) for (int i = 0; i < 7; i++) w[i] = Math.Max(w[i], row[i].Length);
        var sb = new StringBuilder();
        foreach (var row in rows)
        {
            sb.Append(row[0].PadRight(w[0]));
            for (int i = 1; i < 7; i++) sb.Append("  ").Append(row[i].PadLeft(w[i]));
            sb.Append('\n');
        }
        sb.Append('\n');
        sb.Append("records: ").Append(r.Records).Append('\n');
        sb.Append("filled by at least one provider: ").Append(r.Filled).Append('\n');
        sb.Append("still unfilled: ").Append(r.Unfilled).Append('\n');
        sb.Append("fill rate: ").Append(P(r.FillRate)).Append('\n');
        return sb.ToString();
    }

    static string P(double v) => v.ToString("0.0", CultureInfo.InvariantCulture) + "%";
}
