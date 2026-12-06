namespace OpenBoard_Win;

/// <summary>Quick due dates, same set as the Mac app. Null means "no due date".</summary>
public static class DuePresets
{
    public static readonly IReadOnlyList<(string Label, int? Days)> All =
    [
        ("Today", 0),
        ("Tomorrow", 1),
        ("In a week", 7),
        ("In two weeks", 14),
        ("No due date", null),
    ];

    public static string? Resolve(int? days, DateOnly today) =>
        days is { } d ? today.AddDays(d).ToString("yyyy-MM-dd") : null;
}
