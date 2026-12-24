using Microsoft.UI.Xaml.Automation.Peers;
using Microsoft.UI.Xaml.Automation.Provider;

namespace TelekinesisVoice;

/// <summary>
/// Keeps the accessibility tree equal to the screen. Uno on Linux still publishes the buttons of a collapsed panel, so a
/// screen reader or an agent could find, and press, a "Confirm send" nobody can see. A part that is not on screen is
/// therefore taken out of its panel, not only collapsed.
/// </summary>
internal sealed class OnScreen
{
    private readonly List<(Panel Home, FrameworkElement Part, List<UIElement> Before)> _parts = new();

    public OnScreen(params FrameworkElement[] parts)
    {
        foreach (var part in parts) { var home = (Panel)part.Parent; _parts.Add((home, part, home.Children.TakeWhile(c => c != part).ToList())); }
    }

    public void Show(FrameworkElement part, bool shown)
    {
        var (home, _, before) = _parts.First(p => p.Part == part);
        part.Visibility = shown ? Visibility.Visible : Visibility.Collapsed;
        if (!shown) home.Children.Remove(part);
        else if (!home.Children.Contains(part)) { home.Children.Insert(home.Children.Count(before.Contains), part); Motion.Arrive(part); }
    }
}

/// <summary>A message row that can be chosen through the accessibility tree. Uno's own row answers "done" and selects nothing.</summary>
internal sealed partial class MessageItem : ListViewItem
{
    protected override AutomationPeer OnCreateAutomationPeer() => new Peer(this);

    private sealed partial class Peer(MessageItem row) : FrameworkElementAutomationPeer(row), ISelectionItemProvider
    {
        private ListView? List => ItemsControl.ItemsControlFromItemContainer(row) as ListView;
        public bool IsSelected => row.IsSelected;
        public IRawElementProviderSimple? SelectionContainer => null;
        public void Select() { if (List is { } list) list.SelectedItem = row; }
        public void AddToSelection() => Select();
        public void RemoveFromSelection() { }
        protected override AutomationControlType GetAutomationControlTypeCore() => AutomationControlType.ListItem;
        protected override string GetClassNameCore() => nameof(ListViewItem);
        protected override object? GetPatternCore(PatternInterface pattern) => pattern == PatternInterface.SelectionItem ? this : base.GetPatternCore(pattern);
    }
}
