using Magpie.Core.Updates;
using Xunit;

namespace Magpie.Core.Tests;

/// <summary>
/// 34.0.1 (#224): going back to the previous version renamed Magpie.exe once. When another program had the file
/// open at that moment, Windows refused the rename (error 32, "being used by another process") and the whole
/// recovery stopped — about 2 runs in 100 of the lifecycle smoke test, and on a real PC the same way. The rename
/// now waits a few seconds for the file. Only that one refusal is waited for, and the last one is still reported.
/// The move and the wait are handed in here, so no test really waits.
/// </summary>
public class Release3401Tests
{
    private const int FileNotFound = unchecked((int)0x80070002);
    private const int LockViolation = unchecked((int)0x80070021);

    private static IOException InUse() =>
        new("The process cannot access the file because it is being used by another process.", SelfUpdate.FileInUse);

    /// <summary>A move that is refused with the errors given, one per try, and works once they are used up.</summary>
    private sealed class Mover(params Exception[] refusals)
    {
        public int Tries { get; private set; }
        public List<TimeSpan> Waits { get; } = [];
        public string? From { get; private set; }
        public string? To { get; private set; }

        public void Move(string from, string to)
        {
            (From, To) = (from, to);
            if (Tries++ < refusals.Length) throw refusals[Tries - 1];
        }

        public void Wait(TimeSpan pause) => Waits.Add(pause);

        public void Run() => SelfUpdate.MoveWhenFree("Magpie.exe", "Magpie.exe.failed", Move, Wait);
    }

    private static TimeSpan Ms(int ms) => TimeSpan.FromMilliseconds(ms);

    [Fact]
    public void A_file_that_is_free_is_moved_at_once()
    {
        var mover = new Mover();
        mover.Run();
        Assert.Equal(1, mover.Tries);
        Assert.Empty(mover.Waits);
        Assert.Equal(("Magpie.exe", "Magpie.exe.failed"), (mover.From, mover.To));
    }

    [Fact]
    public void A_file_that_is_let_go_is_moved_on_the_third_try()
    {
        var mover = new Mover(InUse(), InUse());
        mover.Run();
        Assert.Equal(3, mover.Tries);
        Assert.Equal(new[] { Ms(100), Ms(200) }, mover.Waits);
    }

    [Fact]
    public void The_seventh_wait_is_the_last_and_the_eighth_try_can_still_work()
    {
        var mover = new Mover(Enumerable.Range(0, 7).Select(_ => (Exception)InUse()).ToArray());
        mover.Run();
        Assert.Equal(8, mover.Tries);
        Assert.Equal(SelfUpdate.MoveWaits, mover.Waits);
    }

    [Fact]
    public void A_file_that_stays_in_use_is_reported_after_eight_tries_with_the_error_Windows_gave()
    {
        var refusals = Enumerable.Range(0, 12).Select(_ => (Exception)InUse()).ToArray();
        var mover = new Mover(refusals);
        var thrown = Assert.Throws<IOException>(mover.Run);
        Assert.Same(refusals[7], thrown);                       // the eighth refusal itself, not a new error and not "false"
        Assert.Equal(SelfUpdate.FileInUse, thrown.HResult);
        Assert.Equal(8, mover.Tries);
        Assert.Equal(SelfUpdate.MoveWaits, mover.Waits);        // no wait after the last try
    }

    [Fact]
    public void The_waits_are_the_ones_that_were_agreed()
    {
        Assert.Equal(new[] { Ms(100), Ms(200), Ms(400), Ms(800), Ms(1000), Ms(1000), Ms(1000) }, SelfUpdate.MoveWaits);
        Assert.Equal(TimeSpan.FromSeconds(4.5), SelfUpdate.MoveWaits.Aggregate(TimeSpan.Zero, (sum, pause) => sum + pause));
        Assert.Equal(unchecked((int)0x80070020), SelfUpdate.FileInUse);
    }

    public static TheoryData<Exception> OtherFaults => new()
    {
        new IOException("The system cannot find the file specified.", FileNotFound),
        new FileNotFoundException("Could not find file 'Magpie.exe'."),
        new DirectoryNotFoundException("Could not find a part of the path."),
        new IOException("The process cannot access the file because another process has locked a portion of the file.", LockViolation),
        new IOException("An input or output error with no Windows number."),
        new InvalidOperationException("Not a file error at all."),
    };

