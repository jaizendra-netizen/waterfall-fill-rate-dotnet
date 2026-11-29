using OneGTMLab.WaterfallFillRate;

const string Usage = "usage: waterfall providers.csv\nCSV: first column is the record id, every other column is one provider's result for that record, left to right in waterfall order (header = provider label). A cell is found when it is not empty after trimming. More: https://www.onegtmlab.dev/glossary/waterfall-enrichment";

if (args.Length != 1 || args[0] is "-h" or "--help")
{
    Console.Error.WriteLine(Usage);
    return 2;
}
try
{
    Console.Write(Waterfall.Format(Waterfall.Compute(Waterfall.ParseCsv(File.ReadAllText(args[0])))));
    return 0;
}
catch (Exception e) when (e is ArgumentException or IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine("error: " + e.Message);
    return 1;
}
