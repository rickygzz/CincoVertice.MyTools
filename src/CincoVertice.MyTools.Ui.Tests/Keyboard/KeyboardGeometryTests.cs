using CincoVertice.MyTools.Ui.Keyboard.Models;
using CincoVertice.MyTools.Ui.Keyboard.Services;
using Xunit;

namespace CincoVertice.MyTools.Ui.Tests.Keyboard;

public class KeyboardGeometryTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheKeys_AreEachOnce_InsideTheKeyboard_AndNeverOverlap(bool isIso)
    {
        // Act
        IReadOnlyList<KeyboardKeyModel> keys = KeyboardGeometry.Of(isIso);

        // Assert
        Assert.Equal(keys.Count, keys.Select(key => key.ScanCode).Distinct().Count());
        Assert.All(keys, key => Assert.True(
            key.X >= 0 && key.Y >= 0 && key.X + key.Width <= KeyboardGeometry.Width
                && key.Y + key.Height <= KeyboardGeometry.Height,
            $"{key.ScanCode:X} is outside"));

        List<string> overlaps =
        [
            .. keys.SelectMany(key => keys.Where(other => other.ScanCode < key.ScanCode && Overlap(key, other))
                .Select(other => $"{key.ScanCode:X} and {other.ScanCode:X}")),
        ];
        Assert.Empty(overlaps);
    }

    [Theory]
    [InlineData(true, 105)]
    [InlineData(false, 104)]
    public void AFullKeyboard_HasItsKeys_TheIsoOneTheKeyBesideZ(bool isIso, int count)
    {
        // Act
        IReadOnlyList<KeyboardKeyModel> keys = KeyboardGeometry.Of(isIso);

        // Assert
        Assert.Equal(count, keys.Count);
        Assert.Equal(isIso, keys.Any(key => key.ScanCode == KeyboardLayoutModel.IsoKey));
    }

    [Fact]
    public void AKeyThatTypes_IsNamedByTheLayout_EveryOtherHasItsNameAndVirtualKey()
    {
        // Act
        IReadOnlyList<KeyboardKeyModel> keys = KeyboardGeometry.Of(true);

        // Assert: the typing keys are the 48 of the ISO block
        Assert.Equal(48, keys.Count(key => key.Name is null));
        Assert.All(keys.Where(key => key.Name is null), key => Assert.Equal(0, key.VirtualKey));
        Assert.All(keys.Where(key => key.Name is not null), key => Assert.NotEqual(0, key.VirtualKey));
        Assert.Equal(8, keys.Count(key => key.Modifier != KeyboardModifiers.None));
    }

    private static bool Overlap(KeyboardKeyModel a, KeyboardKeyModel b) =>
        a.X < b.X + b.Width - 1e-9 && b.X < a.X + a.Width - 1e-9
        && a.Y < b.Y + b.Height - 1e-9 && b.Y < a.Y + a.Height - 1e-9;
}
