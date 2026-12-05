using OpenBoard_Win;
using OpenBoard.Core;

var testDirectory = Path.Combine(Path.GetTempPath(), "openboard-backup-check-" + Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testDirectory);
var firstStore = Path.Combine(testDirectory, "first.sqlite");
var secondStore = Path.Combine(testDirectory, "second.sqlite");
var project = StoreClient.CreateProject(firstStore, "Backup test").Single();
StoreClient.CreateProject(secondStore, "Other store");
var lane = StoreClient.LoadBoard(firstStore, project.Id).Lanes[0];
var request = new SaveTaskRequest { Title = "Saved task", Notes = "Original notes", Priority = "high", Kind = "bug" };
var created = StoreClient.CreateTaskWithFields(firstStore, project.Id, lane.Id, request, false);
if (created.Notes != "Original notes" || created.Kind != "bug")
    throw new Exception("Native task creation did not preserve fields.");
var external = new SaveTaskRequest { Title = created.Title, Notes = "External update", Priority = created.Priority, Kind = created.Kind, Expected = created };
StoreClient.SaveTask(firstStore, project.Id, created.Id, external);
try
{
    StoreClient.SaveTask(firstStore, project.Id, created.Id, WithExpected(created));
    throw new Exception("A stale task save was accepted.");
}
catch (InvalidOperationException error) when (error.Message.Contains("changed elsewhere", StringComparison.OrdinalIgnoreCase)) { }
var legacyFolder = Backups.Folder(firstStore);
Directory.CreateDirectory(legacyFolder);
var legacy = Path.Combine(legacyFolder, "OpenBoard legacy.json");
File.WriteAllText(legacy, "legacy");

var secondBackup = Backups.Create(secondStore);
var firstBackups = new List<string>();
for (var i = 0; i < 16; i++) firstBackups.Add(Backups.Create(firstStore));

if (firstBackups.Count(File.Exists) != 14 || File.Exists(firstBackups[0]) || File.Exists(firstBackups[1]))
    throw new Exception("Retention did not keep the newest 14 backups.");
if (!File.Exists(secondBackup) || !File.Exists(legacy))
    throw new Exception("A backup belonging to another store or an older version was removed.");
if (Backups.CreateIfDue(firstStore) is not null)
    throw new Exception("A recent backup should not be repeated.");
var restoredStore = Path.Combine(testDirectory, "restored.sqlite");
StoreClient.ImportJson(restoredStore, File.ReadAllText(firstBackups[^1]), "replace");
var restoredProject = StoreClient.LoadProjects(restoredStore).Single();
var restoredTask = StoreClient.LoadBoard(restoredStore, restoredProject.Id).Tasks.Single();
if (restoredTask.Notes != "External update") throw new Exception("Backup import did not restore the latest task.");
Console.WriteLine($"Backup retention checks passed. Test files: {testDirectory}");

static SaveTaskRequest WithExpected(TaskSummary task) => new()
{
    Title = "Stale edit", Notes = task.Notes, Priority = task.Priority, Kind = task.Kind, Expected = task,
};

namespace OpenBoard_Win
{
    internal static class AppPreferences
    {
        public static bool AutomaticBackups { get; set; } = true;
        public static long LastBackupUtc { get; set; }
    }
}
