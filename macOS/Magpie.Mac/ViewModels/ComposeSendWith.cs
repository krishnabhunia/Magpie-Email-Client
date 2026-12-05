using Magpie.Core;
using Magpie.Core.SendWith;

namespace Magpie.Mac.ViewModels;

/// <summary>Design SM4 on the Mac: archives built for this message after it opened; Send waits for them.</summary>
public sealed partial class ComposeViewModel
{
    private readonly List<CancellationTokenSource> _building = new();
    private int _failedArchives;
    private (bool Pending, DateTimeOffset? When) _sendWhenReady;
    private readonly List<string> _laterParts = new();
    private readonly List<string> _buildingJobs = new();
    private bool _carriesPart;
    private int _partIndex = 1;
    private int _partCount;
    private string _partBase = "";

    public async void BuildArchive(PlannedArchive archive, ArchiveTools tools)
    {
        var cts = new CancellationTokenSource();
        _building.Add(cts);
        var job = E.SendTemp.NewJob();
        _buildingJobs.Add(job);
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
                var parts = result.Files.ToList();
                if (!_carriesPart) { _carriesPart = true; await AddAttachmentsAsync(parts.Take(1)); parts.RemoveAt(0); }
                _laterParts.AddRange(parts);
                Status = $"{archive.FileName} is in {result.Files.Count} parts: one part per email; the next ones open in new emails after you send.";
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
            _sendWhenReady = default;
        }
        catch (Exception ex)
        {
            Log.Error("send with magpie: compress", ex);
            TryDelete(job);
            _failedArchives++;
            _sendWhenReady = default;
            Status = "Could not compress: " + ex.Message;
        }
        finally { _building.Remove(cts); _buildingJobs.Remove(job); }
        if (_sendWhenReady.Pending && _building.Count == 0)
        {
            var when = _sendWhenReady.When;
            _sendWhenReady = default;
            await SendAsync(when);
        }
    }

    private static void TryDelete(string job)
    {
        try { if (Directory.Exists(job)) Directory.Delete(job, true); } catch (Exception ex) { Log.Warn("send with magpie: " + ex.Message); }
    }

    public bool ArchivesBuilding => _building.Count > 0;

    private bool HoldSendForArchives(DateTimeOffset? when)
    {
        if (_failedArchives > 0)
        {
            Status = "An archive could not be made. Send the files again from Finder, or send without it by removing the problem first.";
            _failedArchives = 0;   // a second press sends what is attached
            return true;
        }
        if (_building.Count == 0) return false;
        _sendWhenReady = (true, when);
        Status = "Will send as soon as compression finishes.";
        return true;
    }

    private void PrepareFirstPartSubject()
    {
        if (!_carriesPart || _laterParts.Count == 0 || _partBase.Length > 0) return;
        _partCount = 1 + _laterParts.Count;
        _partBase = string.IsNullOrWhiteSpace(Subject) ? "Files" : Subject.Trim();
        Subject = SendWithText.PartSubject(_partBase, 1, _partCount);
    }

    private void OpenNextPart()
    {
        if (_laterParts.Count == 0 || From == null) return;
        var index = _partIndex + 1;
        Views.ComposeWindow.OpenPart(From, SelectedSender?.Address ?? "", To, Cc, Bcc, _partBase, index, _partCount, _laterParts[0], _laterParts.Skip(1).ToList());
    }

    public void SetPart(int index, int count, string baseSubject, IEnumerable<string> laterParts)
    {
        _partIndex = index;
        _carriesPart = true;
        _partCount = count;
        _partBase = baseSubject;
        _laterParts.Clear();
        _laterParts.AddRange(laterParts);
    }

    /// <summary>Temporary archives this window holds or is building (Settings → Clean now leaves them alone).</summary>
    public IEnumerable<string> TemporaryPaths =>
        Attachments.Where(a => !a.Carried && E.SendTemp.Owns(a.Path)).Select(a => a.Path).Concat(_laterParts)
            .Concat(_buildingJobs.Select(j => Path.Combine(j, "building")));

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
