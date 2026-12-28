using ITAssetManagement.Domain.Entities;
using ITAssetManagement.Domain.Enums;

namespace ITAssetManagement.Business.Services
{
    // Adds a history row. The caller saves it in the same transaction as the status change.
    public static class StatusHistoryWriter
    {
        public static AssetStatusHistory Create(
            Asset asset, AssetStatus oldStatus, AssetStatus newStatus,
            string reason, string changedBy)
        {
            return new AssetStatusHistory
            {
                AssetId = asset.Id,
                OldStatus = oldStatus,
                NewStatus = newStatus,
                ChangedAt = DateTimeOffset.UtcNow,
                ChangedBy = changedBy, // the signed-in user (from the token)
                Reason = reason
            };
        }
    }
}