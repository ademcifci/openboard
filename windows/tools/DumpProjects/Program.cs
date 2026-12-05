using System.Runtime.InteropServices;
using System.Text.Json;
using OpenBoard.Core;

var path = args.Length > 0 ? args[0] : StoreClient.DefaultStorePath();
Console.WriteLine("store: " + path);
try
{
    var list = StoreClient.LoadProjects(path);
    Console.WriteLine($"count: {list.Count}");
    foreach (var p in list)
        Console.WriteLine($"{p.Id} | {p.Key} | {p.Name}");

    if (list.Count > 0)
    {
        var board = StoreClient.LoadBoard(path, list[0].Id);
        Console.WriteLine($"board: {board.Lanes.Count} lanes, {board.Tasks.Count} tasks, v{board.DataVersion}");
    }
}
catch (Exception ex)
{
    Console.WriteLine("ERR: " + ex);
}