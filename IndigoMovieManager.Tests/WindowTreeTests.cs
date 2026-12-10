using IndigoMovieManager.Services;
using Xunit;

namespace IndigoMovieManager.Tests;

public class WindowTreeTests
{
    [Fact]
    public void IsUnderRoot_same_handle_is_true()
    {
        var root = (IntPtr)100;
        Assert.True(WindowTree.IsUnderRoot(root, root, _ => IntPtr.Zero));
    }

    [Fact]
    public void IsUnderRoot_walks_parent_chain()
    {
        var leaf = (IntPtr)1;
        var mid = (IntPtr)2;
        var root = (IntPtr)3;
        Dictionary<nint, nint> parents = new()
        {
            [1] = 2,
            [2] = 3,
        };

        IntPtr ParentOf(IntPtr hwnd) =>
            parents.TryGetValue((nint)hwnd, out nint parent) ? (IntPtr)parent : IntPtr.Zero;

        Assert.True(WindowTree.IsUnderRoot(leaf, root, ParentOf));
        Assert.True(WindowTree.IsUnderRoot(mid, root, ParentOf));
        Assert.False(WindowTree.IsUnderRoot((IntPtr)9, root, ParentOf));
    }

    [Fact]
    public void IsUnderRoot_zero_is_false()
    {
        Assert.False(WindowTree.IsUnderRoot(IntPtr.Zero, (IntPtr)1, _ => IntPtr.Zero));
        Assert.False(WindowTree.IsUnderRoot((IntPtr)1, IntPtr.Zero, _ => IntPtr.Zero));
    }
}

public class FunctionKeyGestureTests
{
    [Fact]
    public void Unmodified_F12_down_matches()
    {
        Assert.True(FunctionKeyGesture.IsUnmodifiedF12KeyDown(
            FunctionKeyGesture.VkF12, 0, false, false, false, false));
    }

    [Fact]
    public void Modifier_or_keyup_does_not_match()
    {
        Assert.False(FunctionKeyGesture.IsUnmodifiedF12KeyDown(
            FunctionKeyGesture.VkF12, 0, true, false, false, false));
        Assert.False(FunctionKeyGesture.IsUnmodifiedF12KeyDown(
            FunctionKeyGesture.VkF12, 0, false, true, false, false));
        Assert.False(FunctionKeyGesture.IsUnmodifiedF12KeyDown(
            FunctionKeyGesture.VkF12, FunctionKeyGesture.LlkhfUp, false, false, false, false));
        Assert.False(FunctionKeyGesture.IsUnmodifiedF12KeyDown(
            0x70, 0, false, false, false, false));
    }
}
