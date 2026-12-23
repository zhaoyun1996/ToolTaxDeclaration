using MISA.ASP.ClientApp.Models;
using MISA.ASP.ClientApp.Models.ActionOutput.SyncTaxDec;
using MISA.ASP.ClientApp.Models.ActionOutput.SynTaxDec;
using MISA.ASP.ClientApp.Models.Enums;
using MISA.ASP.ClientApp.Utils.Logging;
using Newtonsoft.Json;
using System;
using System.Configuration;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Threading.Tasks;

namespace MISA.ASP.ClientApp.Utils.Clients
{
    internal class ASPClient
    {
        private readonly static string ASP_APP_URL = ConfigurationManager.AppSettings["ASP_App_Url"];
        private readonly static string ASP_API_URL = ConfigurationManager.AppSettings["ASP_Api_Url"];
        public HttpClient _client { get; set; }

        public ASPClient()
        {
            _client = new HttpClient() { BaseAddress = new Uri(ASP_API_URL) };
        }

        public void SetAuthentication(string accessToken)
        {
            _client.DefaultRequestHeaders.Add("Authorization", $"Bearer {accessToken}");
        }

        public async Task<VersionInfor> GetLastestVersion()
        {
            try
            {
                var message = await _client.GetAsync($"api/ETaxDeclaration/GetLastestVersion");
                message.EnsureSuccessStatusCode();
                var content = await message.Content.ReadAsStringAsync();
                var contentObject = JsonConvert.DeserializeObject<ApiResult<string>>(content);
                return JsonConvert.DeserializeObject<VersionInfor>(contentObject.Data);
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex);
                throw ex;
            }
        }

