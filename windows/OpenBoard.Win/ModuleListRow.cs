namespace OpenBoard_Win;

public sealed class ModuleListRow(string id, string name, string summary, string description, bool pinned, double progress = 0)
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public string Summary { get; } = summary;
    public string Description { get; } = description;
    public bool Pinned { get; } = pinned;
    public double Progress { get; } = progress;
    public string PinLabel => Pinned ? "Unpin" : "Pin";
}