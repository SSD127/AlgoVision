namespace Shop.Core;

public class Order
{
    public int Id { get; set; }
    public string Customer { get; set; } = "";
    public string Country { get; set; } = "TR";
    public decimal Total { get; set; }
    public int ItemCount { get; set; }
    public bool IsExpress { get; set; }
    public bool IsMember { get; set; }
}

public interface IOrderStore
{
    Order? Find(int id);
    void Save(Order order);
}
