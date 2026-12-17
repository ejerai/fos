using FOS.Core;
using Xunit;

namespace FOS.Tests;

public class NewFilesTests : IDisposable
{
    private readonly string _dir = Path.Combine(Path.GetTempPath(), "fos-new-" + Guid.NewGuid());

    public NewFilesTests()
    {
        Directory.CreateDirectory(_dir);
        File.WriteAllText(Path.Combine(_dir, "photo.jpg"), "x");
    }

    public void Dispose()
    {
        Directory.Delete(_dir, true);
    }

    [Fact]
    public void Snapshot_lists_files_and_folders()
    {
        Directory.CreateDirectory(Path.Combine(_dir, "sub"));

        var snapshot = NewFiles.Snapshot(_dir);

        Assert.Equal(2, snapshot.Count);
        Assert.True(snapshot.Contains(Path.Combine(_dir, "photo.jpg")));
    }

    [Fact]
    public void FirstNew_finds_the_file_created_after_the_snapshot()
    {
        var before = NewFiles.Snapshot(_dir);
        var created = Path.Combine(_dir, "photo-compressed.jpg");
        File.WriteAllText(created, "y");

        Assert.Equal(created, NewFiles.FirstNew(_dir, before));
    }

    [Fact]
    public void FirstNew_finds_a_new_folder()
    {
        var before = NewFiles.Snapshot(_dir);
        var created = Path.Combine(_dir, "photo-pages");
        Directory.CreateDirectory(created);

        Assert.Equal(created, NewFiles.FirstNew(_dir, before));
    }

    [Fact]
    public void FirstNew_is_null_when_nothing_was_created()
    {
        var before = NewFiles.Snapshot(_dir);

        Assert.Null(NewFiles.FirstNew(_dir, before));
    }

    [Fact]
    public void A_temporary_file_that_was_deleted_is_ignored()
    {
        var before = NewFiles.Snapshot(_dir);
        var temp = Path.Combine(_dir, "temp.tmp");
        File.WriteAllText(temp, "z");
        File.Delete(temp);

        Assert.Null(NewFiles.FirstNew(_dir, before));
    }

    [Fact]
    public void A_missing_folder_gives_an_empty_snapshot_and_no_result()
    {
        var missing = Path.Combine(_dir, "nope");

        Assert.Equal(0, NewFiles.Snapshot(missing).Count);
        Assert.Null(NewFiles.FirstNew(missing, new HashSet<string>()));
    }
}