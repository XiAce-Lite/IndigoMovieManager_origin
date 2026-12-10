using IndigoMovieManager.Services;
using Xunit;

namespace IndigoMovieManager.Tests;

public class MovieRenameServiceTests
{
    [Fact]
    public void BuildRenamedMoviePath_keeps_parent_when_folder_name_matches_body()
    {
        string dest = MovieRenameService.BuildRenamedMoviePath(
            @"D:\movies\sample\sample.mp4",
            "sample2",
            ".mp4");

        Assert.Equal(@"D:\movies\sample\sample2.mp4", dest);
    }

    [Fact]
    public void BuildRenamedMoviePath_changes_only_file_name_and_extension()
    {
        string dest = MovieRenameService.BuildRenamedMoviePath(
            @"D:\movies\abc\old.avi",
            "new",
            ".mkv");

        Assert.Equal(@"D:\movies\abc\new.mkv", dest);
    }
}
