using Microsoft.UI.Xaml.Media;

namespace OpenBoard_Win;

public sealed class LabelListRow(string id, string name, string color, Brush dot)
{
    public string Id { get; } = id;
    public string Name { get; } = name;
    public string Color { get; } = color;
    public Brush Dot { get; } = dot;
}