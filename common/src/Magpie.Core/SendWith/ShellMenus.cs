using System.Security;
using System.Text;

namespace Magpie.Core.SendWith;

/// <summary>A registry value to write (Windows Explorer menu, design SM1).</summary>
public sealed record MenuRegistryValue(string Name, object Value);

/// <summary>A registry key under HKEY_CURRENT_USER with its values.</summary>
public sealed record MenuRegistryKey(string Path, IReadOnlyList<MenuRegistryValue> Values);

/// <summary>
/// Design SM1: "Send with Magpie ›" in File Explorer's right-click menu, for files and for folders, as a cascading menu
/// of classic shell verbs under HKCU (no admin rights, works for the installed and the portable copy). On Windows 11 it
/// is under "Show more options": the first menu takes only signed packaged apps, and Magpie is unsigned by choice.
/// </summary>
public static class ExplorerMenu
{
    public const string VerbName = "MagpieSendWith";
    public const string FilesKey = @"Software\Classes\*\shell\" + VerbName;
    public const string FoldersKey = @"Software\Classes\Directory\shell\" + VerbName;
    /// <summary>ECF_SEPARATORBEFORE: a line above the item.</summary>
    private const int SeparatorBefore = 0x20;

    public static readonly SendMode[] FileModes =
        { SendMode.Separate, SendMode.Zip, SendMode.SevenZip, SendMode.Rar, SendMode.TarGz, SendMode.ZipEach, SendMode.Options };

    public static readonly SendMode[] FolderModes =
        { SendMode.Zip, SendMode.SevenZip, SendMode.Rar, SendMode.TarGz, SendMode.Separate, SendMode.Options };

    public static string Command(string exePath, SendMode mode) =>
        $"\"{exePath}\" {SendRequests.Argument} {SendRequests.Token(mode)} \"%1\"";

    /// <summary>Every key to write, parents first. The caller deletes <see cref="FilesKey"/> / <see cref="FoldersKey"/> first.</summary>
    public static IReadOnlyList<MenuRegistryKey> Keys(string exePath, ArchiveTools tools)
    {
        var list = new List<MenuRegistryKey>();
        Add(list, FilesKey, SendWithText.MenuTitle, FileModes, SendWithText.FileItem, exePath, tools, separatorBefore: SendMode.Zip, secondSeparator: SendMode.ZipEach);
        Add(list, FoldersKey, SendWithText.FolderMenuTitle, FolderModes, SendWithText.FolderItem, exePath, tools, separatorBefore: SendMode.Separate, secondSeparator: null);
        return list;
    }

    private static void Add(List<MenuRegistryKey> list, string root, string title, SendMode[] modes, Func<SendMode, string> label,
        string exePath, ArchiveTools tools, SendMode separatorBefore, SendMode? secondSeparator)
    {
        list.Add(new MenuRegistryKey(root, new[]
        {
            new MenuRegistryValue("MUIVerb", title),
            new MenuRegistryValue("Icon", $"\"{exePath}\",0"),
            new MenuRegistryValue("SubCommands", ""),
            // Explorer hides a verb when more than 15 items are selected unless it says how it takes them.
            new MenuRegistryValue("MultiSelectModel", "Player"),
        }));
        var order = 1;
        foreach (var m in modes)
        {
            var key = $@"{root}\shell\{order:00}_{SendRequests.Token(m)}";
            var text = label(m);
            if (SendWithText.FormatOf(m) is { } f && !tools.Has(f)) text += f == ArchiveFormat.Rar ? " — install WinRAR" : " — install 7-Zip";
            var values = new List<MenuRegistryValue> { new("MUIVerb", text), new("MultiSelectModel", "Player") };
            if (m == separatorBefore || m == secondSeparator) values.Add(new MenuRegistryValue("CommandFlags", SeparatorBefore));
            list.Add(new MenuRegistryKey(key, values));
            list.Add(new MenuRegistryKey(key + @"\command", new[] { new MenuRegistryValue("", Command(exePath, m)) }));
            order++;
        }
    }
}

/// <summary>
/// Design SM2 on the Mac: Finder right-click → Quick Actions → "Send with Magpie — …". Each Quick Action is a small
/// Automator service in ~/Library/Services that drops a request file (mode on the first line, one path per line) in
/// Magpie's send-requests folder and opens Magpie. A Finder extension (the top-level item of the design) needs a signed
/// app extension; Magpie for Mac is unsigned, so Quick Actions are used.
/// </summary>
public static class MacQuickActions
{
    public const string Prefix = "Send with Magpie — ";

