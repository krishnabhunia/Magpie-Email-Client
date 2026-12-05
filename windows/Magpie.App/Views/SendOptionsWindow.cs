using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Magpie.Core.Models;
using Magpie.Core.SendWith;

namespace Magpie.App.Views;

/// <summary>
/// Design SM3: "Send with Magpie" → "Compress with options…" (also opens by itself when the email would be over the
/// account's size limit). Built in code. Null = Cancel.
/// </summary>
public static class SendOptionsWindow
{
    public static SendChoices? Ask(Window? owner, IReadOnlyList<string> paths, SendChoices start, SendMode mode,
        IReadOnlyList<Account> accounts, ArchiveTools tools, SendWithSettings settings, Action<SendChoices>? rememberAsDefault)
    {
        var c = new SendChoices
        {
            Separate = start.Separate, Format = start.Format, Level = start.Level, EachSeparately = start.EachSeparately,
            Name = start.Name, KeepFolderStructure = start.KeepFolderStructure, IncludeHidden = start.IncludeHidden,
            SkipSystemFiles = start.SkipSystemFiles, SplitWhenOverLimit = start.SplitWhenOverLimit, SplitBytes = start.SplitBytes,
            AccountId = start.AccountId,
        };
        Style S(string key) => (Style)Application.Current.FindResource(key);
        var w = new Window { Title = SendWithText.MenuTitle + " — Magpie", Width = 860, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize };
        w.Style = S("Window.Dialog");
        if (owner is { IsVisible: true }) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        var root = new DockPanel { Margin = new Thickness(22, 18, 22, 18) };
        var header = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
        var countText = new TextBlock { Style = S("Text.Caption"), VerticalAlignment = VerticalAlignment.Center };
        DockPanel.SetDock(countText, Dock.Right);
        header.Children.Add(countText);
        header.Children.Add(new TextBlock { Text = SendWithText.MenuTitle, Style = S("Text.Serif"), FontSize = 17 });
        DockPanel.SetDock(header, Dock.Top);
        root.Children.Add(header);

        var buttons = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 16, 0, 0) };
        var cancel = new Button { Content = "Cancel", IsCancel = true, Margin = new Thickness(0, 0, 8, 0), Style = S("Button.Secondary") };
        var ok = new Button { Content = "Compress & open in Magpie", IsDefault = true, Style = S("Button.Primary") };
        buttons.Children.Add(cancel);
        buttons.Children.Add(ok);
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(buttons);

        var body = new Grid();
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
        body.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(290) });
        root.Children.Add(body);

        var left = new StackPanel { Margin = new Thickness(0, 0, 20, 0) };
        body.Children.Add(left);
        var right = new StackPanel();
        Grid.SetColumn(right, 1);
        body.Children.Add(right);

        TextBlock Caption(string t) => new() { Text = t, FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 12, 0, 6) };
        RadioButton Chip(string text, string group, bool on) => new() { Content = text, GroupName = group, IsChecked = on, Style = S("Button.Chip"), Padding = new Thickness(14, 4, 14, 4), Margin = new Thickness(0, 0, 6, 0) };

        // Send as
        left.Children.Add(Caption("Send as"));
        var asRow = new StackPanel { Orientation = Orientation.Horizontal };
        var separate = Chip("Separate files", "as", c.Separate);
        var oneFile = Chip(c.EachSeparately ? "One ZIP per item" : "One compressed file", "as", !c.Separate);
        asRow.Children.Add(separate);
        asRow.Children.Add(oneFile);
        left.Children.Add(asRow);

        // Format
        var archivePart = new StackPanel();
        left.Children.Add(archivePart);
        archivePart.Children.Add(Caption("Format"));
        var formatRow = new WrapPanel();
        var formatButtons = new Dictionary<ArchiveFormat, RadioButton>();
        foreach (var f in Enum.GetValues<ArchiveFormat>())
        {
            var b = Chip(SendWithText.FormatName(f), "format", c.Format == f);
            if (!tools.Has(f)) { b.IsEnabled = false; b.ToolTip = SendWithText.ToolMissing(f); }
            formatButtons[f] = b;
            formatRow.Children.Add(b);
        }
        archivePart.Children.Add(formatRow);
        archivePart.Children.Add(Caption("Compression level"));
        var levelRow = new WrapPanel();
        var levelButtons = new Dictionary<ArchiveLevel, RadioButton>();
        foreach (var l in Enum.GetValues<ArchiveLevel>())
        {
            var b = Chip(SendWithText.LevelName(l), "level", c.Level == l);
            levelButtons[l] = b;
            levelRow.Children.Add(b);
        }
        archivePart.Children.Add(levelRow);
        archivePart.Children.Add(Caption("Archive name"));
        var name = new TextBox { Text = c.Name, Padding = new Thickness(8, 5, 8, 5), IsEnabled = !c.EachSeparately };
        AutomationName(name, "Archive name");
        archivePart.Children.Add(name);

        CheckBox Check(string text, bool on) => new() { Content = text, IsChecked = on, Margin = new Thickness(0, 8, 0, 0) };
        var keep = Check("Keep folder structure inside the archive", c.KeepFolderStructure);
        var hidden = Check("Include hidden and system files", c.IncludeHidden);
        var usePassword = Check("Protect with a password (AES-256; ZIP / 7Z / RAR)", false);
        var password = new PasswordBox { Padding = new Thickness(8, 5, 8, 5), Margin = new Thickness(24, 6, 0, 0), Visibility = Visibility.Collapsed };
        var passwordTip = new TextBlock { Text = SendWithText.PasswordTip, Style = S("Text.Caption"), Margin = new Thickness(24, 4, 0, 0), TextWrapping = TextWrapping.Wrap, Visibility = Visibility.Collapsed };
        var split = Check("Split into parts when over the account's limit (one email per part)", c.SplitWhenOverLimit);
        archivePart.Children.Add(keep);
        archivePart.Children.Add(hidden);
        archivePart.Children.Add(usePassword);
        archivePart.Children.Add(password);
        archivePart.Children.Add(passwordTip);
        archivePart.Children.Add(split);

        // Right: account, size estimate, temporary note
        right.Children.Add(Caption("Send from"));
        var from = new ComboBox { DisplayMemberPath = "Email", ItemsSource = accounts.Where(a => a.Enabled).ToList() };
        AutomationName(from, "Send from");
        from.SelectedItem = accounts.FirstOrDefault(a => a.Id == c.AccountId) ?? accounts.FirstOrDefault(a => a.Enabled);
        right.Children.Add(from);
        var sizeCard = new Border { Style = S("Card"), Padding = new Thickness(12), Margin = new Thickness(0, 14, 0, 0) };
        var sizePanel = new StackPanel();
        sizeCard.Child = sizePanel;
        right.Children.Add(sizeCard);
        var tempCard = new Border { Style = S("Card"), Padding = new Thickness(12), Margin = new Thickness(0, 12, 0, 0) };
        var tempPanel = new StackPanel();
        tempPanel.Children.Add(new TextBlock { Text = "Temporary file", FontWeight = FontWeights.SemiBold });
        tempPanel.Children.Add(new TextBlock { Text = "Built in Magpie's temporary folder. Your files are only read. Deleted automatically once the email is sent.", TextWrapping = TextWrapping.Wrap, Style = S("Text.Caption"), Margin = new Thickness(0, 4, 0, 0) });
        tempCard.Child = tempPanel;
        right.Children.Add(tempCard);
        var remember = Check("Remember as default", false);
        right.Children.Add(remember);
        var problem = new TextBlock { Foreground = (Brush)Application.Current.FindResource("Brush.Warning"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 10, 0, 0) };
        right.Children.Add(problem);

        // Walking folders is slow: remember each answer while the dialog is open.
        var collected = new Dictionary<string, List<ArchiveEntry>>();
        List<ArchiveEntry> Collect(IReadOnlyList<string> p, bool k, bool h, bool sys)
        {
            var key = string.Join("\n", p) + $"|{k}|{h}|{sys}";
            if (!collected.TryGetValue(key, out var list)) collected[key] = list = ArchiveBuilder.Collect(p, k, h, sys);
            return list;
        }

        void Read()
        {
            c.Separate = separate.IsChecked == true;
            c.Format = formatButtons.First(kv => kv.Value.IsChecked == true).Key;
            c.Level = levelButtons.First(kv => kv.Value.IsChecked == true).Key;
            c.Name = name.Text;
            c.KeepFolderStructure = keep.IsChecked == true;
            c.IncludeHidden = hidden.IsChecked == true;
            c.SkipSystemFiles = !c.IncludeHidden;
            c.SplitWhenOverLimit = split.IsChecked == true;
            c.AccountId = (from.SelectedItem as Account)?.Id ?? c.AccountId;
            c.Password = usePassword.IsChecked == true ? password.Password : null;
        }

        void Refresh()
        {
            Read();
            archivePart.IsEnabled = !c.Separate;
            archivePart.Opacity = c.Separate ? 0.5 : 1;
            var account = from.SelectedItem as Account;
            c.SplitBytes = SendPlanner.FittingPartBytes(account, settings);
            var pwOn = usePassword.IsChecked == true;
            password.Visibility = passwordTip.Visibility = pwOn ? Visibility.Visible : Visibility.Collapsed;
            var plan = SendPlanner.Build(paths, c, mode, Collect);
            var fileCount = plan.SeparateFiles.Count + plan.Archives.Sum(a => a.Entries.Count);
            countText.Text = $"{fileCount} {(fileCount == 1 ? "file" : "files")} · {Core.Mail.HtmlRenderer.FormatSize(plan.OriginalBytes)}";
            sizePanel.Children.Clear();
            sizePanel.Children.Add(new TextBlock { Text = "Size estimate", FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 0, 0, 6) });
            foreach (var (label, value) in SendPlanner.SizeLines(plan, c, account))
            {
                var row = new DockPanel { Margin = new Thickness(0, 2, 0, 0) };
                var v = new TextBlock { Text = value };
                DockPanel.SetDock(v, Dock.Right);
                row.Children.Add(v);
                row.Children.Add(new TextBlock { Text = label });
                sizePanel.Children.Add(row);
            }
            var advice = SendPlanner.LimitAdvice(plan, c, account);
            if (advice.Length > 0) sizePanel.Children.Add(new TextBlock { Text = advice, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 8, 0, 0), Foreground = (Brush)Application.Current.FindResource("Brush.Warning") });
            else sizePanel.Children.Add(new TextBlock { Text = "Fits in one email.", Margin = new Thickness(0, 8, 0, 0), Style = S("Text.Caption") });

            string why = "";
            if (fileCount == 0) why = "There is nothing to send: the files are empty, hidden or gone.";
            else if (!c.Separate && !tools.Has(c.Format, pwOn)) why = pwOn && !ArchiveTools.SupportsPassword(c.Format) ? SendWithText.PasswordNeeds7Zip : SendWithText.ToolMissing(c.Format);
            else if (pwOn && string.IsNullOrEmpty(password.Password)) why = "Type the password, or untick “Protect with a password”.";
            else if (from.SelectedItem == null) why = "Add an account first.";
            problem.Text = why;
            ok.IsEnabled = why.Length == 0;
            ok.Content = c.Separate ? "Open in Magpie" : "Compress & open in Magpie";
        }

        foreach (var b in formatButtons.Values.Concat(levelButtons.Values).Concat(new[] { separate, oneFile })) b.Checked += (_, _) => Refresh();
        foreach (var cb in new[] { keep, hidden, usePassword, split }) { cb.Checked += (_, _) => Refresh(); cb.Unchecked += (_, _) => Refresh(); }
        name.TextChanged += (_, _) => Refresh();
        password.PasswordChanged += (_, _) => Refresh();
        from.SelectionChanged += (_, _) => Refresh();

        SendChoices? result = null;
        ok.Click += (_, _) =>
        {
            Read();
            if (remember.IsChecked == true) rememberAsDefault?.Invoke(c);
            result = c;
            w.DialogResult = true;
        };
        w.Content = root;
        w.Loaded += (_, _) => { Refresh(); if (name.IsEnabled) { name.Focus(); name.SelectAll(); } };
        w.ShowDialog();
        return result;
    }

    private static void AutomationName(DependencyObject o, string text) => System.Windows.Automation.AutomationProperties.SetName(o, text);
}
