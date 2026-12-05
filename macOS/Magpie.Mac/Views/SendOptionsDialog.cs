using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Magpie.Core.Mail;
using Magpie.Core.Models;
using Magpie.Core.SendWith;
using Magpie.Mac.Services;

namespace Magpie.Mac.Views;

/// <summary>Design SM3 on the Mac: "Send with Magpie — Options…", built in code. Null = Cancel.</summary>
public static class SendOptionsDialog
{
    public static async Task<SendChoices?> Ask(IReadOnlyList<string> paths, SendChoices start, SendMode mode,
        IReadOnlyList<Account> accounts, ArchiveTools tools, SendWithSettings settings)
    {
        var c = new SendChoices
        {
            Separate = start.Separate, Format = start.Format, Level = start.Level, EachSeparately = start.EachSeparately,
            Name = start.Name, KeepFolderStructure = start.KeepFolderStructure, IncludeHidden = start.IncludeHidden,
            SkipSystemFiles = start.SkipSystemFiles, SplitWhenOverLimit = start.SplitWhenOverLimit, SplitBytes = start.SplitBytes,
            AccountId = start.AccountId,
        };
        var enabled = accounts.Where(a => a.Enabled).ToList();
        var dialog = new Window
        {
            Title = SendWithText.MenuTitle,
            Width = 520,
            SizeToContent = SizeToContent.Height,
            CanResize = false,
            CanMinimize = false,
            CanMaximize = false,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
        };
        var sendAs = new ComboBox { ItemsSource = new[] { "Separate files", c.EachSeparately ? "One ZIP per item" : "One compressed file" }, SelectedIndex = c.Separate ? 0 : 1, HorizontalAlignment = HorizontalAlignment.Stretch };
        var formats = Enum.GetValues<ArchiveFormat>().ToList();
        var format = new ComboBox
        {
            ItemsSource = formats.Select(f => SendWithText.FormatName(f) + (tools.Has(f) ? "" : " (not installed)")).ToList(),
            SelectedIndex = formats.IndexOf(c.Format),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        var levels = Enum.GetValues<ArchiveLevel>().ToList();
        var level = new ComboBox { ItemsSource = levels.Select(SendWithText.LevelName).ToList(), SelectedIndex = levels.IndexOf(c.Level), HorizontalAlignment = HorizontalAlignment.Stretch };
        var name = new TextBox { Text = c.Name, IsEnabled = !c.EachSeparately };
        var keep = new CheckBox { Content = "Keep folder structure inside the archive", IsChecked = c.KeepFolderStructure };
        var hidden = new CheckBox { Content = "Include hidden files (.DS_Store stays out)", IsChecked = c.IncludeHidden };
        var usePassword = new CheckBox { Content = "Protect with a password (ZIP / 7Z / RAR)" };
        var password = new TextBox { PasswordChar = '•', IsVisible = false, PlaceholderText = "Password" };
        var split = new CheckBox { Content = "Split into parts when over the account's limit", IsChecked = c.SplitWhenOverLimit };
        var from = new ComboBox { ItemsSource = enabled.Select(a => a.Email).ToList(), SelectedIndex = Math.Max(0, enabled.FindIndex(a => a.Id == c.AccountId)), HorizontalAlignment = HorizontalAlignment.Stretch };
        var size = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 12.5 };
        var problem = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = Brushes.DarkOrange };
        var ok = new Button { Content = "Compress & Open in Magpie", IsDefault = true, MinWidth = 120 };
        ok.Classes.Add("accent");
        var cancel = new Button { Content = "Cancel", IsCancel = true, MinWidth = 80 };

        var collected = new Dictionary<string, List<ArchiveEntry>>();
        List<ArchiveEntry> Collect(IReadOnlyList<string> p, bool k, bool h, bool s)
        {
            var key = string.Join("\n", p) + $"|{k}|{h}|{s}";
            if (!collected.TryGetValue(key, out var list)) collected[key] = list = ArchiveBuilder.Collect(p, k, h, s);
            return list;
        }