    public static readonly SendMode[] Modes =
        { SendMode.Separate, SendMode.Zip, SendMode.SevenZip, SendMode.Rar, SendMode.TarGz, SendMode.ZipEach, SendMode.Options };

    public static string Title(SendMode m) => Prefix + m switch
    {
        SendMode.Separate => "Separate Files",
        SendMode.Zip => "ZIP",
        SendMode.SevenZip => "7-Zip",
        SendMode.Rar => "RAR",
        SendMode.TarGz => "TAR.GZ",
        SendMode.TarXz => "TAR.XZ",
        SendMode.ZipEach => "ZIP Each Item",
        _ => "Options…",
    };

    public static string BundleName(SendMode m) => Title(m).Replace("…", "") + ".workflow";

    /// <summary>The shell script the Quick Action runs with the selected items as arguments.</summary>
    public static string Script(SendMode m, string requestFolder, string appBundleId) =>
        "d=" + ShellQuote(requestFolder) + "\n" +
        "mkdir -p \"$d\"\n" +
        "f=\"$d/$(date -u +%Y%m%d%H%M%S)000-$$-$RANDOM\"\n" +
        "{ echo " + SendRequests.Token(m) + "; for p in \"$@\"; do echo \"$p\"; done; } > \"$f.tmp\" && mv \"$f.tmp\" \"$f.txt\"\n" +
        "open -b " + ShellQuote(appBundleId) + "\n";

    private static string ShellQuote(string s) => "'" + s.Replace("'", "'\\''") + "'";

    /// <summary>Contents/Info.plist of the workflow bundle: registers the service for Finder files and folders.</summary>
    public static string InfoPlist(SendMode m) => $"""
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
	<key>NSServices</key>
	<array>
		<dict>
			<key>NSMenuItem</key>
			<dict>
				<key>default</key>
				<string>{SecurityElement.Escape(Title(m))}</string>
			</dict>
			<key>NSMessage</key>
			<string>runWorkflowAsService</string>
			<key>NSRequiredContext</key>
			<dict>
				<key>NSApplicationIdentifier</key>
				<string>com.apple.finder</string>
			</dict>
			<key>NSSendFileTypes</key>
			<array>
				<string>public.item</string>
			</array>
		</dict>
	</array>
</dict>
</plist>
""";

