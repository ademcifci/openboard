using Windows.Storage;
using Windows.Storage.Pickers;
using WinRT.Interop;

namespace OpenBoard_Win;

internal static class DataTransferHelper
{
    public static async Task<string?> PickImportJsonAsync(Microsoft.UI.Xaml.Window window)
    {
        var picker = new FileOpenPicker();
        picker.FileTypeFilter.Add(".json");
        InitializeWithWindow.Initialize(picker, WindowHandle.Get(window));
        var file = await picker.PickSingleFileAsync();
        return file is null ? null : await FileIO.ReadTextAsync(file);
    }

    public static async Task<string?> ExportJsonAsync(Microsoft.UI.Xaml.Window window, string json)
    {
        var picker = new FileSavePicker();
        picker.SuggestedFileName = "openboard-export";
        picker.FileTypeChoices.Add("JSON", [".json"]);
        InitializeWithWindow.Initialize(picker, WindowHandle.Get(window));
        var file = await picker.PickSaveFileAsync();
        if (file is null)
        {
            return null;
        }

        await FileIO.WriteTextAsync(file, json);
        return file.Path;
    }
}