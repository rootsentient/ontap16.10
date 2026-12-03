using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace SupermarketManagement;

// BindingList tự chuyển thông báo PropertyChanged thành ListChanged.
public sealed class Product : INotifyPropertyChanged
{
    private string id = "";
    private string name = "";
    private string category = "";
    private decimal price;
    private int quantity;
    private string imagePath = "";
    public string Id { get => id; set => Set(ref id, value); }
    public string Name { get => name; set => Set(ref name, value); }
    public string Category { get => category; set => Set(ref category, value); }
    public decimal Price { get => price; set => Set(ref price, value); }
    public int Quantity { get => quantity; set => Set(ref quantity, value); }
    public string ImagePath { get => imagePath; set => Set(ref imagePath, value); }
    public event PropertyChangedEventHandler? PropertyChanged;
    private void Set<T>(ref T field, T value, [CallerMemberName] string? property = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value)) return;
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
    }
}
