namespace MyMoneyTrackingBot.Api.Models.Responses;

public sealed record DeletePurchasesResponse(
    IReadOnlyList<PurchaseResponse> DeletedPurchases);
