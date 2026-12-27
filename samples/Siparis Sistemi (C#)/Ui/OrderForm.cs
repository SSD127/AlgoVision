using Shop.Business;
using Shop.Core;
using Shop.DataAccess;

namespace Shop.Ui;

public class OrderForm
{
    private readonly OrderService _service;
    private readonly SqlOrderStore _store; // Kusur: ekran, iş katmanını atlayıp veritabanına bağlanıyor.

    public OrderForm(OrderService service, SqlOrderStore store)
    {
        _service = service;
        _store = store;
    }

    public string Approve(int id) => $"Onaylandı: {_service.Approve(id).Total:C}";

    public string CustomerSummary(Order order) => $"{order.Customer}: {_store.CountByCustomer(order.Customer)} sipariş";
}
