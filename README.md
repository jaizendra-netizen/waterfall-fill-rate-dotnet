# OneGTMLab.WaterfallFillRate

.NET library and command line tool (waterfall). Give it a CSV where the first column is a record id and every other column is one provider's result for that record, left to right in waterfall order, and it shows how each step of a waterfall enrichment performs. A cell counts as found when it is not empty after trimming. For each provider: found (standalone) and the standalone fill rate; added, the records found here and not found by any earlier provider; repeated, the records found here that an earlier provider had already found; and the cumulative filled count and cumulative fill rate. The footer shows the records, how many were filled by at least one provider, how many are still unfilled and the overall fill rate. A file with fewer than two columns, no data rows, a row with the wrong number of cells, or a missing file stops the run with an error.

Part of the [OneGTMLab](https://www.onegtmlab.dev) free GTM tools. Background on the idea: [waterfall enrichment](https://www.onegtmlab.dev/glossary/waterfall-enrichment).

## Install

```
dotnet tool install --global OneGTMLab.WaterfallFillRate
# or as a library: dotnet add package OneGTMLab.WaterfallFillRate
```

## Use

CSV: first column is the record id, header names of the other columns are the provider labels, in waterfall order. Rates are shown with one decimal. Library: Waterfall.Compute(Waterfall.ParseCsv(text)) returns one ProviderStats per provider plus the footer totals.

```
$ dotnet run --project src/OneGTMLab.WaterfallFillRate -- sample.csv
provider  found  fill rate  added  repeated  cumulative  cum fill rate
Tool A        4      50.0%      4         0           4          50.0%
Tool B        4      50.0%      2         2           6          75.0%
Tool C        3      37.5%      1         2           7          87.5%

records: 8
filled by at least one provider: 7
still unfilled: 1
fill rate: 87.5%
```

## Test

```
dotnet run --project tests
```

Offline, no network calls, no dependencies beyond the language runtime. MIT licensed.
