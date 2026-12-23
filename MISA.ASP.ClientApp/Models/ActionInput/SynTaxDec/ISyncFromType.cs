using MISA.ASP.ClientApp.Models.Enums;

namespace MISA.ASP.ClientApp.Models.ActionInput.SynTaxDec
{
    /// <summary>
    /// Input nhận từ web có nguồn đồng bộ (Thuế điện tử / Dịch vụ công)
    /// </summary>
    public interface ISyncFromType
    {
        /// <summary>
        /// Nguồn đồng bộ
        /// </summary>
        EnumSyncFromType SyncFromType { get; set; }
    }

    /// <summary>
    /// Extension chung cho input có nguồn đồng bộ
    /// </summary>
    public static class SyncFromTypeExtensions
    {
        /// <summary>
        /// Kiểm tra lệnh đang chạy từ Dịch vụ công
        /// </summary>
        /// <remarks>
        /// ActionType của lệnh (do tool nhận từ URI/socket) là nguồn tin cậy nhất — KHÔNG phụ thuộc
        /// payload web gửi xuống. Lý do: web có thể không gửi SyncFromType (bản JS cũ / endpoint thiếu
        /// field) hoặc tool cũ không bind được field → SyncFromType = 0 → tool crawl sai nguồn và POST
        /// nhầm endpoint (eTax nhận lệnh DVC → task null → mất dữ liệu + mất thông báo, server vẫn trả 200).
        ///
        /// Chỉ các ActionType dùng chung cho cả 2 nguồn (CheckETaxAccount, ViewTaxDecFile) mới fallback
        /// về SyncFromType trong payload.
        /// </remarks>
        public static bool IsFromDvc(this ISyncFromType input)
        {
            switch (Program.CurrentActionType)
            {
                case ActionType.SyncDvcDecSubmitted:
                case ActionType.SyncDvcPaymentRequest:
                    return true;
                case ActionType.SyncTaxDecSubmitted:
                case ActionType.SyncPaymentRequest:
                    return false;
            }

            return input != null && input.SyncFromType == EnumSyncFromType.Dvc;
        }
    }
}