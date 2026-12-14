namespace Lebsa.Core.Models;

/// <summary>What happened to the stock when an order's status was changed.</summary>
public enum StockChange
{
    None,        // stock was not touched
    Returned,    // the order was cancelled: its pieces went back into stock
    TakenAgain   // a cancelled order was reopened: its pieces were taken out again
}
