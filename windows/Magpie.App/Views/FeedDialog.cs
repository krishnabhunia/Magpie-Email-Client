using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using Magpie.App.Services;
using Magpie.Core.Feeds;
using Magpie.Core.Settings;

namespace Magpie.App.Views;

/// <summary>
/// Design RS1 (section 3.5): "Add a feed" and "Edit feed". Type the address of a site or of a feed and press Look:
/// Magpie lists the feeds the page offers with the newest title of each, so the right one is picked before it is
/// added. Built in code; the names are for the smoke test.
/// </summary>
public static class FeedDialog
{
    /// <summary>Does the looking (the smoke test replaces it, so no site is asked).</summary>
    public static Func<string, CancellationToken, Task<FeedLook>> Looker { get; set; } =
        (typed, ct) => FeedFinder.LookAsync(AppServices.Engine.Feeds.Client, typed, ct);

    /// <summary>Opens "Add a feed". Returns the feed that was added, or null.</summary>
    public static Feed? Add(Window? owner, string folder = "", string address = "")
    {
        var w = Build(owner, null, folder, address, out var result);
        w.ShowDialog();
        return result();
    }

    /// <summary>Opens "Edit feed" for a feed of the list. True when it was saved.</summary>
    public static bool Edit(Window? owner, Feed feed)
    {
        var w = Build(owner, feed, feed.Folder, feed.Url, out var result);
        w.ShowDialog();
        return result() != null;
    }

    /// <summary>The window, not shown yet (the smoke test fills and presses it).</summary>
    public static Window Build(Window? owner, Feed? editing, string folder, string address, out Func<Feed?> result)
    {
        var e = AppServices.Engine;
        var book = e.Config.Feeds;
        var isNew = editing == null;
        var w = new Window
        {
            Title = (isNew ? FeedText.AddTitle : FeedText.EditTitle) + " — Magpie", Width = 520, SizeToContent = SizeToContent.Height, ResizeMode = ResizeMode.NoResize,
        };
        w.Style = (Style)Application.Current.FindResource("Window.Dialog");
        NameScope.SetNameScope(w, new NameScope());   // a window built in code has none, and RegisterName needs one
        if (owner is { IsVisible: true }) { w.Owner = owner; w.WindowStartupLocation = WindowStartupLocation.CenterOwner; }
        else w.WindowStartupLocation = WindowStartupLocation.CenterScreen;

        Style S(string key) => (Style)Application.Current.FindResource(key);
        T Named<T>(T element, string name, string? spoken = null) where T : FrameworkElement
        {
            element.Name = name;
            w.RegisterName(name, element);
            if (spoken != null) AutomationProperties.SetName(element, spoken);
            return element;
        }

        var panel = new StackPanel { Margin = new Thickness(22, 18, 22, 6) };
        panel.Children.Add(new TextBlock { Text = isNew ? FeedText.AddTitle : FeedText.EditTitle, Style = S("Text.Serif"), FontSize = 17, Margin = new Thickness(0, 0, 0, 8) });

        // ── the address and Look ──
        panel.Children.Add(new TextBlock { Text = FeedText.AddressLabel, Style = S("Text.Caption"), Margin = new Thickness(0, 8, 0, 4) });
        var addressRow = new DockPanel();
        var look = Named(new Button { Content = FeedText.Look, Style = S("Button.Secondary"), Margin = new Thickness(8, 0, 0, 0), MinWidth = 72 }, "FeedLook");
        DockPanel.SetDock(look, Dock.Right);
        var addressBox = Named(new TextBox { Text = address, Style = S("TextBox.Field"), IsReadOnly = !isNew }, "FeedAddress", FeedText.AddressLabel);
        if (isNew) addressRow.Children.Add(look);
        addressRow.Children.Add(addressBox);
        panel.Children.Add(addressRow);

        var status = Named(new TextBlock { TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 6, 0, 0), Visibility = Visibility.Collapsed }, "FeedLookStatus");
        panel.Children.Add(status);
        void Say(string text, bool problem)
        {
            status.Text = text;
            status.Visibility = text.Length == 0 ? Visibility.Collapsed : Visibility.Visible;
            status.SetResourceReference(TextBlock.ForegroundProperty, problem ? "Brush.Danger" : "Brush.Text.Secondary");
        }

        // ── "This page offers 2 feeds" ──
        var offersHead = Named(new TextBlock { Style = S("Text.Caption"), FontWeight = FontWeights.SemiBold, Margin = new Thickness(0, 10, 0, 4), Visibility = Visibility.Collapsed }, "FeedOffersHead");
        var offersList = Named(new StackPanel { Visibility = Visibility.Collapsed }, "FeedOffers");
        panel.Children.Add(offersHead);
        panel.Children.Add(offersList);

