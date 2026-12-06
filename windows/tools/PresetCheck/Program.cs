using OpenBoard_Win;

// Month and year ends are the cases that break date arithmetic.
var today = new DateOnly(2026, 12, 25);
var expected = new Dictionary<string, string?>
{
    ["Today"] = "2026-12-25",
    ["Tomorrow"] = "2026-12-26",
    ["In a week"] = "2027-01-01",
    ["In two weeks"] = "2027-01-08",
    ["No due date"] = null,
};
if (DuePresets.All.Count != expected.Count)
    throw new Exception("Preset list changed; update this check.");
foreach (var (label, days) in DuePresets.All)
{
    var got = DuePresets.Resolve(days, today);
    if (!expected.TryGetValue(label, out var want) || got != want)
        throw new Exception($"{label}: expected {want ?? "null"}, got {got ?? "null"}.");
}

// CliPath.WithFolder: add once, never duplicate, ignore case and trailing slash, keep %VARS% text.
void Expect(string? got, string? want, string what)
{
    if (got != want) throw new Exception($"{what}: expected {want ?? "null"}, got {got ?? "null"}.");
}
Expect(CliPath.WithFolder(null, @"C:\app"), @"C:\app", "empty PATH");
Expect(CliPath.WithFolder(@"C:\a;%USERPROFILE%\bin", @"C:\app"), @"C:\a;%USERPROFILE%\bin;C:\app", "append keeps %VARS%");
Expect(CliPath.WithFolder(@"C:\a;c:\APP\", @"C:\app"), null, "already present, case and slash");
Expect(CliPath.WithFolder(@"C:\a;;", @"C:\app"), @"C:\a;C:\app", "empty entries dropped");

// ChecklistText.Toggle: flips only the clicked box, keeps line endings, refuses non-checklist lines.
Expect(ChecklistText.Toggle("- [ ] a\n- [x] b", 0), "- [x] a\n- [x] b", "check a box");
Expect(ChecklistText.Toggle("- [ ] a\n- [x] b", 1), "- [ ] a\n- [ ] b", "uncheck a box");
Expect(ChecklistText.Toggle("- [ ] a\r\n- [ ] b", 1), "- [ ] a\r\n- [x] b", "CRLF kept");
Expect(ChecklistText.Toggle("- [ ] a\r- [ ] b", 1), "- [ ] a\r- [x] b", "CR kept (the editor uses CR)");
Expect(ChecklistText.Toggle("  * [X] nested\n1. [ ] numbered", 0), "  * [ ] nested\n1. [ ] numbered", "indented, capital X");
Expect(ChecklistText.Toggle("1. [ ] numbered", 0), "1. [x] numbered", "numbered item");
Expect(ChecklistText.Toggle("- plain\n- [ ] a", 0), null, "plain bullet is not a checklist item");
Expect(ChecklistText.Toggle("text [ ] not a list", 0), null, "bracket inside text");
Expect(ChecklistText.Toggle("- [ ] a", 5), null, "line out of range");
Expect(ChecklistText.Toggle("- [ ] a", -1), null, "negative line");

Console.WriteLine("PresetCheck passed.");
