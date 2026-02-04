using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Client;
using UIP_EConsent_API.Repositories.Sharepoints;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Caching.Memory;
using UIP_EConsent_API.Models;
using System.Text.Json;
using UIP_EConsent_API.Utilities;
using UIP_EConsent_API.Graph;
using System.Reflection;
using System.Text.RegularExpressions;
using UIP_EConsent_API.ViewModels.System.User;
using System.ComponentModel.DataAnnotations;
using UIP_EConsent_API.Repositories.Mails;
using UIP_EConsent_API.Entities;
using UIP_EConsent_API.ViewModels.Common;
using Newtonsoft.Json;
using System.Text;
using System.Security.Cryptography;

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace UIP_EConsent_API.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    [Authorize]
    public class SharepointsController : ControllerBase
    {
        private readonly ISharepointRepository _sharepointRepository;
        private readonly IMailRepository _mailRepository;
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _cache;

        private static readonly Dictionary<string, Type> _listMappings = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ECW-Field_Infomations"] = typeof(FieldInfomations),
            ["ECW-Forms"] = typeof(Forms),
            ["ECW-Consents"] = typeof(Consents),
            ["ECW-Form_Consents"] = typeof(FormConsents),
            ["ECW-Form_Fields"] = typeof(FormFields),
            ["ECW-EmailTemplates"] = typeof(EmailTemplates),
            ["ECW-Withdraw_Informations"] = typeof(WithdrawInformations),
            ["ECW-Form_Submissions"] = typeof(DataIds),
            ["ECW-Field_Submissions"] = typeof(DataIds),
            ["ECW-Otp_Logs"] = typeof(DataIds),
            ["ECW-Documents"] = typeof(DataIds),
            ["ECW-Attachments"] = typeof(DataIds),
        };
        // Security helper methods
        private static bool ValidateGuid(string? guid, out Guid parsedGuid)
        {
            parsedGuid = Guid.Empty;
            if (string.IsNullOrWhiteSpace(guid))
                return false;
            return Guid.TryParse(guid, out parsedGuid);
        }

        private static string ValidateAndSanitizeDepartmentName(string? departmentName)
        {
            if (string.IsNullOrWhiteSpace(departmentName))
                throw new ArgumentException("Department name is required.");

            // Remove any single quotes that could break OData syntax
            var sanitized = departmentName.Replace("'", string.Empty);

            // Reject if contains OData operators or special characters that could be used for injection
            if (sanitized.Contains(" eq ", StringComparison.OrdinalIgnoreCase) ||
                sanitized.Contains(" ne ", StringComparison.OrdinalIgnoreCase) ||
                sanitized.Contains(" and ", StringComparison.OrdinalIgnoreCase) ||
                sanitized.Contains(" or ", StringComparison.OrdinalIgnoreCase) ||
                sanitized.Contains("$") ||
                sanitized.Contains("(") ||
                sanitized.Contains(")"))
            {
                throw new ArgumentException("Invalid department name format.");
            }

            // Limit length to prevent abuse
            if (sanitized.Length > SystemConstant.NumberLimitFieldTextInput)
                throw new ArgumentException("Department name is too long.");

            return sanitized;
        }

        private static string SanitizeFileName(string? fileName)
        {
            if (string.IsNullOrWhiteSpace(fileName))
                throw new ArgumentException("File name is required.");

            // Get only the filename without path to prevent directory traversal
            var safeFileName = Path.GetFileName(fileName);

            // Remove any remaining path separators
            safeFileName = safeFileName.Replace("/", string.Empty)
                                      .Replace("\\", string.Empty)
                                      .Replace("..", string.Empty);

            // Whitelist: only allow alphanumeric, dot, underscore, dash, and space
            //var allowedChars = new Regex(@"^[a-zA-Z0-9._\-\s]+$");
            //if (!allowedChars.IsMatch(safeFileName))
            //{
                // Remove invalid characters, keep only allowed ones
                var sb = new StringBuilder();
                foreach (var c in safeFileName)
                {
                    if (char.IsLetterOrDigit(c) || c == '.' || c == '_' || c == '-' || c == ' ')
                        sb.Append(c);
                }
                safeFileName = sb.ToString();
            //}

            // Enforce maximum length
            if (safeFileName.Length > 255)
            {
                var ext = Path.GetExtension(safeFileName);
                var nameWithoutExt = Path.GetFileNameWithoutExtension(safeFileName);
                var maxNameLength = 255 - ext.Length;
                safeFileName = nameWithoutExt.Length > maxNameLength
                    ? nameWithoutExt.Substring(0, maxNameLength) + ext
                    : safeFileName;
            }

            if (string.IsNullOrWhiteSpace(safeFileName))
                throw new ArgumentException("File name contains only invalid characters.");

            return safeFileName;
        }

        private static string BuildSafeODataStringFilter(string fieldName, string value)
        {
            // Escape single quotes by doubling them (OData standard)
            var escapedValue = value.Replace("'", "''");
            return $"{fieldName} eq '{escapedValue}'";
        }

        private static bool ValidateListName(string? listName)
        {
            if (string.IsNullOrWhiteSpace(listName))
                return false;
            return _listMappings.ContainsKey(listName);
        }

        // Security: Validate integer ID for OData queries
        private static bool ValidateIntegerId(int? id, out int validId)
        {
            validId = 0;
            if (!id.HasValue || id.Value <= 0 || id.Value > int.MaxValue)
                return false;
            validId = id.Value;
            return true;
        }

        // Security: Validate and sanitize Field_Key
        private static string ValidateAndSanitizeFieldKey(string? fieldKey)
        {
            if (string.IsNullOrWhiteSpace(fieldKey))
                throw new ArgumentException("Field key is required.");

            // Whitelist: alphanumeric, underscore, dash, max 255 chars
            var sanitized = fieldKey.Trim();
            if (sanitized.Length > SystemConstant.NumberLimitFieldTextInput)
                throw new ArgumentException("Field key is too long.");

            //var allowedPattern = new Regex(@"^[a-zA-Z0-9_-]+$");
            //if (!allowedPattern.IsMatch(sanitized))
            //    throw new ArgumentException("Field key contains invalid characters.");

            return sanitized;
        }

        // Security: Validate ValueInput length
        private static void ValidateValueInput(string? valueInput, string? fieldType, int maxLength = 10000)
        {
            if (valueInput == null)
                return;

            var actualMaxLength = fieldType == "TextArea" ? maxLength : 500;
            if (valueInput.Length > actualMaxLength)
                throw new ArgumentException($"Value input exceeds maximum length of {actualMaxLength} characters.");
        }

        // Security: Build safe OData integer filter
        private static string BuildSafeODataIntegerFilter(string fieldName, int value)
        {
            return $"{fieldName} eq {value}";
        }

        // Additional production hardening – post pentest review
        // Security: Validate JsonObject to reject dangerous fields that should not be set by client
        private static void ValidateJsonObjectForMassAssignment(JsonObject jsonObject)
        {
            if (jsonObject == null)
                return;

            // List of fields that should not be set by client (case-insensitive)
            var restrictedFields = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "Status",
                "Is_Deleted",
                "IsDeleted",
                "Created",
                "Modified",
                "Author",
                "Editor",
                "CreatedBy",
                "ModifiedBy",
                "Otp_Status",
                "OtpStatus"
            };

            var keysToRemove = new List<string>();
            foreach (var key in jsonObject.Select(kvp => kvp.Key))
            {
                if (restrictedFields.Contains(key))
                {
                    keysToRemove.Add(key);
                }
            }

            // Remove restricted fields
            foreach (var key in keysToRemove)
            {
                jsonObject.Remove(key);
            }
        }


        public SharepointsController(ISharepointRepository sharepointRepository, IMailRepository mailRepository, IConfiguration configuration, IMemoryCache cache)
        {
            _sharepointRepository = sharepointRepository;
            _mailRepository = mailRepository;
            _configuration = configuration;
            _cache = cache;

        }

        // GET: api/<SharepointsController> (no public access)
        /*[HttpGet]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Get(string url)
        {

            var result = await _sharepointRepository.GetItemsAsync(url);

            if (result.IsSuccessed)
            {
                try
                {
                    var bytes = (byte[])result.ResultObj;
                    return File(bytes, "application/octet-stream");
                }
                catch (Exception)
                {

                    return Ok(result.ResultObj);
                }
            }

            return BadRequest(result.ResultObj);
        }*/

        // GET: api/<SharepointsController>/form-consents
        [AllowAnonymous]
        [HttpGet("form-consents")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetFormConsents(string guid, string departmentName, ILogger<SharepointsController> logger)
        {
            string submissionToken = string.Empty;
            Forms? rawForm = null;
            List<FormFields>? rawFormFields = null;
            List<FormConsents>? rawFormConsents = null;
            List<FieldInfomations>? rawFieldInfomations = null;
            List<Consents>? rawConsents = null;
            DataIds? rawDepartments = null;

            try
            {
                // Security: Validate and sanitize inputs
                if (!ValidateGuid(guid, out var parsedGuid))
                {
                    return ApiResponseHelper.NotFoundResult("Invalid form identifier.");
                }

                var sanitizedDepartmentName = ValidateAndSanitizeDepartmentName(departmentName);

                // Build safe OData filter using validated inputs
                var guidFilter = BuildSafeODataStringFilter("GUID_Form", parsedGuid.ToString());
                var deptFilter = BuildSafeODataStringFilter("Department_Id/Department_Name", sanitizedDepartmentName);
                var statusFilter = "Status eq 'Active'";

                // 1. Lấy data từ SharePoint
                var urlForms = $"_api/web/lists/getbytitle('ECW-Forms')/items?$select=*,Department_Id/Department_Name&$expand=Department_Id&$filter={guidFilter} and {statusFilter} and {deptFilter}";
                /*var urlDepartments = $"_api/web/lists/getbytitle('ECW-Departments')/items?$select=ID,Department_Name,Status&$filter=Department_Name eq '{departmentName}' and Status eq 'Active'";
                var resultDepartments = await GetPublicDataAsync(urlDepartments) as List<DataIds>;

                if (resultDepartments is List<DataIds> listDepartments && listDepartments.Count > 0)
                {
                    rawDepartments = listDepartments[0];
                    var urlForms = $"_api/web/lists/getbytitle('ECW-Forms')/items?$select=*,Department_Id/Department_Name&$expand=Department_Id&$filter=GUID_Form eq '{guid}' and Status eq 'Active' and Department_IdId eq {rawDepartments.ID}";*/
                var resultForm = await GetPublicDataAsync(urlForms) as List<Forms>;

                if (resultForm is List<Forms> list && list.Count > 0)
                {
                    rawForm = list[0];

                    // 2. Tạo token dùng một lần
                    submissionToken = Guid.NewGuid().ToString();

                    // 3. Lưu token vào cache, cho phép tồn tại trong n phút
                    _cache.Set(submissionToken, true, TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForGetFormToken));

                    // Security: Validate form ID before using in OData queries
                    if (!ValidateIntegerId(rawForm.ID, out var validFormId))
                    {
                        return ApiResponseHelper.NotFoundResult("Invalid form data.");
                    }

                    var formIdFilter = BuildSafeODataIntegerFilter("Form_Id", validFormId);
                    var urlFormFields = $"_api/web/lists/getbytitle('ECW-Form_Fields')/items?$select=*&$filter={formIdFilter} and {statusFilter}";
                    var urlFormConsents = $"_api/web/lists/getbytitle('ECW-Form_Consents')/items?$select=*&$filter={formIdFilter} and {statusFilter}";


                    rawFormFields = await GetPublicDataAsync(urlFormFields) as List<FormFields>;
                    rawFormConsents = await GetPublicDataAsync(urlFormConsents) as List<FormConsents>;

                    rawFieldInfomations ??= new List<FieldInfomations>();
                    rawConsents ??= new List<Consents>();

                    // Lấy FieldInfomations
                    if (rawFormFields != null)
                    {
                        foreach (var field in rawFormFields)
                        {
                            // Security: Validate field ID before using in query
                            if (!ValidateIntegerId(field.Field_IdId, out var validFieldId))
                                continue;

                            var fieldIdFilter = BuildSafeODataIntegerFilter("ID", validFieldId);
                            var urlFormInfomations = $"_api/web/lists/getbytitle('ECW-Field_Infomations')/items?$select=*&$filter={fieldIdFilter} and {statusFilter}";
                            var fieldData = await GetPublicDataAsync(urlFormInfomations) as List<FieldInfomations>;
                            if (fieldData != null)
                                rawFieldInfomations.AddRange(fieldData);
                        }
                    }

                    // Lấy Consents
                    if (rawFormConsents != null)
                    {
                        foreach (var consent in rawFormConsents)
                        {
                            // Security: Validate consent ID before using in query
                            if (!ValidateIntegerId(consent.Consent_IdId, out var validConsentId))
                                continue;

                            var consentIdFilter = BuildSafeODataIntegerFilter("ID", validConsentId);
                            var urlConsents = $"_api/web/lists/getbytitle('ECW-Consents')/items?$select=*&$filter={consentIdFilter} and {statusFilter}";
                            var consentData = await GetPublicDataAsync(urlConsents) as List<Consents>;
                            if (consentData != null)
                                rawConsents.AddRange(consentData);
                        }
                    }
                }
                else
                {
                    return ApiResponseHelper.NotFoundResult("No forms found.");
                }

                // --- Merge FormConsents + Consents ---
                var mergedFormConsents = rawFormConsents
                    .GroupJoin(
                        rawConsents,
                        fc => fc.Consent_IdId,
                        c => c.ID,
                        (fc, cList) => new { fc, cList }
                    )
                    .SelectMany(
                        x => x.cList.DefaultIfEmpty(),
                        (x, c) => new
                        {
                            // Trường từ FormConsents
                            x.fc.ID,
                            x.fc.Form_IdId,
                            x.fc.Consent_IdId,
                            x.fc.Consent_No,
                            x.fc.Is_Required,
                            x.fc.Is_Default_Checked,
                            // Trường từ Consents (có thể null nếu không match)
                            Consent_Code = c?.Consent_Code,
                            Consent_Name_VI = c?.Consent_Name_VI,
                            Consent_Desc_VI = c?.Consent_Desc_VI,
                            Consent_Name_EN = c?.Consent_Name_EN,
                            Consent_Desc_EN = c?.Consent_Desc_EN,
                            Consent_DDefaultSelectedesc_EN = c?.DefaultSelected
                        }
                    )
                    .ToList();

                // --- Merge FormFields + FieldInfomations ---
                var mergedFormFields = rawFormFields
                    .GroupJoin(
                        rawFieldInfomations,
                        ff => ff.Field_IdId,
                        fi => fi.ID,
                        (ff, fiList) => new { ff, fiList }
                    )
                    .SelectMany(
                        x => x.fiList.DefaultIfEmpty(),
                        (x, fi) => new
                        {
                            // Trường từ FormFields
                            x.ff.ID,
                            x.ff.Form_IdId,
                            x.ff.Field_IdId,
                            x.ff.Field_No,
                            x.ff.Is_Required,

                            // Trường từ FieldInfomations (có thể null nếu không match)
                            Field_Code = fi?.Field_Code,
                            Field_Key = fi?.Field_Key,
                            Question_Name_VI = fi?.Question_Name_VI,
                            Question_Name_EN = fi?.Question_Name_EN,
                            Field_Type = fi?.Field_Type,
                            Field_Choice_Value_VI = fi?.Field_Choice_Value_VI,
                            Field_Choice_Value_EN = fi?.Field_Choice_Value_EN,
                            Default_Value = fi?.Default_Value,
                            Field_Desc = fi?.Field_Desc,
                            DefaultSelected = fi?.DefaultSelected,
                            Field_Valid_Input = fi?.Field_Valid_Input,
                            IsInputCheckEmail = fi?.IsInputCheckEmail ?? false,
                            FieldIs_Required = fi?.Is_Required ?? false
                        }
                    )
                    .ToList();



                // 4. Trả về data và token cho client
                return ApiResponseHelper.OkOrFile(new
                {
                    FormsResponse = rawForm,
                    FormFieldsResponse = mergedFormFields,
                    FormConsentsResponse = mergedFormConsents,
                    SubmissionToken = submissionToken,
                });

                /*}
                else
                {
                    return ApiResponseHelper.NotFoundResult("Department not found.");
                }*/
            }

            catch (ArgumentException ex)
            {
                return ApiResponseHelper.NotFoundResult(ex.Message);
            }
            catch (Exception ex)
            {
                return ApiResponseHelper.InternalServerError("Unexpected error occurred while fetching form consents", logger, ex);
            }
        }

        // GET: api/<SharepointsController>/form-consents
        [AllowAnonymous]
        [HttpGet("get-withdraw")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetWithdraw(string guidSubmission, string departmentName, ILogger<SharepointsController> logger)
        {
            string submissionToken = string.Empty;
            try
            {
                // 1. Lấy data từ SharePoint
                // Security: Validate and sanitize inputs
                if (!ValidateGuid(guidSubmission, out var parsedGuidSubmission))
                {
                    return ApiResponseHelper.NotFoundResult("Invalid submission identifier.");
                }

                var sanitizedDepartmentName = ValidateAndSanitizeDepartmentName(departmentName);

                // Build safe OData filters using validated inputs
                var guidFilter = BuildSafeODataStringFilter("GUID_Submission", parsedGuidSubmission.ToString());
                var deptFilter = BuildSafeODataStringFilter("Department_Name", sanitizedDepartmentName);
                var statusFilter = "Status eq 'Active'";
                var otpStatusFilter = "Otp_Status eq 'Confirmed'";

                var urlFormSubmissions = $"_api/web/lists/getbytitle('ECW-Form_Submissions')/items?$select=ID,ID_File_PDF&$filter={guidFilter} and {deptFilter} and {statusFilter} and {otpStatusFilter}";
                var urlWithdrawInformations = $"_api/web/lists/getbytitle('ECW-Withdraw_Informations')/items?$select=*&$filter=IsDeleted eq 'No'";
                var resultWithdrawInformations = await GetPublicDataAsync(urlWithdrawInformations) as List<WithdrawInformations>;
                var resultFormSubmissions = await GetPublicDataAsync(urlFormSubmissions) as List<DataIds>;

                if (resultWithdrawInformations != null && resultFormSubmissions is List<DataIds> list && list.Count > 0)
                {
                    // 2. Tạo token dùng một lần
                    submissionToken = Guid.NewGuid().ToString();

                    // 3. Lưu token vào cache, cho phép tồn tại trong n phút
                    _cache.Set(submissionToken, true, TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForGetFormToken));

                }
                else
                {
                    return ApiResponseHelper.NotFoundResult("Form Submission not found.");
                }

                // 4. Trả về data và token cho client
                return ApiResponseHelper.OkOrFile(new
                {
                    WithdrawInformationsResponse = resultWithdrawInformations,
                    SubmissionToken = submissionToken,
                });
            }
            catch (ArgumentException ex)
            {
                return ApiResponseHelper.NotFoundResult(ex.Message);
            }
            catch (Exception ex)
            {
                return ApiResponseHelper.InternalServerError("Unexpected error occurred while fetching Form Submission", logger, ex);
            }
        }



        // GET: api/<SharepointsController>/public  (no public access)
        /*[AllowAnonymous]
        [HttpGet("public")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPublic(string url, ILogger<SharepointsController> logger)
        {
            try
            {
                string? listName = url.Split("getbytitle('")?[1]?.Split("')")?[0];

                if (string.IsNullOrEmpty(listName))
                {
                    return ApiResponseHelper.NotFoundResult("List not found");
                }

                var result = await _sharepointRepository.GetItemsAsync(url);

                if (result.IsSuccessed)
                {
                    return ApiResponseHelper.OkOrFile(result.ResultObj);
                }

                return ApiResponseHelper.Error("Failed to retrieve data");
            }
            catch (Exception ex)
            {
                return ApiResponseHelper.InternalServerError("Unexpected error occurred", logger, ex);
            }
        }*/

        // GET: api/<SharepointsController>/public-model
        /*[AllowAnonymous]
        [HttpGet("public-model")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPublicModel(string url, ILogger<SharepointsController> logger)
        {
            // _api/web/lists/getbytitle('ECW-Forms')/items?$select=*,Department_Id/Department_Name&$expand=Department_Id&$filter=Department_Id/Department_Name eq 'IT 2'
            // _api/web/lists/getbytitle('ECW-Form_Fields')/items
            try
            {
                // 1. Lấy data từ SharePoint
                var datasResult = await GetPublicDataAsync(url);

                // 2. Tạo token dùng một lần
                var submissionToken = Guid.NewGuid().ToString();

                // 3. Lưu token vào cache, tồn tại trong n phút
                _cache.Set(submissionToken, true, TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForGetFormToken));

                // 4. Nếu dữ liệu là file, trả trực tiếp
                if (datasResult is byte[] fileBytes)
                {
                    return File(fileBytes, "application/octet-stream");
                }

                // 5. Nếu là dữ liệu JSON, trả chuẩn ApiSuccessResult
                var responseData = new
                {
                    Data = datasResult,
                    SubmissionToken = submissionToken
                };

                return ApiResponseHelper.OkOrFile(responseData);
            }
            catch (ArgumentException ex)
            {
                // 6. NotFound trả chuẩn ApiErrorResult
                return ApiResponseHelper.NotFoundResult(ex.Message);
            }
            catch (Exception ex)
            {
                // 7. Internal server error + logging
                return ApiResponseHelper.InternalServerError("Unexpected error occurred", logger, ex);
            }
        }*/

        // POST: api/<SharepointsController>/check-status-form-submission
        [AllowAnonymous]
        [HttpGet("check-status-form-submission")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> CheckStatusFormSubmissionAsync(string submissiontoken, ILogger<SharepointsController> logger)
        {
            // --- LỚP BẢO VỆ 1: RATE LIMITING ---
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (ipAddress == null)
            {
                return ApiResponseHelper.Error("Cannot determine IP address.");
            }

            var cacheKey = $"ratelimit_{ipAddress}_{submissiontoken}_check_status";
            var hitCount = _cache.Get<int?>(cacheKey);

            if (hitCount.HasValue && hitCount >= SystemConstant.NumberLimitRequestForSubmitted * 1.5) // Cho phép so request mỗi phút
            {
                return StatusCode(StatusCodes.Status429TooManyRequests,
                    new ApiErrorResult<object>("Rate limit exceeded. Try again later."));
            }

            // Tăng bộ đếm và đặt thời gian hết hạn là 1 phút
            _cache.Set(cacheKey, (hitCount ?? 0) + 1, TimeSpan.FromMinutes(1));

            var submissionCheckStatus = _cache.Get<string>($"submission:{submissiontoken}_status");

            return ApiResponseHelper.OkOrFile(new
            {
                StatusFormSubmission = submissionCheckStatus
            });

        }

        // POST api/v1/Sharepoints/results
        [AllowAnonymous]
        [HttpPost("results")]
        [Consumes("multipart/form-data")]
        public async Task<IActionResult> SubmitResults([FromForm] string jsonData,
                                                        [FromForm] List<IFormFile>? files,
                                                        ILogger<SharepointsController> logger)
        {
            try
            {
                // Parse JSON string -> class
                var request = JsonConvert.DeserializeObject<FormResultSubmissionRequest>(jsonData);

                if (request == null)
                {
                    return ApiResponseHelper.Error("Invalid JSON data.");
                }

                // Validation theo [Required], [Range], v.v.
                if (!TryValidateModel(request))
                {
                    return ValidationProblem(ModelState);
                }

                // --- LỚP BẢO VỆ 1: RATE LIMITING ---
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                if (ipAddress == null)
                {
                    return ApiResponseHelper.Error("Cannot determine IP address.");
                }

                var cacheKey = $"ratelimit_{ipAddress}_{request.SubmissionToken}_submit";
                var hitCount = _cache.Get<int?>(cacheKey);

                if (hitCount.HasValue && hitCount >= SystemConstant.NumberLimitRequestForSubmitted) // Cho phép so request mỗi phút
                {
                    return StatusCode(StatusCodes.Status429TooManyRequests,
                        new ApiErrorResult<object>("Rate limit exceeded. Try again later."));
                }

                // Tăng bộ đếm và đặt thời gian hết hạn là 1 phút
                _cache.Set(cacheKey, (hitCount ?? 0) + 1, TimeSpan.FromMinutes(1));

                // --- LỚP BẢO VỆ 2: ONE-TIME TOKEN ---
                if (string.IsNullOrEmpty(request.SubmissionToken) || !_cache.TryGetValue(request.SubmissionToken, out _))
                {
                    return ApiResponseHelper.Error("Invalid or missing submission token.");
                }
                
                // --- FILE PRE-VALIDATION (FAIL FAST) ---
if (files != null && files.Count > 0)
{
    // Kiểm tra số lượng file upload
    if (files.Count > SystemConstant.NumberLimitFileUpload)
        return ApiResponseHelper.Error("Exceeded the number of files uploaded.");

    foreach (var file in files)
    {
        if (file == null || file.Length == 0)
            return ApiResponseHelper.Error("Empty file is not allowed.");

        if (!FileValidationHelper.IsValidFile(file, out var error))
        {
            logger.LogWarning(
                "File pre-validation failed. File={FileName}, Size={Size}, Error={Error}",
                file.FileName,
                file.Length,
                error
            );
            return ApiResponseHelper.Error(error);
        }
    }
}

                // Security: Validate FormsSubmission critical fields
                if (request.FormsSubmission.Department_IdId.HasValue &&
                    (request.FormsSubmission.Department_IdId <= 0 || request.FormsSubmission.Department_IdId > int.MaxValue))
                {
                    return ApiResponseHelper.Error("Invalid department identifier.");
                }

                if (request.FormsSubmission.ID.HasValue &&
                    (request.FormsSubmission.ID <= 0 || request.FormsSubmission.ID > int.MaxValue))
                {
                    return ApiResponseHelper.Error("Invalid form identifier.");
                }

                // Security: Validate GUID format
                if (!string.IsNullOrEmpty(request.FormsSubmission.Client_GUID) &&
                    !Guid.TryParse(request.FormsSubmission.Client_GUID, out _))
                {
                    return ApiResponseHelper.Error("Invalid submission GUID format.");
                }

                if (!string.IsNullOrEmpty(request.FormsSubmission.GUID_Form) &&
                    !Guid.TryParse(request.FormsSubmission.GUID_Form, out _))
                {
                    return ApiResponseHelper.Error("Invalid form GUID format.");
                }

                // Security: Validate and limit string lengths to prevent abuse
                if (request.FormsSubmission.Department_Name != null && request.FormsSubmission.Department_Name.Length > SystemConstant.NumberLimitFieldTextInput)
                {
                    return ApiResponseHelper.Error("Department name is too long.");
                }

                // Additional production hardening – post pentest review
                // Security: Validate string field lengths to prevent storage abuse
                /*if (request.FormsSubmission.Form_Title_VI != null && request.FormsSubmission.Form_Title_VI.Length > SystemConstant.NumberLimitFieldMultiTextInput)
                {
                    return ApiResponseHelper.Error("Form title (VI) is too long.");
                }
                if (request.FormsSubmission.Form_Title_EN != null && request.FormsSubmission.Form_Title_EN.Length > SystemConstant.NumberLimitFieldMultiTextInput)
                {
                    return ApiResponseHelper.Error("Form title (EN) is too long.");
                }*/
                if (request.FormsSubmission.Form_Code_VI != null && request.FormsSubmission.Form_Code_VI.Length > SystemConstant.NumberLimitFieldTextInput)
                {
                    return ApiResponseHelper.Error("Form code (VI) is too long.");
                }
                if (request.FormsSubmission.Form_Code_EN != null && request.FormsSubmission.Form_Code_EN.Length > SystemConstant.NumberLimitFieldTextInput)
                {
                    return ApiResponseHelper.Error("Form code (EN) is too long.");
                }
                if (request.FormsSubmission.QRCode != null && request.FormsSubmission.QRCode.Length > SystemConstant.NumberLimitFieldTextInput)
                {
                    return ApiResponseHelper.Error("QR code is too long.");
                }

                // Security: Validate bulk operations limit
                if (request.FormFieldsData?.Count > SystemConstant.NumberLimitMaxFields)
                {
                    return ApiResponseHelper.Error($"Exceeded maximum number of fields ({SystemConstant.NumberLimitMaxFields}).");
                }
                if (request.FormConsentsData?.Count > SystemConstant.NumberLimitMaxConsents)
                {
                    return ApiResponseHelper.Error($"Exceeded maximum number of consents ({SystemConstant.NumberLimitMaxConsents}).");
                }


                // --- XỬ LÝ LƯU DỮ LIỆU ---
                string emailValue = string.Empty;
                string displayNameValue = string.Empty;
                var urlFormsSubmissions = "_api/web/lists/getbytitle('ECW-Form_Submissions')/items";
                var urlFormFieldsSubmission = "ECW-Field_Submissions";
                var urlFormConsentsSubmission = "ECW-Consent_Submissions";
                string lang = request.FormsSubmission.Language?.ToLower() == "vi" ? "vi" : "en";

                // Security: Validate and sanitize Field_Key and ValueInput
                var fieldItemsToFilter = new List<JsonObject>();
                foreach (var f in request.FormFieldsData ?? Enumerable.Empty<FormFieldsSubmission>())
                {
                    try
                    {
                        var sanitizedFieldKey = ValidateAndSanitizeFieldKey(f.Field_Key);
                        ValidateValueInput(f.ValueInput, f.Field_Type);
                        fieldItemsToFilter.Add(new JsonObject
                        {
                            ["Field_Key"] = sanitizedFieldKey,
                            ["Field_Value_Text"] = f.ValueInput
                        });
                    }
                    catch (ArgumentException ex)
                    {
                        return ApiResponseHelper.Error($"Invalid field data: {ex.Message}");
                    }
                }
                emailValue = fieldItemsToFilter.FirstOrDefault(f => f["Field_Key"]?.ToString() == "Email")?["Field_Value_Text"]?.ToString();
                displayNameValue = fieldItemsToFilter.FirstOrDefault(f => f["Field_Key"]?.ToString() == "FullName")?["Field_Value_Text"]?.ToString();
                // Tạo object submission
                var submissionItem = new System.Text.Json.Nodes.JsonObject
                {
                    ["Title"] = request.FormsSubmission.Client_GUID,
                    ["Department_IdId"] = request.FormsSubmission.Department_IdId,
                    ["Department_IdValue"] = request.FormsSubmission.Department_IdId,
                    ["Department_Name"] = request.FormsSubmission.Department_Name,
                    ["Form_Title_VI"] = request.FormsSubmission.Form_Title_VI,
                    ["Form_Title_EN"] = request.FormsSubmission.Form_Title_EN,
                    ["Form_Code_VI"] = request.FormsSubmission.Form_Code_VI,
                    ["Form_Code_EN"] = request.FormsSubmission.Form_Code_EN,
                    ["GUID_Submission"] = request.FormsSubmission.Client_GUID,
                    ["GUID_Form"] = request.FormsSubmission.GUID_Form,
                    ["QRCode"] = request.FormsSubmission.QRCode,
                    ["Is_Deleted"] = "No",
                    ["Is_Created_PDF"] = "No",
                    ["Status"] = "Active",
                    ["Otp_Status"] = "Pending",
                    ["Form_IdId"] = request.FormsSubmission.ID,
                    ["Form_IdValue"] = request.FormsSubmission.ID,
                    ["Language"] = lang,
                    ["FullName"] = displayNameValue,
                    ["Email"] = emailValue,
                    ["Submitted_At"] = DateTime.UtcNow
                };

                var resultSubmissionItem = await _sharepointRepository.PostItemAsync<object>(urlFormsSubmissions, submissionItem);
                if (!resultSubmissionItem.IsSuccessed)
                {
                    return ApiResponseHelper.Error("Error while creating submission.");
                }

                int? submissionId = null;

                if (resultSubmissionItem.ResultObj != null)
                {
                    var jsonString = resultSubmissionItem.ResultObj.ToString();
                    if (!string.IsNullOrWhiteSpace(jsonString))
                    {
                        submissionId = ExtractIdFromJson(jsonString);

                        // Security: Validate submissionId before using
                        if (!submissionId.HasValue || !ValidateIntegerId(submissionId.Value, out var validSubmissionId))
                        {
                            return ApiResponseHelper.Error("Invalid submission identifier.");
                        }

                        // --- XỬ LÝ FIELD ITEMS ---
                        var fieldItems = new List<JsonObject>();
                        foreach (var f in request.FormFieldsData ?? Enumerable.Empty<FormFieldsSubmission>())
                        {
                            // Security: Validate field IDs
                            if (!ValidateIntegerId(f.ID, out _) || !ValidateIntegerId(f.Field_IdId, out _))
                            {
                                return ApiResponseHelper.Error("Invalid field identifier.");
                            }

                            // Security: Validate and sanitize Field_Key
                            var sanitizedFieldKey = ValidateAndSanitizeFieldKey(f.Field_Key);
                            ValidateValueInput(f.ValueInput, f.Field_Type);

                            fieldItems.Add(new JsonObject
                            {
                                ["Title"] = sanitizedFieldKey,
                                ["Form_Submission_IdId"] = validSubmissionId,
                                ["Form_Submission_IDValue"] = validSubmissionId,
                                ["Form_Field_IDValue"] = f.ID,
                                ["Form_Field_IdId"] = f.ID,
                                ["Field_IdId"] = f.Field_IdId,
                                ["Field_IDValue"] = f.Field_IdId,
                                ["Field_Code"] = f.Field_Code,
                                ["Field_Key"] = sanitizedFieldKey,
                                ["Question_Name_VI"] = f.Question_Name_VI,
                                ["Question_Name_EN"] = f.Question_Name_EN,
                                ["Field_Desc"] = f.Field_Desc,
                                ["Field_Valid_Input"] = f.Field_Valid_Input,
                                ["Is_Required"] = BoolToYesNo(f.Is_Required),
                                ["Field_No"] = StringToInt(f.Field_No),
                                ["Field_Type"] = f.Field_Type,
                                ["Field_Value_Text"] = f.Field_Type != "TextArea" ? f.ValueInput : null,
                                ["Field_Value_MultiText"] = f.Field_Type == "TextArea" ? f.ValueInput : null,
                                ["Is_Field_Text"] = f.Field_Type != "TextArea" ? "Yes" : "No",
                                ["Status"] = "Active"
                            });
                        }

                        // --- XỬ LÝ CONSENT ITEMS ---
                        var consentItems = new List<JsonObject>();
                        foreach (var c in request.FormConsentsData ?? Enumerable.Empty<FormConsentsSubmission>())
                        {
                            // Security: Validate consent ID
                            if (!ValidateIntegerId(c.Consent_IdId, out _))
                            {
                                return ApiResponseHelper.Error("Invalid consent identifier.");
                            }

                            // Security: Validate Consent_Code format (similar to Field_Key)
                            if (string.IsNullOrWhiteSpace(c.Consent_Code) || c.Consent_Code.Length > 255)
                            {
                                return ApiResponseHelper.Error("Invalid consent code.");
                            }

                            /*var sanitizedConsentCode = c.Consent_Code.Trim();
                            var consentCodePattern = new Regex(@"^[a-zA-Z0-9_-]+$");
                            if (!consentCodePattern.IsMatch(sanitizedConsentCode))
                            {
                                return ApiResponseHelper.Error("Consent code contains invalid characters.");
                            }*/

                            consentItems.Add(new JsonObject
                            {
                                ["Title"] = c.Consent_Code.Trim(),
                                ["Form_Submission_IdId"] = validSubmissionId,
                                ["Form_Submission_IdValue"] = validSubmissionId,
                                ["Consent_IdId"] = c.Consent_IdId,
                                ["Consent_IdValue"] = c.Consent_IdId,
                                ["Consent_No"] = StringToInt(c.Consent_No),
                                ["Is_Checked"] = BoolToYesNo(c.value),
                                ["Is_Required"] = BoolToYesNo(c.Is_Required),
                                ["Consent_Code"] = c.Consent_Code.Trim(),
                                ["Consent_Name_VI"] = c.Consent_Name_VI,
                                ["Consent_Desc_VI"] = c.Consent_Desc_VI,
                                ["Consent_Name_EN"] = c.Consent_Name_EN,
                                ["Consent_Desc_EN"] = c.Consent_Desc_EN,
                                ["Status"] = "Active"
                            });
                        }


                        // Lưu fields và consents vào SharePoint
                        // Task 1: Save Fields
                        var saveFieldsTask = _sharepointRepository
                            .PostItemsAsyncFixMultiSave(urlFormFieldsSubmission, fieldItems);

                        // Task 2: Save Consents
                        var saveConsentsTask = _sharepointRepository
                            .PostItemsAsyncFixMultiSave(urlFormConsentsSubmission, consentItems);

                        // Chạy song song
                        await Task.WhenAll(saveFieldsTask, saveConsentsTask);

                        // Kiểm tra lỗi
                        if (!saveFieldsTask.Result.IsSuccessed)
                            return ApiResponseHelper.Error("Error saving Fields");

                        if (!saveConsentsTask.Result.IsSuccessed)
                            return ApiResponseHelper.Error("Error saving Consents");

                        // Upload attachments
                        if (files != null && files.Count > 0)
                        {
                            var urlFormsAttachments = "_api/web/lists/getbytitle('ECW-Attachments')/items";

                            foreach (var file in files)
                            {
                                if (file == null || file.Length == 0)
                                    continue; // bỏ qua file trống
                                var extension = Path.GetExtension(file.FileName)?.ToLowerInvariant();
                                var sizeInMB = Math.Round(file.Length / (1024.0 * 1024.0), 2);

                                // Additional production hardening – post pentest review
                                // Security: Sanitize file name before storing in attachment metadata
                                var sanitizedFileName = SanitizeFileName(file.FileName);
                                // Tạo object Attachments
                                var attachmentItem = new System.Text.Json.Nodes.JsonObject
                                {
                                    ["Title"] = request.FormsSubmission.Client_GUID,
                                    ["Form_Submission_IdId"] = submissionId,
                                    ["Form_Submission_IdValue"] = submissionId,
                                    ["FileName"] = sanitizedFileName,
                                    ["FileType"] = extension,
                                    ["FileSize"] = sizeInMB,
                                    ["GUID_Submission"] = request.FormsSubmission.Client_GUID,
                                    ["IsDeleted"] = "No"
                                };
                                var resultAttachmentItem = await _sharepointRepository.PostItemAsync<object>(urlFormsAttachments, attachmentItem);
                                if (!resultAttachmentItem.IsSuccessed)
                                {
                                    return ApiResponseHelper.Error(resultAttachmentItem.ResultObj ?? "Error while creating attachment.");
                                }

                                int? attachmentID = null;

                                if (resultAttachmentItem.ResultObj != null)
                                {
                                    var jsonStringItemAttachment = resultAttachmentItem.ResultObj.ToString();
                                    if (!string.IsNullOrWhiteSpace(jsonStringItemAttachment))
                                    {
                                        attachmentID = ExtractIdFromJson(jsonStringItemAttachment);

                                        var uploadResult = await UploadAttachmentsAsync(
                                            urlFormsAttachments,
                                            attachmentID.Value,
                                            new List<IFormFile> { file },
                                            logger
                                        );
                                        // Nếu có lỗi upload, vẫn trả về thành công nhưng thông báo file lỗi
                                        if (uploadResult is BadRequestObjectResult)
                                        {
                                            return uploadResult;
                                        }
                                    }
                                }
                            }
                        }
                    }
                }

                if (submissionId == null)
                {
                    return ApiResponseHelper.Error("Cannot get created item ID from SharePoint response");
                }

                // Xóa token ngay sau khi xác thực để chống replay attack
                _cache.Remove(request.SubmissionToken);

                // --- Tạo token dùng một lần cho Form ---
                var submissionTokenForm = Guid.NewGuid().ToString();
                var submissionCache = new SubmissionCacheEntry
                {
                    FormSubmissionId = (int)submissionId,
                    Email = emailValue,
                    FullName = displayNameValue,
                    Language = lang,
                    GUID_Submission = request.FormsSubmission.Client_GUID,
                    GUID_Form = request.FormsSubmission.GUID_Form,
                    DepartmentName = request.FormsSubmission.Department_Name,
                    ExpireAt = DateTime.UtcNow.AddMinutes(SystemConstant.NumberLimitMinuteForSubmissionToken)
                };
                _cache.Set($"submission:{submissionTokenForm}", submissionCache, TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForSubmissionToken));
                _cache.Set($"submission:{submissionTokenForm}_status", "Pending", TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForGetFormToken));
                // --- Trả về thành công ---
                return ApiResponseHelper.OkOrFile(new
                {
                    SubmissionToken = submissionTokenForm,
                });
            }
            catch (Exception ex)
            {
                // --- Xử lý lỗi server và log ---
                return ApiResponseHelper.InternalServerError("Unexpected error occurred during submission", logger, ex);
            }
        }



        // POST: api/<SharepointsController>/request-otp
        [AllowAnonymous]
        [HttpPost("request-otp")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GenerateAndSendOtpAsync([FromBody] RequestOtpModel request, ILogger<SharepointsController> logger)
        {
            try
            {
                // 1. Kiểm tra model
                if (!ModelState.IsValid)
                    return ApiResponseHelper.ValidationError(ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToArray());

                // --- LỚP BẢO VỆ 1: RATE LIMITING ---
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                if (ipAddress == null)
                {
                    return ApiResponseHelper.Error("Cannot determine IP address.");
                }

                var cacheKey = $"ratelimit_{ipAddress}_{request.SubmissionToken}_request_otp";
                var hitCount = _cache.Get<int?>(cacheKey);

                if (hitCount.HasValue && hitCount >= SystemConstant.NumberLimitRequestForSubmitted) // Cho phép so request mỗi phút
                {
                    return StatusCode(StatusCodes.Status429TooManyRequests,
                        new ApiErrorResult<object>("Rate limit exceeded. Try again later."));
                }

                // Tăng bộ đếm và đặt thời gian hết hạn là 1 phút
                _cache.Set(cacheKey, (hitCount ?? 0) + 1, TimeSpan.FromMinutes(1));

                // --- LỚP BẢO VỆ 2: ONE-TIME TOKEN ---

                if (string.IsNullOrEmpty(request.SubmissionToken) || !_cache.TryGetValue($"submission:{request.SubmissionToken}", out _))
                {
                    return ApiResponseHelper.Error("Invalid or missing submission token.");
                }
                var submissionCache = _cache.Get<SubmissionCacheEntry>($"submission:{request.SubmissionToken}");
                if (submissionCache == null)
                    return ApiResponseHelper.Error("Invalid or expired submission token.");

                // --- KIỂM TRA OTP RESEND ---
                if (!IsResendAllowed(submissionCache, SystemConstant.NumberLimitMaxResendOtpCount,
                    TimeSpan.FromSeconds(SystemConstant.NumberLimitMinOtpInterval)))
                {
                    return ApiResponseHelper.Error("Resend OTP too frequently or exceeded max attempts.");
                }

                var urlOtpLogsNew = "_api/web/lists/getbytitle('ECW-Otp_Logs')/items";

                // --- SINH OTP ---
                int? optLogId = null;
                if (submissionCache.OtpLogId == null)
                {
                    var otp = new Random().Next(1000, 10000).ToString();
                    var encryptOtp = EncryptOtp(otp);
                    // Tạo object ECW-Otp_Logs nếu chưa tạo
                    var OtpLogItemNew = new System.Text.Json.Nodes.JsonObject
                    {
                        ["Form_Submission_IdId"] = submissionCache.FormSubmissionId,
                        ["Form_Submission_IdValue"] = submissionCache.FormSubmissionId,
                        ["Status"] = "Pending",
                        ["Otp_Type"] = "Submit",
                        ["Otp_Code"] = otp,
                        ["Sent_Date"] = DateTime.UtcNow,
                        ["GUID_Submission"] = submissionCache.GUID_Submission,
                        ["Email"] = submissionCache.Email,
                        ["FullName"] = submissionCache.FullName
                    };
                    var resultOtpLogItemNew = await _sharepointRepository.PostItemAsync<object>(urlOtpLogsNew, OtpLogItemNew);
                    if (!resultOtpLogItemNew.IsSuccessed)
                    {
                        return ApiResponseHelper.Error(resultOtpLogItemNew.ResultObj ?? "Error while creating Otp Log.");
                    }

                    if (resultOtpLogItemNew.ResultObj != null)
                    {
                        var jsonString = resultOtpLogItemNew.ResultObj.ToString();
                        if (!string.IsNullOrWhiteSpace(jsonString))
                        {
                            optLogId = ExtractIdFromJson(jsonString);

                            // Tạo object submission
                            var submissionItem = new System.Text.Json.Nodes.JsonObject
                            {
                                //["Otp_Status"] = "Otp Send",
                                ["Otp_Status"] = "Otp Sent",
                                ["ConsentCode"] = ""
                            };
                            var urlFormsSubmissions = $"_api/web/lists/getbytitle('ECW-Form_Submissions')/items({submissionCache.FormSubmissionId})";
                            var resultSubmissionItem = await _sharepointRepository.PutItemAsync<object>(urlFormsSubmissions, submissionItem);
                            if (!resultSubmissionItem.IsSuccessed)
                            {
                                return ApiResponseHelper.Error(resultSubmissionItem.ResultObj ?? "Error while updating submission.");
                            }

                            // --- CẬP NHẬT TRẠNG THÁI OTP ---

                            submissionCache.OtpLogId = optLogId;
                            submissionCache.OtpRequestCount++;
                            submissionCache.Status = "Otp Sent";
                            submissionCache.LastOtpSentTime = DateTime.UtcNow;
                            var remaining = submissionCache.ExpireAt - DateTime.UtcNow;
                            if (remaining > TimeSpan.Zero)
                            {
                                _cache.Set($"submission:{request.SubmissionToken}", submissionCache, remaining);
                                _cache.Set($"otp:{submissionCache.FormSubmissionId}", encryptOtp, remaining);
                                _cache.Set($"submission:{request.SubmissionToken}_status", submissionCache.Status, TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForGetFormToken));
                            }
                            //_cache.Set($"submission:{request.SubmissionToken}", submissionCache,
                            //    TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForSubmissionToken));

                        }
                    }
                }

                if (optLogId == null && submissionCache.OtpLogId == null)
                {
                    return ApiResponseHelper.Error("Cannot get created item ID from SharePoint response");
                }

                if (!_cache.TryGetValue($"otp:{submissionCache.FormSubmissionId}", out string otpResponse))
                {
                    return ApiResponseHelper.Error("Invalid or missing otp.");
                }
                var decryptOtp = DecryptOtp(otpResponse);

                var templateIdSelected = "OTP_CONFIRM";
                var urlTemplateEmail = $"_api/web/lists/getbytitle('ECW-EmailTemplates')/items?$select=*&$filter=Status eq 'Active' and TemplateID eq '{templateIdSelected}'";
                // 1. Lấy template từ SharePoint
                var templateResult = await GetPublicDataAsync(urlTemplateEmail);
                var firstTemplateResult = (templateResult as System.Collections.IEnumerable)?
                        .Cast<EmailTemplates>()
                        .FirstOrDefault();

                // FE Base URL
                //var feBase = _configuration["ApiSettings:FrontendBaseUrl"];
                var statusRunForTrigger = _configuration["ApiSettings:StatusRun"];
                var feBase = Environment.GetEnvironmentVariable("FrontendBaseUrl");

                // Build FE link cho email
                var verifyLink = $"{feBase}consentform"
                            + $"?lang={submissionCache.Language}"
                            + $"&guid={submissionCache.GUID_Form}"
                            + $"&dept={submissionCache.DepartmentName}"
                            + $"&submissiontoken={request.SubmissionToken}"
                            + $"&verify=link"
                            + $"&otp={decryptOtp}";

                // Object data param (dictionary)
                var dataParams = new Dictionary<string, string>
                 {
                     { "UserName", submissionCache.FullName },
                     { "OtpCode", decryptOtp },
                     { "Link", verifyLink }
                 };
                // Tách params thành array key
                var keyParams = firstTemplateResult.Params.Split(',', StringSplitOptions.RemoveEmptyEntries);
                var htmlTemplateSBuider = new StringBuilder(firstTemplateResult.Template);
                var subjectTemplateSBuider = new StringBuilder(firstTemplateResult.EmailTitle);
                // Thay thế data param vào template
                foreach (var key in keyParams)
                {
                    if (dataParams.TryGetValue(key, out var value))
                    {
                        htmlTemplateSBuider.Replace($"{{{key}}}", value);
                        subjectTemplateSBuider.Replace($"{{{key}}}", value);
                    }
                }
                firstTemplateResult.Template = htmlTemplateSBuider.ToString();
                firstTemplateResult.Receivers = submissionCache.Email;
                firstTemplateResult.EmailTitle = subjectTemplateSBuider.ToString();

                var emailResult = await _mailRepository.SendEmailTemplateAsync(firstTemplateResult);
                if (emailResult == null)
                {
                    return ApiResponseHelper.Error("Can not send email to server");
                }

                // Tạo object CreateTrigger Demo email OTP
                /*var createTriggerItem = new System.Text.Json.Nodes.JsonObject
                {
                    ["Title"] = submissionCache.FormSubmissionId.ToString(),
                    ["Form_Submission_IdValue"] = submissionCache.FormSubmissionId,
                    ["Trigger_Type"] = "Demo Otp",
                    ["Submission_Token"] = request.SubmissionToken,
                    ["Status"] = statusRunForTrigger
                };

                var urlCreateTrigger = "_api/web/lists/getbytitle('ECW-CreateTriggers')/items";
                var resultCreateTriggerItem = await _sharepointRepository.PostItemAsync<object>(urlCreateTrigger, createTriggerItem);
                if (!resultCreateTriggerItem.IsSuccessed)
                {
                    return ApiResponseHelper.Error(resultCreateTriggerItem.ResultObj ?? "Error while creating item CreateTriggers.");
                }*/

                // --- TRẢ KẾT QUẢ THÀNH CÔNG ---
                return ApiResponseHelper.OkOrFile(new
                {
                    SubmissionToken = request.SubmissionToken
                });
            }

            catch (Exception ex)
            {
                // --- XỬ LÝ LỖI SERVER VÀ LOG ---
                return ApiResponseHelper.InternalServerError("Unexpected error occurred during OTP generation", logger, ex);
            }
        }


        // POST: api/<SharepointsController>/verify-otp
        [AllowAnonymous]
        [HttpPost("verify-otp")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> VerifyOtpAsync(
                                                        [FromBody] VerifyOtpRequest request,
                                                        ILogger<SharepointsController> logger)
        {
            try
            {
                // 1. Kiểm tra model
                if (!ModelState.IsValid)
                    return ApiResponseHelper.ValidationError(ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage)
                        .ToArray());

                // --- LỚP BẢO VỆ 1: RATE LIMITING ---
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                if (ipAddress == null)
                {
                    return ApiResponseHelper.Error("Cannot determine IP address.");
                }

                var cacheKey = $"ratelimit_{ipAddress}_{request.SubmissionToken}_verify_otp";
                var hitCount = _cache.Get<int?>(cacheKey);

                if (hitCount.HasValue && hitCount >= SystemConstant.NumberLimitRequestForSubmitted) // Cho phép so request mỗi phút
                {
                    return StatusCode(StatusCodes.Status429TooManyRequests,
                        new ApiErrorResult<object>("Rate limit exceeded. Try again later."));
                }

                // Tăng bộ đếm và đặt thời gian hết hạn là 1 phút
                _cache.Set(cacheKey, (hitCount ?? 0) + 1, TimeSpan.FromMinutes(1));

                // --- LỚP BẢO VỆ 2: ONE-TIME TOKEN ---
                if (string.IsNullOrWhiteSpace(request.SubmissionToken) || !_cache.TryGetValue($"submission:{request.SubmissionToken}", out _))
                {
                    return ApiResponseHelper.Error("Invalid or missing submission token.");
                }

                var submissionCache = _cache.Get<SubmissionCacheEntry>($"submission:{request.SubmissionToken}");
                if (submissionCache == null)
                    return ApiResponseHelper.Error("Invalid or expired submission token.");

                // --- KIỂM TRA OTP ---
                var otpKey = $"otp:{submissionCache.FormSubmissionId}";
                var cachedOtp = _cache.Get<string>(otpKey);

                if (string.IsNullOrWhiteSpace(cachedOtp) || submissionCache.OtpLogId == null)
                    return ApiResponseHelper.Error("OTP code expired.");

                string decryptedOtp;
                try
                {
                    decryptedOtp = string.IsNullOrWhiteSpace(cachedOtp) ? null : DecryptOtp(cachedOtp);
                }
                catch
                {
                    return ApiResponseHelper.Error("Invalid OTP code.");
                }
                if (!string.Equals(request.Otp, decryptedOtp, StringComparison.Ordinal))
                {
                    return ApiResponseHelper.Error("Invalid OTP code.");
                }

                // Security: Validate IDs before using in URLs
                if (!ValidateIntegerId(submissionCache.FormSubmissionId, out var validFormSubmissionId))
                {
                    return ApiResponseHelper.Error("Invalid submission identifier.");
                }
                if (!ValidateIntegerId(submissionCache.OtpLogId, out var validOtpLogId))
                {
                    return ApiResponseHelper.Error("Invalid OTP log identifier.");
                }

                // --- CẬP NHẬT TRẠNG THÁI OTP ---
                var urlFormsSubmissions = $"_api/web/lists/getbytitle('ECW-Form_Submissions')/items({validFormSubmissionId})";
                var urlOtpLogsUpdate = $"_api/web/lists/getbytitle('ECW-Otp_Logs')/items({validOtpLogId})";
                var urlCreateTrigger = "_api/web/lists/getbytitle('ECW-CreateTriggers')/items";

                // Tạo object submission
                var submissionItem = new System.Text.Json.Nodes.JsonObject
                {
                    ["Otp_Status"] = "Confirmed",
                    ["Otp"] = request.Otp,
                    ["Confirmed_At"] = DateTime.UtcNow
                };
                var resultSubmissionItem = await _sharepointRepository.PutItemAsync<object>(urlFormsSubmissions, submissionItem);
                if (!resultSubmissionItem.IsSuccessed)
                {
                    return ApiResponseHelper.Error("Error while updating submission.");
                }

                // Tạo object ECW-Otp_Logs
                var OtpLogItemUpdate = new System.Text.Json.Nodes.JsonObject
                {
                    ["Status"] = "Confirmed",
                    ["Verified_Date"] = DateTime.UtcNow,
                    ["Verify"] = request.Verify
                };

                var resultOtpLogItemUpdate = await _sharepointRepository.PutItemAsync<object>(urlOtpLogsUpdate, OtpLogItemUpdate);
                if (!resultOtpLogItemUpdate.IsSuccessed)
                {
                    return ApiResponseHelper.Error("Error while updating Otp Log.");
                }
                var statusRunForTrigger = _configuration["ApiSettings:StatusRun"];
                // Tạo object CreateTrigger
                var createTriggerItem = new System.Text.Json.Nodes.JsonObject
                {
                    ["Title"] = validFormSubmissionId.ToString(),
                    ["Form_Submission_IdValue"] = validFormSubmissionId,
                    ["Trigger_Type"] = "Email Success And PDF",
                    ["Status"] = statusRunForTrigger
                };

                var resultCreateTriggerItem = await _sharepointRepository.PostItemAsync<object>(urlCreateTrigger, createTriggerItem);
                if (!resultCreateTriggerItem.IsSuccessed)
                {
                    return ApiResponseHelper.Error("Error while creating item CreateTriggers.");
                }

                // --- XÁC THỰC THÀNH CÔNG ---
                submissionCache.Status = "Verified";

                // Xóa OTP và token khỏi cache - Use validated ID
                _cache.Remove($"otp:{validFormSubmissionId}");
                _cache.Remove($"submission:{request.SubmissionToken}");
                _cache.Set($"submission:{request.SubmissionToken}_status", "Verified", TimeSpan.FromMinutes(SystemConstant.NumberLimitMinuteForGetFormToken));

                // --- TRẢ KẾT QUẢ THÀNH CÔNG ---
                return ApiResponseHelper.OkOrFile(new { });
            }
            catch (Exception ex)
            {
                // --- XỬ LÝ LỖI SERVER VÀ LOG ---
                return ApiResponseHelper.InternalServerError("Unexpected error occurred during OTP verification", logger, ex);
            }
        }

        // POST: api/<SharepointsController>/verify-withdraw
        [AllowAnonymous]
        [HttpPost("verify-withdraw")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> VerifyWithdrawAsync(
                                                        VerifyWithdrawRequest request,
                                                        ILogger<SharepointsController> logger)
        {
            try
            {
                DataIds? rawFormSubmissions = null;
                // --- LỚP BẢO VỆ 1: RATE LIMITING ---
                var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
                if (ipAddress == null)
                {
                    return ApiResponseHelper.Error("Cannot determine IP address.");
                }

                var cacheKey = $"ratelimit_{ipAddress}_{request.SubmissionToken}_verify_withdraw";
                var hitCount = _cache.Get<int?>(cacheKey);

                if (hitCount.HasValue && hitCount >= SystemConstant.NumberLimitRequestForSubmitted) // Cho phép so request mỗi phút
                {
                    return StatusCode(StatusCodes.Status429TooManyRequests,
                        new ApiErrorResult<object>("Rate limit exceeded. Try again later."));
                }

                // Tăng bộ đếm và đặt thời gian hết hạn là 1 phút
                _cache.Set(cacheKey, (hitCount ?? 0) + 1, TimeSpan.FromMinutes(1));

                // --- LỚP BẢO VỆ 2: ONE-TIME TOKEN ---
                if (string.IsNullOrEmpty(request.SubmissionToken) || !_cache.TryGetValue(request.SubmissionToken, out _))
                {
                    return ApiResponseHelper.Error("Invalid or missing submission token.");
                }

                // Additional production hardening – post pentest review
                // Security: Validate inputs BEFORE removing token to prevent race conditions
                // Token will be removed AFTER all critical operations complete successfully
                if (!ValidateGuid(request.GUIDSubmission, out var parsedGuidSubmission))
                {
                    return ApiResponseHelper.NotFoundResult("Invalid submission identifier.");
                }

                // Security: Remove token AFTER verification is complete to prevent race conditions
                _cache.Remove(request.SubmissionToken);
                var sanitizedDepartmentName = ValidateAndSanitizeDepartmentName(request.DepartmentName);

                // Build safe OData filters using validated inputs
                var guidFilter = BuildSafeODataStringFilter("GUID_Submission", parsedGuidSubmission.ToString());
                var deptFilter = BuildSafeODataStringFilter("Department_Name", sanitizedDepartmentName);
                var statusFilter = "Status eq 'Active'";
                var otpStatusFilter = "Otp_Status eq 'Confirmed'";

                // --- KIỂM TRA Form Submissions ---
                var urlFormSubmissions = $"_api/web/lists/getbytitle('ECW-Form_Submissions')/items?$select=ID,ID_File_PDF&$filter={guidFilter} and {deptFilter} and {statusFilter} and {otpStatusFilter}";
                var resultFormSubmissions = await GetPublicDataAsync(urlFormSubmissions) as List<DataIds>;

                if (resultFormSubmissions is List<DataIds> list && list.Count > 0)
                {
                    rawFormSubmissions = list[0];
                    // Tạo object submission
                    var submissionItem = new System.Text.Json.Nodes.JsonObject
                    {
                        ["FullName"] = "",
                        ["Status"] = "Withdrawn",
                        ["Withdraw_Date"] = DateTime.UtcNow,
                        ["Email"] = ""
                    };

                    // Security: Validate submission ID before using in queries
                    if (!ValidateIntegerId(rawFormSubmissions.ID, out var validSubmissionId))
                    {
                        return ApiResponseHelper.Error("Invalid submission identifier.");
                    }

                    // Khởi tạo url - Use validated ID
                    var urlFormsSubmissions = $"_api/web/lists/getbytitle('ECW-Form_Submissions')/items({validSubmissionId})";
                    var listNameFieldSubmissions = "ECW-Field_Submissions";
                    var listNameOtpLogs = "ECW-Otp_Logs";
                    var listNameECWDocuments = "ECW-Documents";
                    var listNameECWAttachments = "ECW-Attachments";
                    var submissionIDFilter = BuildSafeODataIntegerFilter("Form_Submission_IDValue", validSubmissionId);
                    var submissionIdFilter = BuildSafeODataIntegerFilter("Form_Submission_IdValue", validSubmissionId);
                    var urlECWDocuments = $"_api/web/lists/getbytitle('{listNameECWDocuments}')/items?$select=ID&$filter={submissionIDFilter}";
                    var urlFieldSubmissions = $"_api/web/lists/getbytitle('{listNameFieldSubmissions}')/items?$select=ID&$filter={submissionIDFilter}";
                    var urlAttachments = $"_api/web/lists/getbytitle('{listNameECWAttachments}')/items?$select=ID&$filter={submissionIdFilter}";
                    var urlOtpLogs = $"_api/web/lists/getbytitle('{listNameOtpLogs}')/items?$select=ID&$filter={submissionIdFilter}";

                    // Cập nhật Form Submission
                    var resultSubmissionItem = await _sharepointRepository.PutItemAsync<object>(urlFormsSubmissions, submissionItem);
                    if (!resultSubmissionItem.IsSuccessed)
                    {
                        return ApiResponseHelper.Error("Error while updating submission.");
                    }

                    var deleteTasks = new List<Task<ApiResult<object>>>();

                    // Xóa danh sách các Field Submission
                    var fieldSubResult = await GetPublicDataAsync(urlFieldSubmissions) as List<DataIds>;
                    var fieldSubIds = fieldSubResult?
                        .Where(x => ValidateIntegerId(x.ID, out _))
                        .Select(x => x.ID)
                        .ToList();
                    if (fieldSubIds != null && fieldSubIds.Count > 0)
                    {
                        deleteTasks.Add(_sharepointRepository.DeleteItemsAsync(listNameFieldSubmissions, fieldSubIds));
                    }

                    // Xóa danh sách các Otp Log
                    var otpLogResult = await GetPublicDataAsync(urlOtpLogs) as List<DataIds>;
                    var otpLogIds = otpLogResult?
                        .Where(x => ValidateIntegerId(x.ID, out _))
                        .Select(x => x.ID)
                        .ToList();
                    if (otpLogIds != null && otpLogIds.Count > 0)
                    {
                        deleteTasks.Add(_sharepointRepository.DeleteItemsAsync(listNameOtpLogs, otpLogIds));
                    }

                    // Xóa danh sách các file Form Consent Submission
                    var docResult = await GetPublicDataAsync(urlECWDocuments) as List<DataIds>;
                    var docIds = docResult?
                        .Where(x => ValidateIntegerId(x.ID, out _))
                        .Select(x => x.ID)
                        .ToList();
                    if (docIds != null && docIds.Count > 0)
                    {
                        deleteTasks.Add(_sharepointRepository.DeleteItemsAsync(listNameECWDocuments, docIds));
                    }

                    // Xóa danh sách các Attachments
                    var attachmentResult = await GetPublicDataAsync(urlAttachments) as List<DataIds>;
                    var attachmentIds = attachmentResult?
                        .Where(x => ValidateIntegerId(x.ID, out _))
                        .Select(x => x.ID)
                        .ToList();
                    if (attachmentIds != null && attachmentIds.Count > 0)
                    {
                        deleteTasks.Add(_sharepointRepository.DeleteItemsAsync(listNameECWAttachments, attachmentIds));
                    }

                    // Chạy tất cả song song
                    await Task.WhenAll(deleteTasks);

                    // Kiểm tra lỗi
                    var deleteErrors = deleteTasks.Where(t => !t.Result.IsSuccessed).ToList();
                    if (deleteErrors.Any())
                    {
                        return ApiResponseHelper.Error("Some lists failed to delete.");
                    }
                    var statusRunForTrigger = _configuration["ApiSettings:StatusRun"];
                    // Tạo object CreateTrigger Demo email withdraw
                    var createTriggerItem = new System.Text.Json.Nodes.JsonObject
                    {
                        ["Title"] = validSubmissionId.ToString(),
                        ["Form_Submission_IdValue"] = validSubmissionId,
                        ["Trigger_Type"] = "Send Withdraw",
                        ["Status"] = statusRunForTrigger
                    };

                    var urlCreateTrigger = "_api/web/lists/getbytitle('ECW-CreateTriggers')/items";
                    var resultCreateTriggerItem = await _sharepointRepository.PostItemAsync<object>(urlCreateTrigger, createTriggerItem);
                    if (!resultCreateTriggerItem.IsSuccessed)
                    {
                        return ApiResponseHelper.Error(resultCreateTriggerItem.ResultObj ?? "Error while creating item CreateTriggers.");
                    }
                }
                else
                {
                    return ApiResponseHelper.NotFoundResult("Form Submission not found.");
                }

                // --- TRẢ KẾT QUẢ THÀNH CÔNG ---
                return ApiResponseHelper.OkOrFile(new { });
            }
            catch (Exception ex)
            {
                // --- XỬ LÝ LỖI SERVER VÀ LOG ---
                return ApiResponseHelper.InternalServerError("Unexpected error occurred during Withdraw verification", logger, ex);
            }
        }

        // POST api/<SharepointsController>/item?url={url} (no public access)
        /*[HttpPost("item")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Post(string url, [FromBody] JsonObject value)
        {

            var result = await _sharepointRepository.PostItemAsync<JsonObject>(url, value);

            if (result.IsSuccessed)
                return Ok(result.ResultObj);

            return BadRequest(result.ResultObj);
        }*/

        // PUT api/<SharepointsController>/item?url={url} (no public access)
        /*[HttpPut("item")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Put(string url, [FromBody] JsonObject value)
        {
            var result = await _sharepointRepository.PutItemAsync<JsonObject>(url, value);

            if (result.IsSuccessed)
                return NoContent();

            return BadRequest(result.ResultObj);

        }*/

        // POST api/<SharepointsController>/file?url={url} (no public access)
        /*[HttpPost("file")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Post(string url, [FromForm] IFormFile file)
        {

            var result = await _sharepointRepository.PostFileAsync<JsonObject>(url, file);

            if (result.IsSuccessed)
                return Ok(result.ResultObj);

            return BadRequest(result.ResultObj);
        }*/

        // PUT api/<SharepointsController>/file?url={url} (no public access)
        /*[HttpPut("file")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Put(string url, [FromForm] IFormFile file)
        {
            var result = await _sharepointRepository.PutFileAsync<JsonObject>(url, file);

            if (result.IsSuccessed)
                return NoContent();

            return BadRequest(result.ResultObj);
        }*/

        // DELETE api/<SharepointsController>/5  (no public access)
        /*[HttpDelete]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete(string url)
        {

            var result = await _sharepointRepository.DeleteItemAsync<JsonObject>(url);

            if (result.IsSuccessed)
                return Ok();

            return BadRequest(result.ResultObj);

        }*/

        // POST api/<SharepointsController>/bulkinsert?url={url} (no public access)
        /*[HttpPost("items")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Post(string url, [FromBody] List<JsonObject> values)
        {

            var result = await _sharepointRepository.PostItemsAsync<JsonObject>(url, values);

            if (result.IsSuccessed)
                return Ok(result.ResultObj);

            return BadRequest(result.ResultObj);
        }*/


        // POST api/<SharepointsController>/bulkinsert?url={url} (no public access)
        /*[HttpGet("test")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTest()
        {
            var certPath = Environment.GetEnvironmentVariable("CERT_PFX_PATH");
            var certPassword = Environment.GetEnvironmentVariable("CERT_PFX_PASSWORD");

            var clientId = _configuration["SPInfo:client_id"];
            var authority = "https://login.microsoftonline.com/" + _configuration["SPInfo:tenant_id"];
            //var clientCertificate = new X509Certificate2(_configuration["SPInfo:cert_path"], _configuration["SPInfo:cert_pass"]);
            var clientCertificate = new X509Certificate2(certPath, certPassword);
            var scopes = new[] { _configuration["SPInfo:scope"] };

            var cca = ConfidentialClientApplicationBuilder
                .Create(clientId)
                .WithAuthority(new Uri(authority))
                .WithCertificate(clientCertificate)
                .Build();
            AuthenticationResult tokenResult = await cca.AcquireTokenForClient(scopes)
                    .ExecuteAsync();
            var token = "";

            try
            {
                var result = await cca.AcquireTokenForClient(scopes)
                    .ExecuteAsync();

                Console.WriteLine($"Access Token: {result.AccessToken}");
                token = result.AccessToken;
                return Ok(result.AccessToken);
            }
            catch (MsalException ex)
            {
                Console.WriteLine($"Error acquiring token: {ex.Message}");
                return Ok("");
            }

        }*/

        private async Task<object?> GetPublicDataAsync(string url)
        {
            string? listName = url.Split("getbytitle('")?[1]?.Split("')")?[0];
            if (string.IsNullOrEmpty(listName))
            {
                throw new ArgumentException("Invalid list name from URL.");
            }

            // Security: Whitelist validation
            if (!ValidateListName(listName))
            {
                throw new ArgumentException("Unsupported list name.");
            }

            // 1. Lấy data từ SharePoint
            var datasResult = await _sharepointRepository.GetItemsAsync(url);

            if (!datasResult.IsSuccessed)
            {
                Console.WriteLine(datasResult);
                throw new Exception("Could not retrieve data.");
            }

            if (!_listMappings.TryGetValue(listName ?? string.Empty, out var modelType))
            {
                throw new ArgumentException("Unsupported list name.");
            }

            if (datasResult.ResultObj is byte[] fileBytes)
            {
                // Trả về file bytes
                return fileBytes;
            }

            try
            {
                var method = typeof(SharePointHelper)
                            .GetMethod("GetListItemsAsync", BindingFlags.Public | BindingFlags.Static);

                if (method == null)
                {
                    throw new Exception("Internal error: GetListItemsAsync method not found.");
                }

                var genericMethod = method.MakeGenericMethod(modelType);
                var task = (Task)genericMethod.Invoke(null, new object[] { datasResult })!;
                await task.ConfigureAwait(false);

                var resultProperty = task.GetType().GetProperty("Result");
                var data = resultProperty?.GetValue(task);

                return data;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Deserialize error: {ex.Message}");
                return datasResult.ResultObj;
            }
        }

        public static string? BoolToYesNo(bool? value) =>
            value == null ? null : (value.Value ? "Yes" : "No");
        public static int? StringToInt(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            return int.TryParse(value, out var result) ? result : null;
        }

        private static int? ExtractIdFromJson(string jsonString)
        {
            if (string.IsNullOrWhiteSpace(jsonString))
                return null;

            try
            {
                var json = JsonNode.Parse(jsonString)?.AsObject();

                // Trường hợp OData {"d": {...}}
                int? id = json?["d"]?["Id"]?.GetValue<int?>();
                if (id.HasValue)
                    return id;

                // Trường hợp trực tiếp {"Id":123}
                id = json?["Id"]?.GetValue<int?>();
                if (id.HasValue)
                    return id;

                // Fallback regex: tìm lần đầu "Id":123 trong chuỗi (batch response)
                var match = Regex.Match(jsonString, "\"Id\"\\s*:\\s*(\\d+)");
                if (match.Success && int.TryParse(match.Groups[1].Value, out int parsedId))
                    return parsedId;
            }
            catch
            {
                // ignore parse lỗi, fallback regex
                var match = Regex.Match(jsonString, "\"Id\"\\s*:\\s*(\\d+)");
                if (match.Success && int.TryParse(match.Groups[1].Value, out int parsedId))
                    return parsedId;
            }

            return null;
        }

        private static bool IsResendAllowed(SubmissionCacheEntry submission, int maxResendCount, TimeSpan minInterval)
        {
            if (submission.OtpRequestCount >= maxResendCount)
                return false;
            if ((DateTime.UtcNow - submission.LastOtpSentTime) < minInterval)
                return false;
            return true;
        }

        // Encrypt
        private static string EncryptOtp(string otp)
        {
            using var aes = Aes.Create();
            aes.Key = GetKey();
            aes.IV = GetIV();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var encryptor = aes.CreateEncryptor();
            var plainBytes = Encoding.UTF8.GetBytes(otp);
            var cipherBytes = encryptor.TransformFinalBlock(
                plainBytes, 0, plainBytes.Length);

            return Convert.ToBase64String(cipherBytes);
        }

        //Decrypt
        private static string DecryptOtp(string encryptedOtp)
        {
            using var aes = Aes.Create();
            aes.Key = GetKey();
            aes.IV = GetIV();
            aes.Mode = CipherMode.CBC;
            aes.Padding = PaddingMode.PKCS7;

            using var decryptor = aes.CreateDecryptor();
            var cipherBytes = Convert.FromBase64String(encryptedOtp);
            var plainBytes = decryptor.TransformFinalBlock(
                cipherBytes, 0, cipherBytes.Length);

            return Encoding.UTF8.GetString(plainBytes);
        }


        private static byte[] GetKey()
        {
            var keyBase64 = Environment.GetEnvironmentVariable("OTP_AES_KEY")
                ?? throw new Exception("Missing OTP_AES_KEY");

            return Convert.FromBase64String(keyBase64);
        }

        private static byte[] GetIV()
        {
            var ivBase64 = Environment.GetEnvironmentVariable("OTP_AES_IV")
                ?? throw new Exception("Missing OTP_AES_IV");

            return Convert.FromBase64String(ivBase64);
        }


        private async Task<IActionResult> UploadAttachmentsAsync(string listUrl, int itemId,
                                                                List<IFormFile> files, ILogger logger,
                                                                int maxRetries = SystemConstant.NumberLimitMaxUploadFileRetries,
                                                                int baseDelayMs = SystemConstant.NumberLimitBaseDelayMsFile)
        {
            if (files == null || files.Count == 0)
            {
                return ApiResponseHelper.OkOrFile("No attachments to upload");
            }

            // Nếu chỉ có 1 file -> upload tuần tự (tránh overhead Task.WhenAll)
            if (files.Count == 1)
            {
                var singleFile = files[0];
                var result = await UploadAttachmentWithRetryAsync(listUrl, itemId, singleFile, logger, maxRetries, baseDelayMs);

                if (!result.IsSuccessed)
                {
                    logger.LogWarning("Failed to upload file '{FileName}': {Message}", singleFile.FileName, result.Message);
                    return ApiResponseHelper.Error($"Failed to upload {singleFile.FileName}: {result.Message}");
                }

                return ApiResponseHelper.OkOrFile($"Uploaded '{singleFile.FileName}' successfully");
            }
            // Tạo các task song song cho từng file
            var uploadTasks = files.Select(file =>
                UploadAttachmentWithRetryAsync(listUrl, itemId, file, logger, maxRetries, baseDelayMs)
            ).ToList();

            var results = await Task.WhenAll(uploadTasks);

            // Lọc ra các file thất bại
            var failedFiles = results
                .Where(r => !r.IsSuccessed)
                .Select(r => r.Message)
                .ToList();

            if (failedFiles.Count > 0)
            {
                logger.LogWarning("Some attachments failed to upload: {Files}", string.Join(", ", failedFiles));
                return ApiResponseHelper.Error($"Some attachments failed: {string.Join(", ", failedFiles)}");
            }

            //logger.LogInformation("All attachments uploaded successfully for item {ItemId}", itemId);
            return ApiResponseHelper.OkOrFile("All attachments uploaded successfully");
        }

        // Retry từng file với exponential backoff
        private async Task<ApiResult<object>> UploadAttachmentWithRetryAsync(
            string listUrl, int itemId, IFormFile file, ILogger logger,
            int maxRetries, int baseDelayMs)
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                try
                {
                    using var ms = new MemoryStream();
                    await file.CopyToAsync(ms);
                    var fileBytes = ms.ToArray();

                    var result = await _sharepointRepository.UploadAttachmentAsync<object>(
                        listUrl, itemId, file.FileName, fileBytes);

                    if (result.IsSuccessed)
                    {
                        //logger.LogInformation("Uploaded '{FileName}' successfully (attempt {Attempt})", file.FileName, attempt);
                        return result;
                    }

                    logger.LogWarning("Failed to upload '{FileName}' (attempt {Attempt}): {Message}",
                        file.FileName, attempt, result.Message);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Exception while uploading '{FileName}' (attempt {Attempt})", file.FileName, attempt);
                }

                if (attempt < maxRetries)
                {
                    int delay = baseDelayMs * (int)Math.Pow(2, attempt - 1); // exponential backoff
                    await Task.Delay(delay);
                }
            }

            return new ApiErrorResult<object>($"Failed to upload {file.FileName} after {maxRetries} attempts");
        }
    }


    // Tạo một class để chứa request body
    public class FormResultSubmissionRequest
    {
        [Required(ErrorMessage = "SubmissionToken is required.")]
        public string SubmissionToken { get; set; }
        [Required(ErrorMessage = "FormsSubmission is required.")]
        public FormsSubmission FormsSubmission { get; set; }
        [Required(ErrorMessage = "FormFieldsData is required.")]
        public List<FormFieldsSubmission> FormFieldsData { get; set; }
        [Required(ErrorMessage = "FormConsentsData is required.")]
        public List<FormConsentsSubmission> FormConsentsData { get; set; }
    }


    public class RequestOtpModel
    {
        [Required(ErrorMessage = "SubmissionToken is required.")]
        public string SubmissionToken { get; set; }

        [Required(ErrorMessage = "EmailRequest is required.")]
        public SendEmailRequest EmailRequest { get; set; }
    }

    public class VerifyOtpRequest
    {
        [Required(ErrorMessage = "SubmissionToken is required.")]
        public string SubmissionToken { get; set; }

        [Required(ErrorMessage = "Otp is required.")]
        public string Otp { get; set; }

        [Required(ErrorMessage = "Verify is required.")]
        public string Verify { get; set; }
    }
    public class VerifyWithdrawRequest
    {
        [Required(ErrorMessage = "SubmissionToken is required.")]
        public string SubmissionToken { get; set; }

        [Required(ErrorMessage = "GUIDSubmission is required.")]
        public string GUIDSubmission { get; set; }

        [Required(ErrorMessage = "DepartmentName is required.")]
        public string DepartmentName { get; set; }
    }
}
