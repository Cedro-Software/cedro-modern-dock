namespace CedroModernDock.Tests;

using CedroModernDock.Core.Application;
using CedroModernDock.Core.Domain;
using CedroModernDock.Core.Models;

/// <summary>Direct port of DockServiceTest.java</summary>
public class DockServiceTest
{
    [Fact]
    public void SnapsSavedDockCoordinatesToWholePixels()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);

        service.SetDockPosition(718.5, 28.2);

        DockModel savedDock = repository.SavedModel!;
        Assert.Equal(719.0, savedDock.DockPositionX);
        Assert.Equal(28.0, savedDock.DockPositionY);
    }

    [Fact]
    public void MoveItemMovesAnItemForwardIntoTheGivenGap()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockSettingsItemModel());                     // [0]
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe")); // [1]
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe")); // [2]
        service.AddItem(new DockProgramItemModel("C", @"C:\tools\c.exe")); // [3]

        // Move index 0 into the gap after item "B" (gap index 3).
        service.MoveItem(0, 3);

        var labels = service.GetItems().Select(i => i.Label).ToList();
        Assert.Equal(new[] { "A", "B", "Settings", "C" }, labels);
        Assert.Same(repository.SavedModel, service.GetDock());
    }

    [Fact]
    public void MoveItemMovesAnItemBackwardIntoTheGivenGap()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe")); // [0]
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe")); // [1]
        service.AddItem(new DockProgramItemModel("C", @"C:\tools\c.exe")); // [2]
        service.AddItem(new DockSettingsItemModel());                     // [3]

        // Move index 3 into the gap before item "B" (gap index 1).
        service.MoveItem(3, 1);

        var labels = service.GetItems().Select(i => i.Label).ToList();
        Assert.Equal(new[] { "A", "Settings", "B", "C" }, labels);
        Assert.Same(repository.SavedModel, service.GetDock());
    }

    [Fact]
    public void MoveItemToTheSameGapLeavesTheOrderUntouched()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe"));
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe"));

        service.MoveItem(1, 1);

        var labels = service.GetItems().Select(i => i.Label).ToList();
        Assert.Equal(new[] { "A", "B" }, labels);
    }

    [Fact]
    public void MoveItemClampsAnOutOfRangeGapToTheListBounds()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe")); // [0]
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe")); // [1]
        service.AddItem(new DockProgramItemModel("C", @"C:\tools\c.exe")); // [2]

        // Gap index way past the end behaves like the last gap (after "C").
        service.MoveItem(0, 99);

        var labels = service.GetItems().Select(i => i.Label).ToList();
        Assert.Equal(new[] { "B", "C", "A" }, labels);
    }

    [Fact]
    public void InsertItemPlacesTheItemAtTheGivenIndex()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe"));
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe"));

        service.InsertItem(1, new DockSeparatorItemModel());

        Assert.IsType<DockSeparatorItemModel>(service.GetItems()[1]);
        Assert.Equal(3, service.GetItems().Count);
        Assert.Same(repository.SavedModel, service.GetDock());
    }

    [Fact]
    public void InsertItemClampsAnOutOfRangeIndexToTheEnd()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe"));

        service.InsertItem(int.MaxValue, new DockSeparatorItemModel());

        Assert.IsType<DockSeparatorItemModel>(service.GetItems()[^1]);
    }

    [Fact]
    public void SetIconsLockedIsPersisted()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        Assert.True(service.GetIconsLocked());

        service.SetIconsLocked(false);

        Assert.False(service.GetIconsLocked());
        Assert.False(repository.SavedModel!.IconsLocked);
    }

    [Fact]
    public void ShowSettingsItemIsOnByDefaultAndPersisted()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        Assert.True(service.GetShowSettingsItem());

        service.SetShowSettingsItem(false);

        Assert.False(service.GetShowSettingsItem());
        Assert.False(repository.SavedModel!.ShowSettingsItem);
    }

    [Fact]
    public void HidingTheSettingsItemRemovesItFromTheVisibleItemsOnly()
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        var settings = new DockSettingsItemModel();
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe"));
        service.AddItem(settings);
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe"));
        Assert.Equal(new[] { "A", "Settings", "B" }, service.GetVisibleItems().Select(i => i.Label));

        service.SetShowSettingsItem(false);

        Assert.Equal(new[] { "A", "B" }, service.GetVisibleItems().Select(i => i.Label));
        Assert.Contains(settings, service.GetItems());
        Assert.Equal(3, service.GetItems().Count);
    }

    [Theory]
    // Dock shows [A, B]; the hidden settings item sits between them.
    [InlineData(0, new[] { "New", "A", "Settings", "B" })]
    [InlineData(1, new[] { "A", "Settings", "New", "B" })]
    [InlineData(2, new[] { "A", "Settings", "B", "New" })]
    [InlineData(int.MaxValue, new[] { "A", "Settings", "B", "New" })]
    [InlineData(-1, new[] { "New", "A", "Settings", "B" })]
    public void InsertVisibleItemPlacesTheItemAtTheDockPosition(int visibleIndex, string[] expected)
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe"));
        service.AddItem(new DockSettingsItemModel());
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe"));
        service.SetShowSettingsItem(false);

        service.InsertVisibleItem(visibleIndex, new DockProgramItemModel("New", @"C:\tools\new.exe"));

        Assert.Equal(expected, service.GetItems().Select(i => i.Label));
        Assert.Same(repository.SavedModel, service.GetDock());
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(0, 3)]
    [InlineData(3, 1)]
    [InlineData(2, 0)]
    [InlineData(1, 2)]
    public void MoveVisibleItemMatchesTheDragResultWhenNothingIsHidden(int from, int to)
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockSettingsItemModel()); // shown, so it is a dock position like any other
        foreach (string label in new[] { "A", "B", "C" })
            service.AddItem(new DockProgramItemModel(label, $@"C:\tools\{label}.exe"));
        var expected = service.GetItems().Select(i => i.Label).ToList();
        string moved = expected[from];
        expected.RemoveAt(from);
        expected.Insert(to, moved);

        service.MoveVisibleItem(from, to);

        Assert.Equal(expected, service.GetItems().Select(i => i.Label));
    }

    [Theory]
    // Items are [Settings (hidden), A, B, C]; the dock shows [A, B, C].
    [InlineData(0, 2, new[] { "Settings", "B", "C", "A" })]
    [InlineData(2, 0, new[] { "Settings", "C", "A", "B" })]
    [InlineData(0, 1, new[] { "Settings", "B", "A", "C" })]
    [InlineData(1, 1, new[] { "Settings", "A", "B", "C" })]
    [InlineData(5, 0, new[] { "Settings", "A", "B", "C" })]
    public void MoveVisibleItemSkipsAHiddenSettingsItemAtTheStart(int from, int to, string[] expected)
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockSettingsItemModel());
        foreach (string label in new[] { "A", "B", "C" })
            service.AddItem(new DockProgramItemModel(label, $@"C:\tools\{label}.exe"));
        service.SetShowSettingsItem(false);

        service.MoveVisibleItem(from, to);

        Assert.Equal(expected, service.GetItems().Select(i => i.Label));
    }

    [Theory]
    // Items are [A, Settings (hidden), B, C]; the dock shows [A, B, C].
    [InlineData(0, 1, new[] { "Settings", "B", "A", "C" })]
    [InlineData(2, 0, new[] { "C", "A", "Settings", "B" })]
    [InlineData(1, 0, new[] { "B", "A", "Settings", "C" })]
    [InlineData(0, 2, new[] { "Settings", "B", "C", "A" })]
    public void MoveVisibleItemSkipsAHiddenSettingsItemBetweenItems(int from, int to, string[] expected)
    {
        var repository = new InMemoryDockRepository();
        var service = new DockService(repository);
        service.AddItem(new DockProgramItemModel("A", @"C:\tools\a.exe"));
        service.AddItem(new DockSettingsItemModel());
        service.AddItem(new DockProgramItemModel("B", @"C:\tools\b.exe"));
        service.AddItem(new DockProgramItemModel("C", @"C:\tools\c.exe"));
        service.SetShowSettingsItem(false);

        service.MoveVisibleItem(from, to);

        Assert.Equal(expected, service.GetItems().Select(i => i.Label));
        Assert.Equal(expected.Where(l => l != "Settings"), service.GetVisibleItems().Select(i => i.Label));
    }

    private sealed class InMemoryDockRepository : IDockRepository
    {
        private readonly DockModel _model = new();
        public DockModel? SavedModel { get; private set; }

        public DockModel Load()
        {
            SavedModel ??= _model;
            return _model;
        }

        public void Save(DockModel model) => SavedModel = model;
    }
}