        public async Task<ActionInfor> GetActionInfor(string actionID)
        {
            try
            {
                var message = await _client.GetAsync($"api/ETaxDeclaration/GetActionDetail?actionID={actionID}");
                message.EnsureSuccessStatusCode();
                var content = await message.Content.ReadAsStringAsync();
                var contentObject = JsonConvert.DeserializeObject<ApiResult<ActionInfor>>(content);
                return contentObject.Data;
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, "GetActionInfor");
                LogUtil.LogInfo(JsonConvert.SerializeObject(_client));
                throw ex;
            }
        }

        public async Task UpdateETaxAccountState(int profileID, CheckETaxAccountOutput output)
        {
            try
            {
                LogUtil.LogInfo("UpdateETaxAccountState:" + JsonConvert.SerializeObject(output));
                var byteContent = new ByteArrayContent(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(output)));
                byteContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                var message = await _client.PostAsync($"api/{profileID}/ETaxDeclaration/UpdateETaxAccountState", byteContent);
                LogUtil.LogInfo(JsonConvert.SerializeObject(message));
                LogUtil.LogInfo(await message.Content.ReadAsStringAsync());
                message.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, "UpdateETaxAccountState");
                LogUtil.LogInfo(JsonConvert.SerializeObject(_client));
                throw ex;
            }
        }

        public async Task InsertTaxDecRegistered(int profileID, SyncTaxDecRegisteredOutput output)
        {
            try
            {
                LogUtil.LogInfo("InsertTaxDecRegistered:" + JsonConvert.SerializeObject(output));
                var byteContent = new ByteArrayContent(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(output)));
                byteContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                var message = await _client.PostAsync($"api/{profileID}/ETaxDeclaration/SyncRegistered", byteContent);
                LogUtil.LogInfo(JsonConvert.SerializeObject(message));
                LogUtil.LogInfo(await message.Content.ReadAsStringAsync());
                message.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, "InsertTaxDecRegistered");
                LogUtil.LogInfo(JsonConvert.SerializeObject(_client));
                throw ex;
            }
        }

        public async Task InsertTaxDecSubmitted(int profileID, SyncTaxDecSubmittedOutput output)
        {
            try
            {
                LogUtil.LogInfo("InsertTaxDecSubmitted:" + JsonConvert.SerializeObject(output));
                var byteContent = new ByteArrayContent(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(output)));
                byteContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                var message = await _client.PostAsync($"api/{profileID}/ETaxDeclaration/SyncSubmitted", byteContent);
                LogUtil.LogInfo(JsonConvert.SerializeObject(message));
                LogUtil.LogInfo(await message.Content.ReadAsStringAsync());
                message.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, "InsertTaxDecSubmitted");
                LogUtil.LogInfo(JsonConvert.SerializeObject(_client));
                throw ex;
            }
        }

        public async Task InsertPaymentRequest(int profileID, SyncPaymentRequestOutput output)
        {
            try
            {
                LogUtil.LogInfo("InsertPaymentRequest:" + JsonConvert.SerializeObject(output));
                var byteContent = new ByteArrayContent(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(output)));
                byteContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                var message = await _client.PostAsync($"api/{profileID}/EPaymentRequest/SyncPaymentRequest", byteContent);
                LogUtil.LogInfo(JsonConvert.SerializeObject(message));
                LogUtil.LogInfo(await message.Content.ReadAsStringAsync());
                message.EnsureSuccessStatusCode();
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, "InsertPaymentRequest");
                LogUtil.LogInfo(JsonConvert.SerializeObject(_client));
                throw ex;
            }
        }

        public async Task UploadTaxDecFileToServer(int profileID, FileTypeEnum fileType, string localFilePath, string localFileName, int customerID, string transactionID)
        {
            try
            {
                using (var multipartFormContent = new MultipartFormDataContent())
                {
                    var fileStreamContent = new StreamContent(File.OpenRead($"{localFilePath}\\{localFileName}"));
                    multipartFormContent.Add(fileStreamContent, name: "file", fileName: localFileName);
                    var message = await _client.PostAsync($"api/{profileID}/EtaxDeclaration/UploadTaxDecFile?type={fileType}&customerID={customerID}&transactionID={transactionID}", multipartFormContent);
                    message.EnsureSuccessStatusCode();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public async Task<HttpResponseMessage> GetTaxDecFileFromServer(int profileID, int customerID, string transactionID, FileTypeEnum fileType, string fileName)
        {
            try
            {
                var message = await _client.GetAsync($"api/{profileID}/ETaxDeclaration/GetTaxDecFile?type={fileType}&customerID={customerID}&transactionID={transactionID}&fileName={fileName}");
                message.EnsureSuccessStatusCode();
                return message;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public async Task UploadPaymentRequestFileToServer(int profileID, FileTypeEnum fileType, string localFilePath, string localFileName, int customerID)
        {
            try
            {
                using (var multipartFormContent = new MultipartFormDataContent())
                {
                    var fileStreamContent = new StreamContent(File.OpenRead($"{localFilePath}\\{localFileName}"));
                    multipartFormContent.Add(fileStreamContent, name: "file", fileName: localFileName);
                    var message = await _client.PostAsync($"api/{profileID}/EPaymentRequest/UploadPaymentRequestFile?type={fileType}&customerID={customerID}", multipartFormContent);
                    message.EnsureSuccessStatusCode();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public async Task<HttpResponseMessage> GetPaymentRequestFileFromServer(int profileID, int customerID, FileTypeEnum fileType, string fileName)
        {
            try
            {
                var message = await _client.GetAsync($"api/{profileID}/EPaymentRequest/GetPaymentRequestFile?type={fileType}&customerID={customerID}&fileName={fileName}");
                message.EnsureSuccessStatusCode();
                return message;
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        /// <summary>
        /// Callback về để trả kết quả luồng tra cứu tờ khai đã nộp (Dịch vụ công)
        /// </summary>
        /// CreatedBy: vvkiet - 27.09.2026
        public async Task InsertDvcDecSubmitted(int profileID, SyncDvcDecSubmittedOutput output)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            try
            {
                LogUtil.LogTrace($"ASPClient.InsertDvcDecSubmitted START profileId={profileID}");
                var detailCount = output?.Details?.Count ?? 0;
                var declarationCount = output?.Details?.Sum(x => x.DvcDeclarationSubmitteds?.Count ?? 0) ?? 0;
                var notificationCount = output?.Details?.Sum(x => x.DvcDeclarationSubmitteds?.Sum(d => d.Notifications?.Count ?? 0) ?? 0) ?? 0;
                LogUtil.LogTrace($"ASPClient.InsertDvcDecSubmitted.Callback START profileId={profileID} detailCount={detailCount} declarationCount={declarationCount} notificationCount={notificationCount}");
                var byteContent = new ByteArrayContent(Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(output)));
                byteContent.Headers.ContentType = new MediaTypeHeaderValue("application/json");
                var message = await _client.PostAsync($"api/{profileID}/DvcRawDeclaration/SyncSubmitted", byteContent);
                LogUtil.LogTrace($"ASPClient.InsertDvcDecSubmitted RESPONSE profileId={profileID} status={(int)message.StatusCode} elapsedMs={watch.ElapsedMilliseconds}");
                message.EnsureSuccessStatusCode();
                LogUtil.LogTrace($"ASPClient.InsertDvcDecSubmitted END profileId={profileID} elapsedMs={watch.ElapsedMilliseconds}");
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, $"ASPClient.InsertDvcDecSubmitted FAILED profileId={profileID} elapsedMs={watch.ElapsedMilliseconds}");
                throw;
            }
        }

        /// <summary>
        /// Upload file Tờ khai thuế/ thông báo thuế lên server ASP để lưu trữ lại
        /// </summary>
        /// CreatedBy: vvkiet - 27.09.2026
        public async Task UploadDvcDecFileToServer(int profileID, FileTypeEnum fileType, string localFilePath, int customerID, string transactionID)
        {
            var watch = System.Diagnostics.Stopwatch.StartNew();
            LogUtil.LogTrace($"ASPClient.UploadDvcDecFileToServer START profileId={profileID} customerId={customerID}");

            // Tạo file zip tạm
            var timestamp = DateTime.Now.ToString("yyyyMMddHHmmss");
            string tempZipPath = Path.Combine(localFilePath, $"{transactionID}_{timestamp}.zip");

            LogUtil.LogTrace($"ASPClient.UploadDvcDecFileToServer After created file zip profileId={profileID} customerId={customerID}");

            try
            {
                // Lệnh này sẽ nén toàn bộ nội dung và GIỮ NGUYÊN cấu trúc thư mục con bên trong
                ZipFile.CreateFromDirectory($"{localFilePath}/{transactionID}", tempZipPath);
                using (var multipartFormContent = new MultipartFormDataContent())
                {
                    LogUtil.LogTrace($"ASPClient.UploadDvcDecFileToServer.CallServer START profileId={profileID} customerId={customerID}");
                    var fileStreamContent = new StreamContent(File.OpenRead(tempZipPath));
                    // Khai bao ro kieu noi dung cua part file
                    fileStreamContent.Headers.ContentType = new MediaTypeHeaderValue("application/zip");
                    multipartFormContent.Add(fileStreamContent, name: "file", fileName: Path.GetFileName(tempZipPath));
                    // Gọi API mới dành cho việc upload folder zip
                    var message = await _client.PostAsync(
                        $"api/{profileID}/DvcRawDeclaration/UploadDvcDecFile?type={fileType}&customerID={customerID}&transactionID={transactionID}",
                        multipartFormContent
                    );
                    message.EnsureSuccessStatusCode();
                    LogUtil.LogTrace($"ASPClient.UploadDvcDecFileToServer.CallServer END profileId={profileID} customerId={customerID} status={(int)message.StatusCode} elapsedMs={watch.ElapsedMilliseconds}");
                }
            }
            catch (Exception ex)
            {
                LogUtil.LogError(ex, $"ASPClient.UploadDvcDecFileToServer.CallServer FAILED profileId ={ profileID} customerId ={ customerID} elapsedMs ={ watch.ElapsedMilliseconds}");
            }
            finally
            {
                LogUtil.LogTrace($"ASPClient.UploadDvcDecFileToServer.DeleteFileZip START profileId={profileID} customerId={customerID}");
                // Dọn dẹp file zip tạm ở client sau khi đẩy xong
                if (File.Exists(tempZipPath)) File.Delete(tempZipPath);
                LogUtil.LogTrace($"ASPClient.UploadDvcDecFileToServer.DeleteFileZip END profileId={profileID} customerId={customerID}");
            }
        }
    }
}
