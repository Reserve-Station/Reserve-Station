using System.Text;
using Content.Goobstation.Maths.FixedPoint;
using Content.Shared.Store;

namespace Content.Client.Store.Ui;

public sealed partial class StoreMenu
{
    private string? GetListingAltPriceString(ListingDataWithCostModifiers listing)
    {
        if (listing.GetAltDisplayCost(listing.Cost, Balance) is not { } displayCost)
            return null;

        var sb = new StringBuilder();
        foreach (var (type, amount) in displayCost)
        {
            if (amount <= FixedPoint2.Zero)
                continue;

            var currency = _prototypeManager.Index(type);
            sb.Append(Loc.GetString(
                "store-ui-price-display",
                ("amount", amount),
                ("currency", Loc.GetString(currency.DisplayName, ("amount", amount)))
            ));
            sb.Append(' ');
        }

        return sb.Length > 0 ? sb.Remove(sb.Length - 1, 1).ToString() : string.Empty;
    }
}
