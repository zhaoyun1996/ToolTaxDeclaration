using MISA.ASP.ClientApp.Models.Enums;
using MISA.ASP.ClientApp.Models.EtaxCrawler;
using System.Collections.Generic;

namespace MISA.ASP.ClientApp.Models.ActionOutput.SynTaxDec
{
    /// <summary>
    /// Kết quả của lệnh Tra cứu tờ khai đã nộp từ Dịch vụ công
    /// </summary>
    public class SyncDvcDecSubmittedOutput
    {
        /// <summary>
        /// ID lệnh
        /// </summary>
        public string ActionID { get; set; }
        /// <summary>
        /// Chi tiết kết quả cho các doanh nghiệp
        /// </summary>
        public List<SyncDvcDecSubmittedOutputDetail> Details { get; set; } = new List<SyncDvcDecSubmittedOutputDetail>();
        /// <summary>
        /// Mã lỗi của lệnh nếu có
        /// </summary>
        public ActionErrorType ActionErrorType { get; set; }
    }

    /// <summary>
    /// Chi tiết Kết quả của lệnh Tra cứu tờ khai đã nộp từ Dịch vụ công
    /// </summary>
    public class SyncDvcDecSubmittedOutputDetail
    {
        /// <summary>
        /// ID doanh nghiệp
        /// </summary>
        public int CustomerID { get; set; }
        /// <summary>
        /// Danh sách tờ khai
        /// </summary>
        public List<TaxDeclarationSubmitted> DvcDeclarationSubmitteds { get; set; }
        /// <summary>
        /// Loại lỗi của doanh nghiệp nếu có
        /// </summary>
        public CrawlErrorType CrawlErrorType { get; set; }
    }
}