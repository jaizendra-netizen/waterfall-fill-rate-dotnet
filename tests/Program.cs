using OneGTMLab.WaterfallFillRate;
var fail = 0;
void Check(string name, bool ok) { Console.WriteLine((ok ? "ok   " : "FAIL ") + name); if (!ok) fail++; }
bool Near(double a, double b) => Math.Abs(a - b) < 1e-9;
static bool Throws(Action a) { try { a(); return false; } catch (ArgumentException) { return true; } }

var csv = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "sample.csv"));
var data = Waterfall.ParseCsv(csv);
Check("3 providers, 8 records", data.Providers.Count == 3 && data.RecordIds.Count == 8 && data.Providers[0] == "Tool A");
var r = Waterfall.Compute(data);
// Hand count (8 records). Tool A finds r1 r3 r5 r7 = 4 -> 50.0%, all new: added 4, repeated 0, cumulative 4.
Check("Tool A: 4 found, 4 added, 0 repeated, 4 cumulative (50.0%)", r.Providers[0].Found == 4 && r.Providers[0].Added == 4 && r.Providers[0].Repeated == 0 && r.Providers[0].CumulativeFilled == 4 && Near(r.Providers[0].FillRate, 50) && Near(r.Providers[0].CumulativeFillRate, 50));
// Tool B finds r2 r3 r5 r8 = 4 -> 50.0%; r3 and r5 were found by A (repeated 2), r2 and r8 are new (added 2); cumulative 6 = 75.0%.
Check("Tool B: 4 found, 2 added, 2 repeated, 6 cumulative (75.0%)", r.Providers[1].Found == 4 && r.Providers[1].Added == 2 && r.Providers[1].Repeated == 2 && r.Providers[1].CumulativeFilled == 6 && Near(r.Providers[1].CumulativeFillRate, 75));
// Tool C finds r4 r5 r7 = 3 -> 37.5%; r5 and r7 repeated (2), r4 new (1); cumulative 7 = 87.5%.
Check("Tool C: 3 found, 1 added, 2 repeated, 7 cumulative (87.5%)", r.Providers[2].Found == 3 && r.Providers[2].Added == 1 && r.Providers[2].Repeated == 2 && r.Providers[2].CumulativeFilled == 7 && Near(r.Providers[2].FillRate, 37.5) && Near(r.Providers[2].CumulativeFillRate, 87.5));
// Only r6 is empty everywhere: 7 of 8 filled, 1 unfilled, 87.5%.
Check("footer: 8 records, 7 filled, 1 unfilled, 87.5%", r.Records == 8 && r.Filled == 7 && r.Unfilled == 1 && Near(r.FillRate, 87.5));
Check("added + repeated = found for every provider", r.Providers.All(p => p.Added + p.Repeated == p.Found));
Check("sum of added = filled", r.Providers.Sum(p => p.Added) == r.Filled);

var text = Waterfall.Format(r);
Check("format has provider rows and footer", text.Contains("Tool C") && text.Contains("87.5%") && text.Contains("still unfilled: 1") && text.Contains("fill rate: 87.5%"));

// Whitespace-only cells are not found; order matters: swapping the providers moves added and repeated.
var ws = Waterfall.Compute(Waterfall.ParseCsv("id,P1,P2\n1,  ,x\n2,y,\n3,z,w\n"));
// P1 finds 2 and 3 (added 2); P2 finds 1 and 3: 1 added, 3 repeated; cumulative 3 of 3 = 100.0%
Check("whitespace cell is not found; P2 adds 1 repeats 1", ws.Providers[0].Found == 2 && ws.Providers[1].Added == 1 && ws.Providers[1].Repeated == 1 && Near(ws.FillRate, 100) && ws.Unfilled == 0);
Check("quoted cell with a comma counts as found", Waterfall.Compute(Waterfall.ParseCsv("id,P1,P2\n1,\"a,b\",\n2,,\n")).Providers[0].Found == 1);
Check("zero found gives 0.0%", Near(Waterfall.Compute(Waterfall.ParseCsv("id,P1,P2\n1,,\n")).FillRate, 0));

const string H = "id,P1,P2\n";
Check("one column only", Throws(() => Waterfall.ParseCsv("id\n1\n")));
Check("record id plus one provider is allowed", Waterfall.Compute(Waterfall.ParseCsv("id,P1\n1,x\n2,\n")).Providers[0].Found == 1);
Check("no data rows", Throws(() => Waterfall.ParseCsv(H)));
Check("empty input", Throws(() => Waterfall.ParseCsv("")));
Check("row with too few cells", Throws(() => Waterfall.ParseCsv(H + "1,x\n")));
Check("row with too many cells", Throws(() => Waterfall.ParseCsv(H + "1,x,y,z\n")));
Check("empty provider label", Throws(() => Waterfall.ParseCsv("id,P1,\n1,x,y\n")));
return fail;