        TextBox Field(string label, string value, string name)
        {
            panel.Children.Add(new TextBlock { Text = label, Style = S("Text.Caption"), Margin = new Thickness(0, 10, 0, 4) });
            var box = Named(new TextBox { Text = value, Style = S("TextBox.Field") }, name, label);
            panel.Children.Add(box);
            return box;
        }
        ComboBox Choice(string label, IReadOnlyList<string> words, int selected, string name)
        {
            panel.Children.Add(new TextBlock { Text = label, Style = S("Text.Caption"), Margin = new Thickness(0, 10, 0, 4) });
            var box = Named(new ComboBox { ItemsSource = words, SelectedIndex = Math.Clamp(selected, 0, Math.Max(0, words.Count - 1)), Padding = new Thickness(8, 4, 8, 4) }, name, label);
            panel.Children.Add(box);
            return box;
        }

        var nameBox = Field(FeedText.NameLabel, editing?.Name ?? "", "FeedName");
        var nameTyped = !isNew;
        nameBox.TextChanged += (_, _) => { if (nameBox.IsKeyboardFocusWithin) nameTyped = true; };

        var folders = new List<string> { "" };
        folders.AddRange(book.Folders);
        if (folder.Length > 0 && !folders.Contains(folder, StringComparer.OrdinalIgnoreCase)) folders.Add(folder);
        var folderBox = Choice(FeedText.FolderLabel, folders.Select(f => f.Length == 0 ? FeedText.NoFolder : f).ToList(),
            Math.Max(0, folders.FindIndex(f => f.Equals(folder, StringComparison.OrdinalIgnoreCase))), "FeedFolder");

        var checks = FeedSettings.CheckChoices.ToList();
        var checkBox = Choice(FeedText.CheckLabel, checks.Select(FeedText.CheckChoice).ToList(), checks.IndexOf(editing?.CheckMinutes ?? book.CheckMinutes), "FeedCheck");
        var keeps = FeedSettings.KeepChoices.ToList();
        var keepBox = Choice(FeedText.KeepLabel, keeps.Select(FeedText.KeepChoice).ToList(), keeps.IndexOf(editing?.KeepDays ?? book.KeepDays), "FeedKeep");
        var pictures = new[] { FeedPictures.Default, FeedPictures.Always, FeedPictures.Never };
        var picturesBox = Choice(FeedText.PicturesLabel, pictures.Select(p => FeedText.PicturesChoice(p, forOneFeed: true)).ToList(),
            Array.IndexOf(pictures, editing?.Pictures ?? FeedPictures.Default), "FeedPicturesChoice");
        var notifyBox = Choice(FeedText.NotifyLabel, new[] { FeedText.No, FeedText.Yes }, editing?.Notify == true ? 1 : 0, "FeedNotify");

        panel.Children.Add(new TextBlock { Text = FeedText.PrivacyNote, Style = S("Text.Caption"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 14, 0, 0) });

