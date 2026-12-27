using Shop.Core;

namespace Shop.Business;

public class PriceCalculator
{
    private readonly DiscountService _discounts;

    public PriceCalculator(DiscountService discounts) => _discounts = discounts;

    // Kusur: kargo, vergi ve indirim kuralları tek metotta toplandı.
    public decimal Calculate(Order order, string coupon, bool isHoliday, bool isGift, string channel)
    {
        decimal price = order.Total;
        if (order.Country == "TR")
        {
            if (order.Total > 500 && !order.IsExpress) price += 0;
            else if (order.IsExpress && isHoliday) price += 120;
            else if (order.IsExpress) price += 80;
            else price += 40;
        }
        else if (order.Country == "DE" || order.Country == "FR" || order.Country == "NL")
        {
            price += order.IsExpress ? 300 : 180;
        }
        else
        {
            price += order.ItemCount > 10 ? 900 : 600;
        }

        switch (coupon)
        {
            case "YAZ10": price *= 0.90m; break;
            case "KIS15": price *= 0.85m; break;
            case "OGRENCI": price *= order.IsMember ? 0.75m : 0.80m; break;
            case "ILK": if (order.Id == 1) price -= 50; break;
        }

        if (channel == "mobil" && order.IsMember) price -= 10;
        if (isGift || order.ItemCount > 20) price += 15;
        return price < 0 ? 0 : price - _discounts.LoyaltyDiscount(order);
    }

    public decimal Tax(decimal amount) => amount * 0.20m;
}
