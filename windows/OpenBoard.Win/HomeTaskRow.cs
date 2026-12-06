namespace OpenBoard_Win;

public sealed class HomeTaskRow(
  string projectId,
  string projectKey,
  string taskId,
  string label,
  string title,
  string section,
  string due = "")
{
  public string ProjectId { get; } = projectId;
  public string ProjectKey { get; } = projectKey;
  public string TaskId { get; } = taskId;
  public string Label { get; } = label;
  public string Title { get; } = title;
  public string Section { get; } = section;
  public string Due { get; } = due;
}