    [Theory]
    [MemberData(nameof(OtherFaults))]
    public void Any_other_fault_is_reported_at_once(Exception fault)
    {
        var mover = new Mover(fault);
        var thrown = Assert.ThrowsAny<Exception>(mover.Run);
        Assert.Same(fault, thrown);
        Assert.Equal(1, mover.Tries);
        Assert.Empty(mover.Waits);
    }

    [Fact]
    public void Access_denied_is_not_waited_for()
    {
        var denied = new UnauthorizedAccessException("Access to the path 'Magpie.exe' is denied.");
        var mover = new Mover(denied);
        Assert.Same(denied, Assert.Throws<UnauthorizedAccessException>(mover.Run));
        Assert.Equal(1, mover.Tries);
        Assert.Empty(mover.Waits);
    }

    [Fact]
    public void Another_fault_after_a_wait_ends_the_waiting()
    {
        var denied = new UnauthorizedAccessException("Access to the path 'Magpie.exe' is denied.");
        var mover = new Mover(InUse(), denied, InUse());
        Assert.Same(denied, Assert.Throws<UnauthorizedAccessException>(mover.Run));
        Assert.Equal(2, mover.Tries);
        Assert.Equal(new[] { Ms(100) }, mover.Waits);
    }

    [Fact]
    public void Left_to_itself_it_renames_the_real_file()
    {
        using var dir = new TempDir();
        var from = dir.File("Magpie.exe");
        var to = dir.File("Magpie.exe.failed-1");
        File.WriteAllText(from, "the application");
        SelfUpdate.MoveWhenFree(from, to);
        Assert.False(File.Exists(from));
        Assert.Equal("the application", File.ReadAllText(to));
    }

    [Fact]
    public void A_missing_file_is_reported_without_waiting()
    {
        using var dir = new TempDir();
        var waits = new List<TimeSpan>();
        Assert.Throws<FileNotFoundException>(() =>
            SelfUpdate.MoveWhenFree(dir.File("not-there.exe"), dir.File("Magpie.exe"), wait: waits.Add));
        Assert.Empty(waits);
    }

    /// <summary>
    /// The real thing, on Windows only (the tests also run on the Windows build machine): a file another handle
    /// holds open is refused with exactly the error this fix waits for, and the rename goes through once the
    /// handle is closed. Elsewhere an open file can be renamed, so there is nothing to see.
    /// </summary>
    [Fact]
    public void On_Windows_a_file_held_open_is_renamed_once_it_is_let_go()
    {
        if (!OperatingSystem.IsWindows()) return;
        using var dir = new TempDir();
        var from = dir.File("Magpie.exe");
        var to = dir.File("Magpie.exe.failed-1");
        File.WriteAllText(from, "the application");

        using (var held = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var refused = Assert.Throws<IOException>(() => File.Move(from, to));
            Assert.Equal(SelfUpdate.FileInUse, refused.HResult);
        }

        var holder = new FileStream(from, FileMode.Open, FileAccess.Read, FileShare.Read);
        var waits = new List<TimeSpan>();
        try
        {
            SelfUpdate.MoveWhenFree(from, to, wait: pause =>
            {
                waits.Add(pause);
                if (waits.Count == 2) holder.Dispose();         // the other program lets go during the second wait
            });
        }
        finally { holder.Dispose(); }
        Assert.Equal(new[] { Ms(100), Ms(200) }, waits);
        Assert.False(File.Exists(from));
        Assert.Equal("the application", File.ReadAllText(to));
    }

    [Fact]
    public void Rollback_still_puts_the_previous_version_back()
    {
        using var dir = new TempDir();
        var current = dir.File("Magpie.exe");
        var download = dir.File("download.exe");
        File.WriteAllText(current, "old");
        File.WriteAllText(download, "new");
        SelfUpdate.Swap(current, download);
        Assert.True(SelfUpdate.Rollback(current));
        Assert.Equal("old", File.ReadAllText(current));
        Assert.False(File.Exists(SelfUpdate.BackupPathFor(current)));
        Assert.False(File.Exists(current + ".failed"));
    }

    [Fact]
    public void Rollback_without_a_previous_version_changes_nothing()
    {
        using var dir = new TempDir();
        var current = dir.File("Magpie.exe");
        File.WriteAllText(current, "only");
        Assert.False(SelfUpdate.Rollback(current));
        Assert.Equal("only", File.ReadAllText(current));
    }
}
