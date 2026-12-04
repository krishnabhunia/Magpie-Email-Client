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
    /// <summary>Send was pressed while compressing: send as soon as the archives are attached.</summary>
    private bool _sendWhenReady;
    /// <summary>Parts 2…N of a split archive: each goes in its own email after this one is sent.</summary>
    private readonly List<string> _laterParts = new();
    private int _partCount;
    private string _partBase = "";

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
        var progress = new Progress<double>(v => card.Percent = v < 0 ? -1 : v * 100);
        try
        {
            var result = await ArchiveBuilder.BuildAsync(archive.Entries, archive.Plan, job, tools, progress, card.Cancel.Token);
            if (_closed || _queued) { _e.SendTemp.Discard(result.Files, _e.OutboxWaiting); return; }
            PendingArchives.Remove(card);
            if (result.Files.Count > 1)
            {
                _partCount = result.Files.Count;
                _laterParts.AddRange(result.Files.Skip(1));
                AddAttachments(result.Files.Take(1));
                Status = $"{card.Name} is in {_partCount} parts: this email carries part 1; parts 2–{_partCount} open in new emails after you send.";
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
            _sendWhenReady = false;
        }
        catch (Exception ex)
        {
            Log.Error("send with magpie: compress", ex);
            card.Error = "Could not compress: " + ex.Message;
            TryDeleteJob(job);
            _sendWhenReady = false;
        }
        finally { OnPropertyChanged(nameof(HasPendingArchives)); }
        if (_sendWhenReady && PendingArchives.Count == 0)
        {
            _sendWhenReady = false;
            await SendAsync(null, null);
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
    private bool HoldSendForArchives()
    {
        if (PendingArchives.Any(p => p.Error.Length > 0))
        {
            Status = "An archive could not be made. Remove its card (×) or send the files again from File Explorer.";
            return true;
        }
        if (PendingArchives.Count == 0) return false;
        _sendWhenReady = true;
        Status = "Will send as soon as compression finishes.";
        return true;
    }

    /// <summary>"(1 of 3)" on the subject when this email carries part 1 of a split archive. Called before Send's checks.</summary>
    private void PrepareFirstPartSubject()
    {
        if (_partCount <= 1 || _partBase.Length > 0) return;
        _partBase = string.IsNullOrWhiteSpace(Subject) ? "Files" : Subject.Trim();
        Subject = SendWithText.PartSubject(_partBase, 1, _partCount);
    }

    /// <summary>After this email was queued: the next part goes in a new email to the same people.</summary>
    private void OpenNextPart()
    {
        if (_laterParts.Count == 0 || From == null) return;
        var next = _laterParts[0];
        var rest = _laterParts.Skip(1).ToList();
        var index = _partCount - _laterParts.Count + 1;
        Views.ComposeWindow.OpenPart(From, SelectedSender?.Address ?? "", To, Cc, Bcc, _partBase, index, _partCount, next, rest);
    }

    /// <summary>Set up a window that carries one part of a split archive (part 2 onwards).</summary>
    public void SetPart(int index, int count, string baseSubject, IEnumerable<string> laterParts)
    {
        _partCount = count;
        _partBase = baseSubject;
        _laterParts.Clear();
        _laterParts.AddRange(laterParts);
        _ = index;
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
        Attachments.Where(a => !a.Carried && _e.SendTemp.Owns(a.Path)).Select(a => a.Path).Concat(_laterParts);
}
