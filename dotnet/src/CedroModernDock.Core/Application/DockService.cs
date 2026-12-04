namespace CedroModernDock.Core.Application;

using CedroModernDock.Core.Domain;
using CedroModernDock.Core.Models;

/// <summary>
/// Direct port of DockService. Holds the dock model loaded from the repository
/// and persists changes on every mutating operation.
/// </summary>
public class DockService
{
    private readonly IDockRepository _repository;
    private readonly DockModel _dock;

    public event Action? ItemsChanged;

    public void SaveItemChanges()
    {
        SaveChanges();
        ItemsChanged?.Invoke();
    }

    public DockService(IDockRepository repository)
    {
        _repository = repository;
        _dock = repository.Load();
    }

    public DockModel GetDock() => _dock;

    public List<DockItem> GetItems() => _dock.Items;

    public void AddItem(DockItem item)
    {
        _dock.AddItem(item);
        SaveItemChanges();
    }

    public void InsertItem(int index, DockItem item)
    {
        _dock.InsertItem(index, item);
        SaveItemChanges();
    }

    public bool GetIconsLocked() => _dock.IconsLocked;

    public void SetIconsLocked(bool locked)
    {
        _dock.IconsLocked = locked;
        SaveChanges();
    }

    public bool GetShowSettingsItem() => _dock.ShowSettingsItem;

    /// <summary>
    /// Shows or hides the settings item on the dock. The item stays in the
    /// configuration, so it keeps its place while hidden.
    /// </summary>
    public void SetShowSettingsItem(bool show)
    {
        _dock.ShowSettingsItem = show;
        SaveChanges();
    }

    /// <summary>
    /// Items shown on the dock, in order: every item except the settings item
    /// while it is hidden. Positions on the dock index this list, which can
    /// differ from <see cref="GetItems"/>.
    /// </summary>
    public List<DockItem> GetVisibleItems()
        => _dock.Items.Where(item => _dock.ShowSettingsItem || item is not DockSettingsItemModel).ToList();

    /// <summary>
    /// Inserts <paramref name="item"/> at the dock position
    /// <paramref name="visibleIndex"/> (a gap between visible items; values
    /// past the end append).
    /// </summary>
    public void InsertVisibleItem(int visibleIndex, DockItem item)
        => InsertItem(ItemIndexOfVisibleGap(GetVisibleItems(), visibleIndex), item);

    /// <summary>
    /// Moves the visible item at <paramref name="fromVisibleIndex"/> so that it
    /// ends up at dock position <paramref name="toVisibleIndex"/>. The other
    /// items, hidden ones included, keep their relative order.
    /// </summary>
    public void MoveVisibleItem(int fromVisibleIndex, int toVisibleIndex)
    {
        var visible = GetVisibleItems();
        if (fromVisibleIndex < 0 || fromVisibleIndex >= visible.Count) return;
        toVisibleIndex = Math.Clamp(toVisibleIndex, 0, visible.Count - 1);
        if (fromVisibleIndex == toVisibleIndex) return;
        // The item lands right before the visible item that follows it once moved.
        int next = toVisibleIndex > fromVisibleIndex ? toVisibleIndex + 1 : toVisibleIndex;
        MoveItem(_dock.Items.IndexOf(visible[fromVisibleIndex]), ItemIndexOfVisibleGap(visible, next));
    }

    /// <summary>Index in <see cref="GetItems"/> of the gap before the visible item at <paramref name="visibleIndex"/>.</summary>
    private int ItemIndexOfVisibleGap(List<DockItem> visible, int visibleIndex)
    {
        visibleIndex = Math.Max(visibleIndex, 0);
        return visibleIndex < visible.Count ? _dock.Items.IndexOf(visible[visibleIndex]) : _dock.Items.Count;
    }

    public void RemoveItem(int index)
    {
        if (index < 0 || index >= _dock.Items.Count || _dock.Items[index] is DockSettingsItemModel)
            return;
        _dock.RemoveItem(index);
        SaveItemChanges();
    }

    public void SwapItems(int firstItemIdx, int secondItemIdx)
    {
        _dock.SwapItems(firstItemIdx, secondItemIdx);
        SaveItemChanges();
    }

    public void MoveItem(int fromIndex, int toIndex)
    {
        _dock.MoveItem(fromIndex, toIndex);
        SaveItemChanges();
    }

    public void SetDockPosition(double positionX, double positionY)
    {
        _dock.SetDockPosition(
            DockPositioningService.SnapToPixel(positionX),
            DockPositioningService.SnapToPixel(positionY));
        SaveChanges();
    }

    public void SaveChanges() => _repository.Save(_dock);
}
