using Shop.Core;

namespace Shop.Business;

public class OrderService
{
    private readonly IOrderStore _store;
    private readonly PriceCalculator _prices;

    public OrderService(IOrderStore store, PriceCalculator prices)
    {
        _store = store;
        _prices = prices;
    }

    public Order Approve(int id)
    {
        var order = _store.Find(id) ?? throw new InvalidOperationException("Sipariş bulunamadı.");
        order.Total = _prices.Calculate(order, "", false, false, "web");
        _store.Save(order);
        return order;
    }
}
