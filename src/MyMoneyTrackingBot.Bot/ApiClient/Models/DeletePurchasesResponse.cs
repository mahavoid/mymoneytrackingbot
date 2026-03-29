namespace MyMoneyTrackingBot.Bot.ApiClient.Models;

public sealed record DeletePurchasesResponse(IReadOnlyList<PurchaseResponse> DeletedPurchases)
{
    public int DeletedCount => this.DeletedPurchases.Count;
}
