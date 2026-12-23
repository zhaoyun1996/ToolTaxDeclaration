using MISA.ASP.ClientApp.BL;
using MISA.ASP.ClientApp.Models.ActionInput.SynTaxDec;
using MISA.ASP.ClientApp.Models.ActionOutput.SyncTaxDec;
using MISA.ASP.ClientApp.Models.EtaxCrawler;
using MISA.ASP.ClientApp.Utils.Clients;
using MISA.ASP.ClientApp.Utils.Logging;
using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using MISA.ASP.ClientApp.UI.Common;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using MISA.ASP.ClientApp.Models.Enums;
using MISA.ASP.ClientApp.Models.Exceptions;
using MISA.ASP.ClientApp.Utils.FileHandler;
using System.Linq;
using System.Diagnostics;
using MISA.ASP.ClientApp.Models.ActionOutput.SynTaxDec;

namespace MISA.ASP.ClientApp.UI.TaxDeclaration
{
    public partial class frmTaxDecSubmitted : Form
    {
        private ASPClient _aspClient { get; set; }

        public frmTaxDecSubmitted()
        {
            InitializeComponent();
            Program.InProcessing = true;
            this.TopMost = true;
            _aspClient = new ASPClient();
        }

        public void ShowForm(string actionID, string data)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string, string>(ShowForm), actionID, data);
            }
            else
            {
                //this.Show();
                UpdateProgress(5);
                Task.Factory.StartNew(() =>
                {
                    _  = SyncTaxDecSubmitted(actionID, data);
                });
            }
        }

        private void frmTaxDecSubmitted_FormClosing(object sender, FormClosingEventArgs e)
        {
            Program.InProcessing = false;
        }

        /// <summary>
        /// Xử lý lệnh Tra cứu tờ khai đã nộp
        /// </summary>
        public async Task SyncTaxDecSubmitted(string actionID, string data)
        {
            var syncWatch = Stopwatch.StartNew();
            SyncTaxDecSubmittedInput syncInput = null;
            var isFromDvc = false;
            string sourceName = "ETax";
            try
            {
                UpdateProgress(10);
                var syncOutput = new SyncTaxDecSubmittedOutput() { ActionID = actionID };
                syncInput = JsonConvert.DeserializeObject<SyncTaxDecSubmittedInput>(data);
                isFromDvc = syncInput.IsFromDvc();
                if (isFromDvc)
                {
                    sourceName = "Dvc";
                }
                LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted START profileId={syncInput.ProfileID} detailCount={syncInput.Details?.Count ?? 0} from={syncInput.FromDate} to={syncInput.ToDate}");
                if (syncInput != null && syncInput.Details != null && syncInput.Details.Count > 0)
                {
                    var isLocalMode = bool.Parse(ConfigurationManager.AppSettings["IsLocalMode"]);
                    foreach (var detail in syncInput.Details)
                    {
                        var iOutputDetail = new SyncTaxDecSubmittedOutputDetail() { CustomerID = detail.CustomerID };
                        try
                        {
                            // Nếu tra cứu trên Dịch vụ công
                            LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted CUSTOMER_START customerId={detail.CustomerID} accountType={detail.AccountType}");
                            if (isFromDvc)
                            {
                                iOutputDetail.TaxDeclarationSubmitteds = await GetDvcDecSubmitted(syncInput, detail, isLocalMode);
                            }
                            //else
                            //{
                            //    iOutputDetail.TaxDeclarationSubmitteds = await GetTaxDecSubmitted(syncInput, detail, isLocalMode);
                            //}
                            LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted CUSTOMER_RESULT customerId={detail.CustomerID} declarationCount={iOutputDetail.TaxDeclarationSubmitteds?.Count ?? 0} errorType ={ iOutputDetail.CrawlErrorType}");
                        }
                        catch (InvalidCaptchaException ex)
                        {
                            iOutputDetail.CrawlErrorType = CrawlErrorType.InvalidCaptcha;
                            LogUtil.LogError(ex);
                        }
                        catch (InvalidIdentityException ex)
                        {
                            iOutputDetail.CrawlErrorType = CrawlErrorType.InvalidIdentity;
                            LogUtil.LogError(ex);
                        }
                        catch (PasswordExpiredException ex)
                        {
                            iOutputDetail.CrawlErrorType = CrawlErrorType.PasswordExpired;
                            LogUtil.LogError(ex);
                        }
                        catch (InvalidTaxCodeException ex)
                        {
                            iOutputDetail.CrawlErrorType = CrawlErrorType.InvalidTaxCode;
                            LogUtil.LogError(ex);
                        }
                        catch (Exception ex)
                        {
                            iOutputDetail.CrawlErrorType = CrawlErrorType.Other;
                            LogUtil.LogError(ex);
                        }
                        finally
                        {
                            syncOutput.Details.Add(iOutputDetail);
                            LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted CUSTOMER_END customerId={detail.CustomerID} elapsedMs={syncWatch.ElapsedMilliseconds}");
                            AppendProgress(50 / syncInput.Details.Count);
                        }
                    }
                }

                if (syncOutput.Details != null && syncOutput.Details.Count > 0)
                {
                    _aspClient.SetAuthentication(syncInput.AccessToken);
                    // trả kết quả về đúng controller theo nguồn tra cứu (Thuế điện tử / Dịch vụ công)
                    LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted CALLBACK_START profileId={syncInput.ProfileID} detailCount={syncOutput.Details.Count}");
                    if (isFromDvc)
                    {
                        var dvcOutput = new SyncDvcDecSubmittedOutput() { ActionID = actionID };
                        foreach (var detail in syncOutput.Details)
                        {
                            dvcOutput.Details.Add(new SyncDvcDecSubmittedOutputDetail()
                            {
                                CustomerID = detail.CustomerID,
                                CrawlErrorType = detail.CrawlErrorType,
                                DvcDeclarationSubmitteds = detail.TaxDeclarationSubmitteds
                            });
                        }
                        LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted TRANFERDATA_END profileId={syncInput.ProfileID} detailDvcCount={dvcOutput.Details.Count}");
                        await _aspClient.InsertDvcDecSubmitted(syncInput.ProfileID, dvcOutput);
                    }
                    //else
                    //{
                    //    await _aspClient.InsertTaxDecSubmitted(syncInput.ProfileID, syncOutput);
                    //}
                    LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted CALLBACK_END profileId={syncInput.ProfileID} elapsedMs={syncWatch.ElapsedMilliseconds}");
                    UpdateProgress(80);
                    LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted UPLOAD_START profileId={syncInput.ProfileID}");
                    await UploadFileToServer(syncInput.ProfileID, syncOutput.Details, isFromDvc);
                    LogUtil.LogTrace($"{sourceName}.SyncTaxDecSubmitted UPLOAD_END profileId={syncInput.ProfileID} elapsedMs={syncWatch.ElapsedMilliseconds}");
                }

                UpdateProgress(100);
                LogUtil.LogTrace($"Dvc.SyncTaxDecSubmitted END detailCount={syncOutput.Details.Count} elapsedMs={syncWatch.ElapsedMilliseconds}");
                ShowSuccessForm();
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, $"Dvc.SyncTaxDecSubmitted FAILED elapsedMs={syncWatch.ElapsedMilliseconds}");
                ShowErrorForm();
            }
            finally
            {
                Program.InProcessing = false;
            }
        }

        /// <summary>
        /// Hàm dùng để lấy danh sách tờ khai đang nộp trên Dịch vụ công
        /// </summary>
        /// <param name="syncInput"></param>
        /// <param name="detail"></param>
        /// <param name="isLocalMode"></param>
        /// <returns></returns>
        /// CreatedBy: vvkiet - 27.09.2026
        private async Task<List<TaxDeclarationSubmitted>> GetDvcDecSubmitted(SyncTaxDecSubmittedInput syncInput, SyncTaxDecSubmittedInputDetail detail, bool isLocalMode)
        {
            var taxDecSubmitteds = new List<TaxDeclarationSubmitted>();
            LogUtil.LogTrace($"Dvc.GetDvcDecSubmitted START profileId={syncInput.ProfileID} customerId={detail.CustomerID} accountType={detail.AccountType} from={syncInput.FromDate} to={syncInput.ToDate}");
            if (isLocalMode)
            {
                using (StreamReader r = new StreamReader($"{FileUtil.BASE_PATH}/Assets/Data/DvcTest.json"))
                {
                    string json = r.ReadToEnd();
                    List<TaxDeclarationSubmitted> items = JsonConvert.DeserializeObject<List<TaxDeclarationSubmitted>>(json);
                    //var itemFilterTax = items.Where(_ =>
                    //{
                    //    var submitDate = DateTime.ParseExact(_.SubmitDate.Split(' ')[0], "dd/MM/yyyy", CultureInfo.InvariantCulture);
                    //    var fromDate = DateTime.ParseExact(syncInput.FromDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                    //    var toDate = DateTime.ParseExact(syncInput.ToDate, "dd/MM/yyyy", CultureInfo.InvariantCulture);
                    //    return _.TaxCode == detail.TaxCode && submitDate <= toDate && submitDate >= fromDate;
                    //}).ToList();
                    //taxDecSubmitteds = itemFilterTax;
                    taxDecSubmitteds = items;
                }
            }
            else
            {
                LogUtil.LogTrace($"Dvc.GetDvcDecSubmitted START profileId={syncInput.ProfileID} customerId={detail.CustomerID}");
                var dvcCrawler = new PublicServiceCrawler(syncInput.ProfileID, detail.CustomerID, detail.TaxCode, detail.Username, detail.Password, detail.AccountType, CancellationToken.None);
                taxDecSubmitteds = await dvcCrawler.GetTaxDecSubmitted(syncInput.FromDate, syncInput.ToDate);
                LogUtil.LogTrace($"Dvc.GetDvcDecSubmitted END profileId={syncInput.ProfileID} customerId={detail.CustomerID} declarationCount={taxDecSubmitteds?.Count ?? 0}");
            }

            // Gán DocumentPath = danh sách tên file đính kèm trong Documents (phân cách dấu phẩy)
            // — web dùng để tải nhiều file đính kèm. Áp cho cả luồng crawl thật và fake.
            AssignDocumentPath(syncInput.ProfileID, detail.CustomerID, taxDecSubmitteds);
            LogUtil.LogTrace($"Dvc.GetDvcDecSubmitted END profileId={syncInput.ProfileID} customerId={detail.CustomerID} declarationCount={taxDecSubmitteds.Count} notificationCount={taxDecSubmitteds.Sum(x => x.Notifications?.Count ?? 0)}");
            return taxDecSubmitteds;
        }

        /// <summary>
        /// Gán DocumentPath cho từng tờ khai = join tên các file trong folder Documents
        /// </summary>
        /// CreatedBy: vvkiet - 27.09.2026
        private void AssignDocumentPath(int profileID, int customerID, List<TaxDeclarationSubmitted> declarations)
        {
            if (declarations == null) return;

            foreach (var declaration in declarations)
            {
                if (declaration == null || string.IsNullOrWhiteSpace(declaration.TransactionID)) continue;

                var docFolder = Path.Combine(FileUtil.BASE_PATH, "OutputFiles", profileID.ToString(), customerID.ToString(), declaration.TransactionID, "Documents");
                declaration.DocumentPath = Directory.Exists(docFolder)
                    ? string.Join(",", Directory.GetFiles(docFolder, "*", SearchOption.AllDirectories).Select(Path.GetFileName))
                    : string.Empty;
            }
        }

        /// <summary>
        /// Upload file tờ khai/thông báo thuế lên server ASP để lưu trữ
        /// </summary>
        /// CreatedBy: ???
        /// ModifiedBy: vvkiet - 27.09.2026
        private async Task UploadFileToServer(int profileID, List<SyncTaxDecSubmittedOutputDetail> details, bool isFromDvc)
        {
            LogUtil.LogTrace($"UploadFileToServer START profileId={profileID}, isFromDvc={isFromDvc}");
            if (isFromDvc)
            {
                await UploadFileDvcToServer(profileID, details);
            }
            //else
            //{
            //    await UploadFileETaxToServer(profileID, details);
            //}
            LogUtil.LogTrace($"UploadFileToServer END profileId={profileID}, isFromDvc={isFromDvc}");
        }

        /// <summary>
        /// Upload file tờ khai/thông báo thuế lên server ASP để lưu trữ từ Dịch vụ công
        /// </summary>
        /// <param name="profileID"></param>
        /// <param name="details"></param>
        /// <returns></returns>
        /// CreatedBy: vvkiet - 27.09.2026
        private async Task UploadFileDvcToServer(int profileID, List<SyncTaxDecSubmittedOutputDetail> details)
        {
            LogUtil.LogTrace($"UploadFileDvcToServer START profileId={profileID}, countDetails={details?.Count ?? 0}");
            if (details == null || details.Count == 0) return;

            foreach (var iOutput in details)
            {
                if (iOutput.TaxDeclarationSubmitteds == null) continue;

                var basePath = $"{FileUtil.BASE_PATH}/OutputFiles/{profileID}/{iOutput.CustomerID}";
                if (!Directory.Exists(basePath)) continue;

                foreach (var iTaxDec in iOutput.TaxDeclarationSubmitteds)
                {
                    await _aspClient.UploadDvcDecFileToServer(
                            profileID,
                            FileTypeEnum.TaxDeclaration,
                            basePath,
                            iOutput.CustomerID,
                            iTaxDec.TransactionID);
                }
            }
            LogUtil.LogTrace($"UploadFileDvcToServer END profileId={profileID}, countDetails={details?.Count ?? 0}");
        }

        private async Task UploadFileToServer(int profileID, List<SyncTaxDecSubmittedOutputDetail> details)
        {
            if (details == null || details.Count == 0) return;

            foreach (var iOutput in details)
            {
                if (iOutput.TaxDeclarationSubmitteds == null) continue;

                foreach (var iTaxDec in iOutput.TaxDeclarationSubmitteds)
                {
                    var basePath = $"{FileUtil.BASE_PATH}/OutputFiles/{profileID}/{iOutput.CustomerID}/{iTaxDec.TransactionID}";
                    if (!Directory.Exists(basePath)) continue;

                    // ---------------------------------------------------------------
                    // Create sub‑folders: Declarations, Documents, Notifications
                    // ---------------------------------------------------------------
                    var declFolder = Path.Combine(basePath, "Declarations");
                    var docFolder = Path.Combine(basePath, "Documents");
                    var notiFolder = Path.Combine(basePath, "Notifications");
                    Directory.CreateDirectory(declFolder);
                    Directory.CreateDirectory(docFolder);
                    Directory.CreateDirectory(notiFolder);

                    // ---------------------------------------------------------------
                    // Move existing files into their proper folder
                    // ---------------------------------------------------------------
                    var allFiles = Directory.GetFiles(basePath);
                    // Build a quick lookup for notification file names
                    var notiNames = new HashSet<string>(
                        iTaxDec.Notifications?.Select(n => n.FileName ?? string.Empty) ?? Enumerable.Empty<string>(),
                        StringComparer.OrdinalIgnoreCase);

                    foreach (var filePath in allFiles)
                    {
                        var fileName = Path.GetFileName(filePath);
                        // Main declaration file (iTaxDec.FileName) stays in Declarations
                        string targetFolder;
                        if (!string.IsNullOrEmpty(iTaxDec.FileName) &&
                            fileName.Equals(iTaxDec.FileName, StringComparison.OrdinalIgnoreCase))
                        {
                            targetFolder = declFolder;
                        }
                        // Notification files go to Notifications
                        else if (notiNames.Contains(fileName))
                        {
                            targetFolder = notiFolder;
                        }
                        // Everything else is treated as a document (report, annex, pdf …)
                        else
                        {
                            targetFolder = docFolder;
                        }

                        var destPath = Path.Combine(targetFolder, fileName);
                        if (!File.Exists(destPath))
                        {
                            File.Move(filePath, destPath);
                        }
                    }

                    // ---------------------------------------------------------------
                    // Upload files from each folder
                    // ---------------------------------------------------------------
                    // 1️⃣ Upload main declaration (if exists)
                    if (!string.IsNullOrEmpty(iTaxDec.FileName))
                    {
                        try
                        {
                            await _aspClient.UploadTaxDecFileToServer(
                                profileID,
                                FileTypeEnum.TaxDeclaration,
                                declFolder,
                                iTaxDec.FileName,
                                iOutput.CustomerID,
                                iTaxDec.DisplayTransactionID);
                        }
                        catch (Exception exDecl)
                        {
                            LogUtil.LogError(exDecl);
                        }
                    }

                    // 2️⃣ Upload all document files (PDF, annexes, other XML not the main declaration)
                    foreach (var docPath in Directory.GetFiles(docFolder))
                    {
                        var docName = Path.GetFileName(docPath);

                        try
                        {
                            await _aspClient.UploadTaxDecFileToServer(
                                profileID,
                                FileTypeEnum.TaxDeclaration,
                                docFolder,
                                docName,
                                iOutput.CustomerID,
                                iTaxDec.DisplayTransactionID);
                        }
                        catch (Exception exDoc)
                        {
                            LogUtil.LogError(exDoc);
                        }
                    }

                    // 3️⃣ Upload notification files
                    foreach (var notiPath in Directory.GetFiles(notiFolder))
                    {
                        var notiName = Path.GetFileName(notiPath);
                        try
                        {
                            await _aspClient.UploadTaxDecFileToServer(
                                profileID,
                                FileTypeEnum.TaxNotification,
                                notiFolder,
                                notiName,
                                iOutput.CustomerID,
                                iTaxDec.DisplayTransactionID);
                        }
                        catch (Exception exNoti)
                        {
                            LogUtil.LogError(exNoti);
                        }
                    }
                }
            }
        }

        #region Thao tác với Form Control
        private void UpdateProgress(int value)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<int>(UpdateProgress), value);
            }
            else
            {
                progressBar1.Value = value;
            }
        }

        private void AppendProgress(int value)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action<int>(AppendProgress), value);
            }
            else
            {
                progressBar1.Value = Math.Min(100, progressBar1.Value + value);
            }
        }

        private void ShowSuccessForm()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ShowSuccessForm));
            }
            else
            {
                var frmSuccess = new frmSuccess("Đã hoàn thành đồng bộ tờ khai");
                frmSuccess.ShowDialog();
            }
        }

        private void ShowErrorForm()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(ShowErrorForm));
            }
            else
            {
                var frmError = new frmError("Đã có lỗi xảy ra, vui lòng thực hiện đồng bộ lại");
                frmError.ShowDialog();
            }
        }
        #endregion
    }
}
