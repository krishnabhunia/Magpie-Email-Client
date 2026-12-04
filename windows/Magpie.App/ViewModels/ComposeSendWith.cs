using System.Collections.ObjectModel;
using System.IO;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Magpie.App.Services;
using Magpie.Core;
using Magpie.Core.Mail;
using Magpie.Core.SendWith;

namespace Magpie.App.ViewModels;

/// <summary>Design SM4: an archive being built for this message ("Compressing 3 files… 64%").</summary>
public sealed partial class PendingArchive : ObservableObject
{
    public required string Name { get; init; }
    public required int FileCount { get; init; }
    public required long OriginalBytes { get; init; }
    public string Kind => SendWithText.FormatName(Format);
    public required ArchiveFormat Format { get; init; }
    public CancellationTokenSource Cancel { get; } = new();
    /// <summary>0–100; -1 while the tool gives no progress.</summary>
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(Indeterminate), nameof(StatusText))] private double _percent;
    [ObservableProperty] [NotifyPropertyChangedFor(nameof(StatusText))] private string _error = "";
    public bool Indeterminate => Percent < 0;
    public string StatusText => Error.Length > 0 ? Error
        : Percent < 0 ? $"Compressing {FileCount} {(FileCount == 1 ? "file" : "files")}…"
        : SendWithText.Compressing(FileCount, (int)Math.Round(Percent));
    public string Chip => SendWithText.TemporaryChip;
}

public partial class ComposeViewModel
{
    /// <summary>Design SM4: archives still being built for this message (cards above the attachments).</summary>
    public ObservableCollection<PendingArchive> PendingArchives { get; } = new();
    public bool HasPendingArchives => PendingArchives.Count > 0;
    /// <summary>Send (or Send later) was pressed while compressing: these are its choices, used once the archives are attached.</summary>
    private (DateTimeOffset? When, DateTimeOffset? Remind, bool Archive)? _sendWhenReady;
    /// <summary>Parts of split archives that go in later emails, in order (from every archive of this message).</summary>
    private readonly List<string> _laterParts = new();
    /// <summary>This email carries one part of a split archive (only one per email, so each stays under the limit).</summary>
    private bool _carriesPart;
    private int _partIndex = 1;
    private int _partCount;
    private string _partBase = "";
    /// <summary>Job folders whose archive is still being built (Settings → Clean now leaves them alone).</summary>
    private readonly List<string> _buildingJobs = new();

    /// <summary>Starts building <paramref name="archive"/> in a new temporary job folder; attaches it when done.</summary>
    public async void BuildArchive(PlannedArchive archive, ArchiveTools tools)
    {
        var card = new PendingArchive
        {
            Name = archive.FileName, FileCount = archive.Entries.Count, OriginalBytes = archive.OriginalBytes, Format = archive.Plan.Format,
        };
        PendingArchives.Add(card);
        OnPropertyChanged(nameof(HasPendingArchives));
        var job = _e.SendTemp.NewJob();
        _buildingJobs.Add(job);
        var progress = new Progress<double>(v => card.Percent = v < 0 ? -1 : v * 100);
        try
        {
            var result = await ArchiveBuilder.BuildAsync(archive.Entries, archive.Plan, job, tools, progress, card.Cancel.Token);
            if (_closed || _queued) { _e.SendTemp.Discard(result.Files, _e.OutboxWaiting); return; }
            PendingArchives.Remove(card);
            if (result.Files.Count > 1)
            {
                // One part per email: the first split part rides here, every other part (of every archive) later.
                var parts = result.Files.ToList();
                if (!_carriesPart) { _carriesPart = true; AddAttachments(parts.Take(1)); parts.RemoveAt(0); }
                _laterParts.AddRange(parts);
                Status = $"{card.Name} is in {result.Files.Count} parts: one part per email; the next ones open in new emails after you send.";
            }
            else
            {
                AddAttachments(result.Files);
                Status = SendWithText.Ready(result.OriginalBytes, result.ResultBytes);
            }
        }
        catch (OperationCanceledException)
        {
            PendingArchives.Remove(card);
            TryDeleteJob(job);
            Status = "Compression cancelled.";
            _sendWhenReady = null;
        }
        catch (Exception ex)
        {
            Log.Error("send with magpie: compress", ex);
            card.Error = "Could not compress: " + ex.Message;
            TryDeleteJob(job);
            _sendWhenReady = null;
        }
        finally { _buildingJobs.Remove(job); OnPropertyChanged(nameof(HasPendingArchives)); }
        if (_sendWhenReady is { } send && PendingArchives.Count == 0)
        {
            _sendWhenReady = null;
            await SendAsync(send.When, send.Remind, send.Archive);
        }
    }

