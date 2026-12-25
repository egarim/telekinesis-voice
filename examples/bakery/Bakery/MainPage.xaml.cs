namespace Bakery;

public sealed record Bread(string Name, string Picture, string Price)
{
    /// <summary>Six buttons called "Add" would leave a listener guessing.</summary>
    public string AddName => $"Add {Name}";
}

public sealed partial class MainPage : Page
{
    private readonly List<string> _cart = new();
    public Bread[] Breads { get; } =
    {
        new("Croissant", "ms-appx:///Assets/Breads/croissant.png", "2.40"), new("Baguette", "ms-appx:///Assets/Breads/baguette.png", "1.90"), new("Pretzel", "ms-appx:///Assets/Breads/pretzel.png", "1.70"),
        new("Bagel", "ms-appx:///Assets/Breads/bagel.png", "2.10"), new("Pancakes", "ms-appx:///Assets/Breads/pancakes.png", "4.50"), new("Just bread", "ms-appx:///Assets/Breads/bread.png", "3.20"),
    };

    public MainPage() => InitializeComponent();

    private void OnAdd(object sender, RoutedEventArgs e)
    {
        _cart.Add(((sender as FrameworkElement)?.DataContext as Bread)?.Name ?? "Something");
        Said.Text = $"In the cart: {string.Join(", ", _cart)}. Good choice.";
    }

    private void OnSearch(object sender, RoutedEventArgs e) => Said.Text = "We only have six things. You can see all of them.";
    private void OnCart(object sender, RoutedEventArgs e) => Said.Text = _cart.Count == 0 ? "Still empty." : $"You have {_cart.Count} in the cart.";
}
