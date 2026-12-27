using Shop.Core;

namespace Shop.Business;

public class DiscountService
{
    // Kusur: PriceCalculator da bu sınıfı kullandığı için döngüsel bağımlılık oluşur.
    public PriceCalculator? Calculator { get; set; }

    public decimal LoyaltyDiscount(Order order)
    {
        if (!order.IsMember) return 0;
        var tax = Calculator?.Tax(order.Total) ?? 0;
        return tax > 100 ? 25 : 5;
    }
}
