using Microsoft.UI.Xaml;

namespace OpenBoard_Win.Design;

internal interface IContentPage
{
    void SyncChromeFromShell(ElementTheme windowTheme);
}