        // ── Look ──
        FeedOffer? picked = null;
        CancellationTokenSource? looking = null;
        void Pick(FeedOffer offer)
        {
            picked = offer;
            if (!nameTyped || nameBox.Text.Trim().Length == 0) nameBox.Text = offer.Name.Length > 0 ? offer.Name : FeedBook.NameFromAddress(offer.Url);
        }
        void ShowOffers(FeedLook found)
        {
            offersList.Children.Clear();
            picked = null;
            if (found.Problem.Length > 0 || found.Offers.Count == 0)
            {
                offersHead.Visibility = offersList.Visibility = Visibility.Collapsed;
                Say(found.Problem.Length > 0 ? found.Problem : FeedText.NoFeedsOnPage, problem: true);
                return;
            }
            Say("", false);
            var now = DateTimeOffset.Now;
            offersHead.Text = FeedText.Offers(found.Offers.Count);
            offersHead.Visibility = found.FromPage ? Visibility.Visible : Visibility.Collapsed;
            offersList.Visibility = Visibility.Visible;
            foreach (var offer in found.Offers)
            {
                var words = new StackPanel();
                words.Children.Add(new TextBlock { Text = offer.Name.Length > 0 ? offer.Name : offer.Url, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
                words.Children.Add(new TextBlock { Text = FeedText.Newest(offer.NewestTitle, offer.NewestWhen, now), Style = S("Text.Caption"), TextTrimming = TextTrimming.CharacterEllipsis });
                var radio = new RadioButton { Content = words, GroupName = "FeedOffer", Margin = new Thickness(0, 4, 0, 4), Tag = offer, ToolTip = offer.Url };
                radio.Checked += (_, _) => Pick(offer);
                offersList.Children.Add(radio);
            }
            ((RadioButton)offersList.Children[0]).IsChecked = true;
        }
        async Task LookAsync()
        {
            looking?.Cancel();
            var mine = looking = new CancellationTokenSource();
            look.IsEnabled = false;
            look.Content = FeedText.Looking;
            Say("", false);
            try
            {
                var found = await Looker(addressBox.Text, mine.Token);
                if (!mine.IsCancellationRequested) ShowOffers(found);
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Magpie.Core.Log.Warn("Add a feed: " + ex.Message);
                if (!mine.IsCancellationRequested) Say(FeedText.NoAnswer, problem: true);
            }
            finally
            {
                if (ReferenceEquals(looking, mine)) { look.IsEnabled = true; look.Content = FeedText.Look; }
            }
        }
        look.Click += async (_, _) => await LookAsync();
        addressBox.TextChanged += (_, _) =>
        {
            if (!isNew) return;
            picked = null;   // another address: what was found no longer counts
            offersHead.Visibility = offersList.Visibility = Visibility.Collapsed;
            // A look that is still on its way was for the old address: its answer must not pick a feed.
            if (looking is { IsCancellationRequested: false } pending)
            {
                pending.Cancel();
                looking = null;
                look.IsEnabled = true;
                look.Content = FeedText.Look;
            }
        };
        addressBox.PreviewKeyDown += async (_, k) =>
        {
            if (!isNew || k.Key != Key.Enter) return;
            k.Handled = true;   // Enter in the address box looks; it never adds
            await LookAsync();
        };

        // ── the buttons ──
        Feed? done = null;
        var buttons = Named(new DockPanel { Margin = new Thickness(22, 10, 22, 18), LastChildFill = false }, "FeedButtons");
        var ok = Named(new Button { Content = isNew ? FeedText.AddButton : FeedText.SaveButton, Style = S("Button.Primary"), MinWidth = 96 }, "FeedOk");
        var cancel = Named(new Button { Content = FeedText.Cancel, IsCancel = true, Style = S("Button.Secondary"), Margin = new Thickness(0, 0, 8, 0), MinWidth = 80 }, "FeedCancel");
        DockPanel.SetDock(ok, Dock.Right);
        DockPanel.SetDock(cancel, Dock.Right);
        buttons.Children.Add(ok);
        buttons.Children.Add(cancel);

        ok.Click += (_, _) =>
        {
            var name = nameBox.Text.Trim();
            var inFolder = folders[Math.Max(0, folderBox.SelectedIndex)];
            var check = checks[Math.Max(0, checkBox.SelectedIndex)];
            var keep = keeps[Math.Max(0, keepBox.SelectedIndex)];
            var shows = pictures[Math.Max(0, picturesBox.SelectedIndex)];
            var notify = notifyBox.SelectedIndex == 1;
            if (isNew)
            {
                if (picked == null) { Say(FeedText.LookFirst, problem: true); return; }
                var feed = FeedBook.NewFeed(book, picked.Url, name.Length > 0 ? name : picked.Name, picked.Site, inFolder);
                feed.CheckMinutes = check;
                feed.KeepDays = keep;
                feed.Pictures = shows;
                feed.Notify = notify;
                var added = e.Feeds.Add(feed, out var problem);
                if (added == null) { Say(problem, problem: true); return; }
                done = added;
            }
            else
            {
                if (name.Length == 0) { Say(FeedText.NameNeeded, problem: true); return; }
                editing!.Name = name;
                editing.Folder = inFolder;
                editing.CheckMinutes = check;
                editing.KeepDays = keep;
                editing.Pictures = shows;
                editing.Notify = notify;
                e.Feeds.Saved();
                done = editing;
            }
            w.Close();
        };
        w.Closed += (_, _) => looking?.Cancel();
        // A page may offer many feeds: the window never grows past the screen, its fields scroll, and the buttons stay
        // in view under them.
        w.MaxHeight = Math.Max(360, SystemParameters.WorkArea.Height - 40);
        var scroll = Named(new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
            Focusable = false }, "FeedScroll");
        var root = new DockPanel();
        DockPanel.SetDock(buttons, Dock.Bottom);
        root.Children.Add(buttons);
        root.Children.Add(scroll);
        w.Content = root;
        w.Loaded += (_, _) => { if (isNew) addressBox.Focus(); else nameBox.Focus(); };
        result = () => done;
        return w;
    }
}