    /// <summary>Contents/document.wflow: one "Run Shell Script" action, input passed as arguments.</summary>
    public static string Document(SendMode m, string requestFolder, string appBundleId)
    {
        var script = SecurityElement.Escape(Script(m, requestFolder, appBundleId));
        var uuid = Guid.NewGuid().ToString().ToUpperInvariant();
        var input = Guid.NewGuid().ToString().ToUpperInvariant();
        var output = Guid.NewGuid().ToString().ToUpperInvariant();
        var sb = new StringBuilder();
        sb.Append($"""
<?xml version="1.0" encoding="UTF-8"?>
<!DOCTYPE plist PUBLIC "-//Apple//DTD PLIST 1.0//EN" "http://www.apple.com/DTDs/PropertyList-1.0.dtd">
<plist version="1.0">
<dict>
	<key>AMApplicationBuild</key>
	<string>523</string>
	<key>AMApplicationVersion</key>
	<string>2.10</string>
	<key>AMDocumentVersion</key>
	<string>2</string>
	<key>actions</key>
	<array>
		<dict>
			<key>action</key>
			<dict>
				<key>AMAccepts</key>
				<dict>
					<key>Container</key>
					<string>List</string>
					<key>Optional</key>
					<true/>
					<key>Types</key>
					<array>
						<string>com.apple.cocoa.string</string>
					</array>
				</dict>
				<key>AMActionVersion</key>
				<string>2.0.3</string>
				<key>AMApplication</key>
				<array>
					<string>Automator</string>
				</array>
				<key>AMParameterProperties</key>
				<dict>
					<key>COMMAND_STRING</key>
					<dict/>
					<key>CheckedForUserDefaultShell</key>
					<dict/>
					<key>inputMethod</key>
					<dict/>
					<key>shell</key>
					<dict/>
					<key>source</key>
					<dict/>
				</dict>
				<key>AMProvides</key>
				<dict>
					<key>Container</key>
					<string>List</string>
					<key>Types</key>
					<array>
						<string>com.apple.cocoa.string</string>
					</array>
				</dict>
				<key>ActionBundlePath</key>
				<string>/System/Library/Automator/Run Shell Script.action</string>
				<key>ActionName</key>
				<string>Run Shell Script</string>
				<key>ActionParameters</key>
				<dict>
					<key>COMMAND_STRING</key>
					<string>{script}</string>
					<key>CheckedForUserDefaultShell</key>
					<true/>
					<key>inputMethod</key>
					<integer>1</integer>
					<key>shell</key>
					<string>/bin/bash</string>
					<key>source</key>
					<string></string>
				</dict>
				<key>BundleIdentifier</key>
				<string>com.apple.RunShellScript</string>
				<key>CFBundleVersion</key>
				<string>2.0.3</string>
				<key>CanShowSelectedItemsWhenRun</key>
				<false/>
				<key>CanShowWhenRun</key>
				<true/>
				<key>Category</key>
				<array>
					<string>AMCategoryUtilities</string>
				</array>
				<key>Class Name</key>
				<string>RunShellScriptAction</string>
				<key>InputUUID</key>
				<string>{input}</string>
				<key>Keywords</key>
				<array>
					<string>Shell</string>
					<string>Script</string>
				</array>
				<key>OutputUUID</key>
				<string>{output}</string>
				<key>UUID</key>
				<string>{uuid}</string>
				<key>UnlocalizedApplications</key>
				<array>
					<string>Automator</string>
				</array>
				<key>arguments</key>
				<dict/>
				<key>isViewVisible</key>
				<integer>1</integer>
				<key>location</key>
				<string>309.5:253.0</string>
				<key>nibPath</key>
				<string>/System/Library/Automator/Run Shell Script.action/Contents/Resources/Base.lproj/main.nib</string>
			</dict>
			<key>isViewVisible</key>
			<integer>1</integer>
		</dict>
	</array>
	<key>connectors</key>
	<dict/>
	<key>workflowMetaData</key>
	<dict>
		<key>applicationBundleIDsByPath</key>
		<dict/>
		<key>applicationPaths</key>
		<array/>
		<key>inputTypeIdentifier</key>
		<string>com.apple.Automator.fileSystemObject</string>
		<key>outputTypeIdentifier</key>
		<string>com.apple.Automator.nothing</string>
		<key>presentationMode</key>
		<integer>15</integer>
		<key>processesInput</key>
		<false/>
		<key>serviceInputTypeIdentifier</key>
		<string>com.apple.Automator.fileSystemObject</string>
		<key>serviceOutputTypeIdentifier</key>
		<string>com.apple.Automator.nothing</string>
		<key>serviceProcessesInput</key>
		<false/>
		<key>systemImageName</key>
		<string>NSActionTemplate</string>
		<key>useAutomaticInputType</key>
		<false/>
		<key>workflowTypeIdentifier</key>
		<string>com.apple.Automator.servicesMenu</string>
	</dict>
</dict>
</plist>
""");
        return sb.ToString();
    }

    /// <summary>Writes (or, with <paramref name="enabled"/> false, removes) Magpie's Quick Actions in <paramref name="servicesFolder"/>.</summary>
    public static int Sync(string servicesFolder, bool enabled, string requestFolder, string appBundleId)
    {
        var changed = 0;
        foreach (var m in Modes)
        {
            var bundle = Path.Combine(servicesFolder, BundleName(m));
            if (!enabled)
            {
                if (Directory.Exists(bundle)) { Directory.Delete(bundle, recursive: true); changed++; }
                continue;
            }
            var contents = Path.Combine(bundle, "Contents");
            Directory.CreateDirectory(contents);
            var info = Path.Combine(contents, "Info.plist");
            var doc = Path.Combine(contents, "document.wflow");
            var wantInfo = InfoPlist(m);
            var script = Script(m, requestFolder, appBundleId);
            // Rewrite only when something changed (the UUIDs differ on every build of the text).
            if (File.Exists(info) && File.ReadAllText(info) == wantInfo && File.Exists(doc)
                && File.ReadAllText(doc).Contains(SecurityElement.Escape(script), StringComparison.Ordinal)) continue;
            File.WriteAllText(info, wantInfo);
            File.WriteAllText(doc, Document(m, requestFolder, appBundleId));
            changed++;
        }
        return changed;
    }
}