        void Refresh()
        {
            c.Separate = sendAs.SelectedIndex == 0;
            c.Format = formats[Math.Max(0, format.SelectedIndex)];
            c.Level = levels[Math.Max(0, level.SelectedIndex)];
            c.Name = name.Text ?? "";
            c.KeepFolderStructure = keep.IsChecked == true;
            c.IncludeHidden = hidden.IsChecked == true;
            c.SplitWhenOverLimit = split.IsChecked == true;
            var account = from.SelectedIndex >= 0 && from.SelectedIndex < enabled.Count ? enabled[from.SelectedIndex] : null;
            c.AccountId = account?.Id ?? c.AccountId;
            c.SplitBytes = SendPlanner.FittingPartBytes(account, settings);
            var pwOn = usePassword.IsChecked == true;
            password.IsVisible = pwOn;
            c.Password = pwOn ? password.Text : null;
            foreach (var ctl in new Control[] { format, level, name, keep, hidden, usePassword, password, split }) ctl.IsEnabled = !c.Separate && (ctl != name || !c.EachSeparately);
            var plan = SendPlanner.Build(paths, c, mode, Collect);
            var lines = SendPlanner.SizeLines(plan, c, account).Select(l => $"{l.Label}: {l.Value}").ToList();
            var advice = SendPlanner.LimitAdvice(plan, c, account);
            size.Text = string.Join("\n", lines) + "\n" + (advice.Length > 0 ? advice : "Fits in one email.") + "\n\nBuilt in Magpie's temporary folder and deleted once the email is sent.";
            var why = "";
            var count = plan.SeparateFiles.Count + plan.Archives.Sum(a => a.Entries.Count);
            if (count == 0) why = "There is nothing to send: the files are empty, hidden or gone.";
            else if (!c.Separate && !tools.Has(c.Format, pwOn)) why = pwOn && !ArchiveTools.SupportsPassword(c.Format) ? SendWithText.PasswordNeeds7Zip : SendWithText.ToolMissing(c.Format);
            else if (pwOn && string.IsNullOrEmpty(password.Text)) why = "Type the password, or untick “Protect with a password”.";
            else if (account == null) why = "Add an account first.";
            problem.Text = why;
            ok.IsEnabled = why.Length == 0;
            ok.Content = c.Separate ? "Open in Magpie" : "Compress & Open in Magpie";
        }

        foreach (var cb in new[] { sendAs, format, level, from }) cb.SelectionChanged += (_, _) => Refresh();
        foreach (var x in new[] { keep, hidden, usePassword, split }) x.IsCheckedChanged += (_, _) => Refresh();
        name.TextChanged += (_, _) => Refresh();
        password.TextChanged += (_, _) => Refresh();

        StackPanel Row(string label, Control control) => new() { Spacing = 4, Children = { new TextBlock { Text = label, FontWeight = FontWeight.SemiBold }, control } };
        SendChoices? result = null;
        ok.Click += (_, _) => { Refresh(); result = c; dialog.Close(); };
        cancel.Click += (_, _) => dialog.Close();
        dialog.Content = new StackPanel
        {
            Margin = new Thickness(20),
            Spacing = 10,
            Children =
            {
                new TextBlock { Text = SendWithText.MenuTitle, FontWeight = FontWeight.SemiBold, FontSize = 16 },
                Row("Send as", sendAs),
                Row("Format", format),
                Row("Compression level", level),
                Row("Archive name", name),
                keep, hidden, usePassword, password,
                new TextBlock { Text = SendWithText.PasswordTip, FontSize = 12, TextWrapping = TextWrapping.Wrap, Opacity = 0.75 },
                split,
                Row("Send from", from),
                size,
                problem,
                new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, ok } },
            },
        };
        dialog.Opened += (_, _) => Refresh();
        if (AppServices.MainWindow is { IsVisible: true } owner) await dialog.ShowDialog(owner);
        else
        {
            var closed = new TaskCompletionSource();
            dialog.Closed += (_, _) => closed.TrySetResult();
            dialog.Show();
            await closed.Task;
        }
        return result;
    }
}
