using Magpie.Core.SendWith;
using Magpie.Core.Settings;

namespace Magpie.Core.Notify;

/// <summary>
/// Design NB1, way A: the two registry entries of the signed-in user that let Windows show Magpie's notifications
/// and open their links — the app's name, and the link type. Data only; the Windows app writes and removes them.
/// </summary>
public static class NoticeRegistration
{
    /// <summary>Magpie's fixed name in Windows, so a moved portable EXE keeps its notification settings.</summary>
    public const string AppId = "Magpie.Mail";
    public const string AppKey = @"Software\Classes\AppUserModelId\" + AppId;
    public const string LinkKey = @"Software\Classes\" + NoticeLink.Scheme;
    public const string CommandKey = LinkKey + @"\shell\open\command";

    public static string Command(string exePath) => $"\"{exePath}\" \"%1\"";

    /// <summary>Only while notifications with buttons are on; otherwise Magpie writes nothing and removes what it wrote.</summary>
    public static bool Wanted(AppSettings s) => s.Notifications && s.NotificationButtons != NotifyButtons.None;

    public static IReadOnlyList<MenuRegistryKey> Keys(string exePath, string iconPath)
    {
        var app = new List<MenuRegistryValue> { new("DisplayName", NoticeText.AppName) };
        if (!string.IsNullOrEmpty(iconPath)) app.Add(new("IconUri", iconPath));
        return new[]
        {
            new MenuRegistryKey(AppKey, app),
            new MenuRegistryKey(LinkKey, new[] { new MenuRegistryValue("", "URL:Magpie notification"), new MenuRegistryValue("URL Protocol", "") }),
            new MenuRegistryKey(CommandKey, new[] { new MenuRegistryValue("", Command(exePath)) }),
        };
    }
}
