using Magpie.Core;
using Magpie.Core.SendWith;

namespace Magpie.Mac.ViewModels;

/// <summary>Design SM4 on the Mac: archives built for this message after it opened; Send waits for them.</summary>
public sealed partial class ComposeViewModel
{
    private readonly List<CancellationTokenSource> _building = new();
    private int _failedArchives;
    private bool _sendWhenReady;
    private readonly List<string> _laterParts = new();
    private int _partCount;
    private string _partBase = "";

    public async void BuildArchive(PlannedArchive archive, ArchiveTools tools)
    {
        var cts = new CancellationTokenSource();
        _building.Add(cts);
        var job = E.SendTemp.NewJob();
        var count = archive.Entries.Count;
        var progress = new Progress<double>(v => Status = v < 0
            ? $"{archive.FileName}: compressing {count} {(count == 1 ? "file" : "files")}… · {SendWithText.TemporaryChip}"
            : $"{archive.FileName}: {SendWithText.Compressing(count, (int)Math.Round(v * 100))} · {SendWithText.TemporaryChip}");
        try
        {
            var result = await ArchiveBuilder.BuildAsync(archive.Entries, archive.Plan, job, tools, progress, cts.Token);
            if (_detached || _queued) { E.SendTemp.Discard(result.Files, E.OutboxWaiting); return; }
            if (result.Files.Count > 1)
            {
                _partCount = result.Files.Count;
                _laterParts.AddRange(result.Files.Skip(1));
                await AddAttachmentsAsync(result.Files.Take(1));
                Status = $"{archive.FileName} is in {_partCount} parts: this email carries part 1; the others open in new emails after you send.";
            }
            else
            {
                await AddAttachmentsAsync(result.Files);
                Status = SendWithText.Ready(result.OriginalBytes, result.ResultBytes) + " · " + SendWithText.TemporaryChip;
            }
        }
        catch (OperationCanceledException)
        {
            TryDelete(job);
            Status = "Compression cancelled.";
            _sendWhenReady = false;
        }
        catch (Exception ex)
        {
            Log.Error("send with magpie: compress", ex);
            TryDelete(job);
            _failedArchives++;
            _sendWhenReady = false;
            Status = "Could not compress: " + ex.Message;
        }
        finally { _building.Remove(cts); }
        if (_sendWhenReady && _building.Count == 0)
        {
            _sendWhenReady = false;
            await SendAsync(null);
        }
    }

    private static void TryDelete(string job)
    {
        try { if (Directory.Exists(job)) Directory.Delete(job, true); } catch (Exception ex) { Log.Warn("send with magpie: " + ex.Message); }
    }

    private bool HoldSendForArchives()
    {
        if (_failedArchives > 0)
        {
            Status = "An archive could not be made. Send the files again from Finder, or send without it by removing the problem first.";
            _failedArchives = 0;   // a second press sends what is attached
            return true;
        }
        if (_building.Count == 0) return false;
        _sendWhenReady = true;
        Status = "Will send as soon as compression finishes.";
        return true;
    }

    private void PrepareFirstPartSubject()
    {
        if (_partCount <= 1 || _partBase.Length > 0) return;
        _partBase = string.IsNullOrWhiteSpace(Subject) ? "Files" : Subject.Trim();
        Subject = SendWithText.PartSubject(_partBase, 1, _partCount);
    }

    private void OpenNextPart()
    {
        if (_laterParts.Count == 0 || From == null) return;
        var index = _partCount - _laterParts.Count + 1;
        Views.ComposeWindow.OpenPart(From, SelectedSender?.Address ?? "", To, Cc, Bcc, _partBase, index, _partCount, _laterParts[0], _laterParts.Skip(1).ToList());
    }

    public void SetPart(int count, string baseSubject, IEnumerable<string> laterParts)
    {
        _partCount = count;
        _partBase = baseSubject;
        _laterParts.Clear();
        _laterParts.AddRange(laterParts);
    }

    private void CancelArchives()
    {
        foreach (var c in _building.ToList()) c.Cancel();
    }

    private void DiscardTemporaryArchives()
    {
        CancelArchives();
        var temp = Attachments.Where(a => !a.Carried && E.SendTemp.Owns(a.Path)).Select(a => a.Path).Concat(_laterParts).ToList();
        if (temp.Count > 0) E.SendTemp.Discard(temp, E.OutboxWaiting);
    }
}