    [RelayCommand]
    private void CancelArchive(PendingArchive? card)
    {
        if (card == null) return;
        if (card.Error.Length > 0) { PendingArchives.Remove(card); OnPropertyChanged(nameof(HasPendingArchives)); return; }
        card.Cancel.Cancel();
    }

    private void TryDeleteJob(string job)
    {
        try { if (Directory.Exists(job)) Directory.Delete(job, true); } catch (Exception ex) { Log.Warn("send with magpie: " + ex.Message); }
    }

    /// <summary>True (and Send is held) while an archive is still being built.</summary>
    /// <summary>True while an archive is still being built (closing waits too).</summary>
    public bool ArchivesBuilding => PendingArchives.Any(p => p.Error.Length == 0);

    private bool HoldSendForArchives(DateTimeOffset? when, DateTimeOffset? remind, bool archiveAfterSend)
    {
        if (PendingArchives.Any(p => p.Error.Length > 0))
        {
            Status = "An archive could not be made. Remove its card (×) or send the files again from File Explorer.";
            return true;
        }
        if (PendingArchives.Count == 0) return false;
        _sendWhenReady = (when, remind, archiveAfterSend);
        Status = "Will send as soon as compression finishes.";
        return true;
    }

    /// <summary>"(1 of 3)" on the subject when this email carries part 1 of a split archive. Called before Send's checks.</summary>
    private void PrepareFirstPartSubject()
    {
        if (!_carriesPart || _laterParts.Count == 0 || _partBase.Length > 0) return;
        _partCount = 1 + _laterParts.Count;   // every build has finished: Send waits for them
        _partBase = string.IsNullOrWhiteSpace(Subject) ? "Files" : Subject.Trim();
        Subject = SendWithText.PartSubject(_partBase, 1, _partCount);
    }

    /// <summary>After this email was queued: the next part goes in a new email to the same people.</summary>
    private void OpenNextPart()
    {
        if (_laterParts.Count == 0 || From == null) return;
        var next = _laterParts[0];
        var rest = _laterParts.Skip(1).ToList();
        var index = _partIndex + 1;
        Views.ComposeWindow.OpenPart(From, SelectedSender?.Address ?? "", To, Cc, Bcc, _partBase, index, _partCount, next, rest);
    }

    /// <summary>Set up a window that carries one part of a split archive (part 2 onwards).</summary>
    public void SetPart(int index, int count, string baseSubject, IEnumerable<string> laterParts)
    {
        _partIndex = index;
        _partCount = count;
        _partBase = baseSubject;
        _carriesPart = true;
        _laterParts.Clear();
        _laterParts.AddRange(laterParts);
    }

    /// <summary>Discard: the temporary archives of this window go now (never one a queued email still needs).</summary>
    private void DiscardTemporaryArchives()
    {
        foreach (var p in PendingArchives) p.Cancel.Cancel();
        var temp = Attachments.Where(a => !a.Carried && _e.SendTemp.Owns(a.Path)).Select(a => a.Path).Concat(_laterParts).ToList();
        if (temp.Count > 0) _e.SendTemp.Discard(temp, _e.OutboxWaiting);
    }

    /// <summary>Temporary archives this window holds (Settings → Clean now leaves them alone).</summary>
    public IEnumerable<string> TemporaryPaths =>
        Attachments.Where(a => !a.Carried && _e.SendTemp.Owns(a.Path)).Select(a => a.Path).Concat(_laterParts)
            .Concat(_buildingJobs.Select(j => Path.Combine(j, "building")));
}
