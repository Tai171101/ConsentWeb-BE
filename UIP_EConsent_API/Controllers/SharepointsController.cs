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

// For more information on enabling Web API for empty projects, visit https://go.microsoft.com/fwlink/?LinkID=397860

namespace UIP_EConsent_API.Controllers
{
    [Route("api/v1/[controller]")]
    [ApiController]
    [Authorize]
    public class SharepointsController : ControllerBase
    {
        private readonly ISharepointRepository _sharepointRepository;
        private readonly IConfiguration _configuration;
        private readonly IMemoryCache _cache;

        private static readonly Dictionary<string, Type> _listMappings = new(StringComparer.OrdinalIgnoreCase)
        {
            ["ECW-Field_Infomations"] = typeof(FieldInfomations),
            ["ECW-Forms"] = typeof(Forms),
            ["ECW-Consents"] = typeof(Consents),
            ["ECW-Form_Consents"] = typeof(FormConsents),
            ["ECW-Form_Fields"] = typeof(FormFields),
        };

        public SharepointsController(ISharepointRepository sharepointRepository, IConfiguration configuration, IMemoryCache cache)
        {
            _sharepointRepository = sharepointRepository;
            _configuration = configuration;
            _cache = cache;

        }

        // GET: api/<SharepointsController>
        [HttpGet]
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
        }

        // GET: api/<SharepointsController>/form-consents
        [AllowAnonymous]
        [HttpGet("form-consents")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetFormConsents(string guid, string departmentName)
        {
            string submissionToken = string.Empty;
            var urlForms = $"_api/web/lists/getbytitle('ECW-Forms')/items?$select=*,Department_Id/Department_Name&$expand=Department_Id&$filter=GUID_Form eq '{guid}' and Status eq 'Active' and Department_Id/Department_Name eq '{departmentName}'";
            Forms? rawForm = null;
            List<FormFields>? rawFormFields = null;
            List<FormConsents>? rawFormConsents = null;
            List<FieldInfomations>? rawFieldInfomations = null;
            List<Consents>? rawConsents = null;

            // 1. Lấy data từ SharePoint
            try
            {
                var resultForm = await GetPublicDataAsync(urlForms) as List<Forms>;

                if (resultForm is List<Forms> list && list.Count > 0)
                {
                    rawForm = list[0];
                    // 2. Tạo token dùng một lần
                    submissionToken = Guid.NewGuid().ToString();

                    // 3. Lưu token vào cache, cho phép tồn tại trong 30 phút
                    _cache.Set(submissionToken, true, TimeSpan.FromMinutes(30));
                    var urlFormFields = $"_api/web/lists/getbytitle('ECW-Form_Fields')/items?$select=*&$filter=Form_Id eq {rawForm.ID} and Status eq 'Active'";
                    var urlFormConsents = $"_api/web/lists/getbytitle('ECW-Form_Consents')/items?$select=*&$filter=Form_Id eq {rawForm.ID} and Status eq 'Active'";
                    rawFormFields = await GetPublicDataAsync(urlFormFields) as List<FormFields>;
                    rawFormConsents = await GetPublicDataAsync(urlFormConsents) as List<FormConsents>;
                    rawFieldInfomations ??= new List<FieldInfomations>();
                    rawConsents ??= new List<Consents>();
                    if (rawFormFields != null)
                    {
                        foreach (var field in rawFormFields)
                        {
                            var urlFormInfomations = $"_api/web/lists/getbytitle('ECW-Field_Infomations')/items?$select=*&$filter=ID eq {field.Field_IdId} and Status eq 'Active'";
                            var fieldData = await GetPublicDataAsync(urlFormInfomations) as List<FieldInfomations>;
                            if (fieldData != null)
                            {
                                rawFieldInfomations.AddRange(fieldData);
                            }
                        }
                    }

                    if (rawFormConsents != null)
                    {
                        foreach (var consent in rawFormConsents)
                        {
                            var urlConsents = $"_api/web/lists/getbytitle('ECW-Consents')/items?$select=*&$filter=ID eq {consent.Consent_IdId} and Status eq 'Active'";
                            var consentData = await GetPublicDataAsync(urlConsents) as List<Consents>;
                            if (consentData != null)
                            {
                                rawConsents.AddRange(consentData);
                            }
                        }
                    }
                }
                else
                {
                    return NotFound("No forms found.");
                }
            }
            catch (ArgumentException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }

            // Bat dau merge FormConsents + Consents va FormFields + FieldInfomations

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
                        Consent_Desc_EN = c?.Consent_Desc_EN
                    }
                )
                .ToList();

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
                        Field_Valid_Input = fi?.Field_Valid_Input,
                        IsInputCheckEmail = fi?.IsInputCheckEmail ?? false,
                        FieldIs_Required = fi?.Is_Required ?? false
                    }
                )
                .ToList();

            // 4. Trả về data và token cho client
            return Ok(new
            {
                FormsResponse = rawForm,
                FormFieldsResponse = mergedFormFields,
                FormConsentsResponse = mergedFormConsents,
                SubmissionToken = submissionToken,
            });


        }

        // GET: api/<SharepointsController>/public
        [AllowAnonymous]
        [HttpGet("public")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPublic(string url)
        {
            string? listName = url.Split("getbytitle('")?[1]?.Split("')")?[0];

            if (string.IsNullOrEmpty(listName))
            {
                return NotFound();
            }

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
        }

        // GET: api/<SharepointsController>/public-model
        [AllowAnonymous]
        [HttpGet("public-model")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(byte[]), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> GetPublicModel(string url)
        {
            // _api/web/lists/getbytitle('ECW-Forms')/items?$select=*,Department_Id/Department_Name&$expand=Department_Id&$filter=Department_Id/Department_Name eq 'IT 2'
            // _api/web/lists/getbytitle('ECW-Form_Fields')/items

            try
            {
                // 1. Lấy data từ SharePoint
                var datasResult = await GetPublicDataAsync(url);
                // 2. Tạo token dùng một lần
                var submissionToken = Guid.NewGuid().ToString();

                // 3. Lưu token vào cache, cho phép tồn tại trong 30 phút
                _cache.Set(submissionToken, true, TimeSpan.FromMinutes(30));

                if (datasResult is byte[] fileBytes)
                {
                    return File(fileBytes, "application/octet-stream");
                }

                // 4. Trả về data và token cho client
                return Ok(new
                {
                    Data = datasResult,
                    SubmissionToken = submissionToken
                });
            }
            catch (ArgumentException ex)
            {
                return NotFound(ex.Message);
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }

        }

        // POST api/v1/Sharepoints/results
        [AllowAnonymous]
        [HttpPost("results")]
        public async Task<IActionResult> SubmitResults([FromBody] FormResultSubmissionRequest request)
        {
            // --- LỚP BẢO VỆ 1: RATE LIMITING ---
            var ipAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            if (ipAddress == null)
            {
                return BadRequest("Cannot determine IP address.");
            }

            var cacheKey = $"ratelimit_{ipAddress}";
            var hitCount = _cache.Get<int?>(cacheKey);

            if (hitCount.HasValue && hitCount >= SystemConstant.NumberLimitRequestForSubmitted) // Cho phép so request mỗi phút
            {
                return StatusCode(StatusCodes.Status429TooManyRequests, "Rate limit exceeded. Try again later.");
            }

            // Tăng bộ đếm và đặt thời gian hết hạn là 1 phút
            var newCount = (hitCount ?? 0) + 1;
            _cache.Set(cacheKey, newCount, TimeSpan.FromMinutes(1));


            // --- LỚP BẢO VỆ 2: ONE-TIME TOKEN ---
            if (string.IsNullOrEmpty(request.SubmissionToken) || !_cache.TryGetValue(request.SubmissionToken, out _))
            {
                return BadRequest("Invalid or missing submission token.");
            }

            // Xóa token ngay sau khi xác thực để chống replay attack
            _cache.Remove(request.SubmissionToken);


            // --- XỬ LÝ LƯU DỮ LIỆU ---
            // Nếu tất cả kiểm tra đều qua, tiến hành lưu kết quả
            var url = "_api/web/lists/getbytitle('HalitosisResults')/items";

            // Parse data từ object hoặc string
            JsonElement dataObj;
            if (request.Data is JsonElement element)
            {
                dataObj = element;
            }
            else
            {
                var json = System.Text.Json.JsonSerializer.Serialize(request.Data);
                dataObj = System.Text.Json.JsonSerializer.Deserialize<JsonElement>(json);
            }
            var answers = dataObj.GetProperty("answers");

            var model = new HalitosisResultModel
            {
                Lang = dataObj.TryGetProperty("lang", out var langElement) ? langElement.GetString() : null,
                TotalScore = dataObj.TryGetProperty("totalScore", out var score) ? score.GetInt32() : (int?)null,
                UserEmail = dataObj.TryGetProperty("email", out var email) ? email.GetString() : null,
                RiskLevel = null, // sẽ set sau
                SubmittedDate = DateTime.UtcNow,
                q1_Answer = answers.TryGetProperty("q1", out var q1) ? q1.GetString() : null,
                q2_Answer = answers.TryGetProperty("q2", out var q2) ? q2.GetString() : null,
                q3_Answer = answers.TryGetProperty("q3", out var q3) ? q3.GetString() : null,
                q4_Answer = answers.TryGetProperty("q4", out var q4) ? q4.GetString() : null,
                q5_Answer = answers.TryGetProperty("q5", out var q5) ? q5.GetString() : null,
                q6_Answer = answers.TryGetProperty("q6", out var q6) ? q6.GetString() : null,
                q7_Answer = answers.TryGetProperty("q7", out var q7) ? q7.GetString() : null,
                q8_Answer = answers.TryGetProperty("q8", out var q8) ? q8.GetString() : null,
                q9_Answer = answers.TryGetProperty("q9", out var q9) ? q9.GetString() : null,
                q10_Answer = answers.TryGetProperty("q10", out var q10) ? q10.GetString() : null,
                q11_Answer = answers.TryGetProperty("q11", out var q11) ? q11.GetString() : null,
                q12_Answer = answers.TryGetProperty("q12", out var q12) ? q12.GetString() : null,
                q13_Answer = answers.TryGetProperty("q13", out var q13) ? q13.GetString() : null,
                q14_Answer = answers.TryGetProperty("q14", out var q14) ? q14.GetString() : null,
                q15_Answer = answers.TryGetProperty("q15", out var q15) ? q15.GetString() : null,
                SendEmail = "True"
            };

            // Lấy answers thành Dictionary
            var answersDict = new Dictionary<string, string>();
            for (int i = 1; i <= 15; i++)
            {
                var key = $"q{i}";
                var value = model.GetType().GetProperty($"q{i}_Answer")?.GetValue(model)?.ToString();
                if (value != null) answersDict[key] = value;
            }

            // Chọn ngôn ngữ
            string lang = "en";
            if (!string.IsNullOrEmpty(model.Lang) && model.Lang.ToLower() == "vi") lang = "vi";
            var questions = lang == "vi" ? HalitosisSurveyResources.QuestionsVi : HalitosisSurveyResources.QuestionsEn;
            var advices = lang == "vi" ? HalitosisSurveyResources.AdvicesVi : HalitosisSurveyResources.AdvicesEn;

            model.TotalScore = CalculateTotalScore(answersDict);
            model.RiskLevel = CalculateRiskLevel(model.TotalScore, lang);
            // Tính severity song ngữ
            string severityEn = CalculateRiskLevel(model.TotalScore, "en") ?? "";
            string severityVi = CalculateRiskLevel(model.TotalScore, "vi") ?? "";
            // Chuẩn bị personalizedDetails cho advice builder
            var personalizedDetails = new List<(string questionEn, string questionVi, string adviceEn, string adviceVi, int score)>();
            for (int i = 0; i < 15; i++)
            {
                var key = $"q{i + 1}";
                if (!answersDict.TryGetValue(key, out var ans)) continue;
                var ansLower = ans?.ToLower() ?? "";
                int scoreDetail = 0;
                if (ansLower.StartsWith("never") || ansLower.StartsWith("không bao giờ")) scoreDetail = 0;
                else if (ansLower.StartsWith("occasionally") || ansLower.StartsWith("thỉnh thoảng")) scoreDetail = 1;
                else if (ansLower.StartsWith("frequently") || ansLower.StartsWith("thường xuyên")) scoreDetail = 2;
                else if (ansLower.StartsWith("always") || ansLower.StartsWith("luôn luôn")) scoreDetail = 3;
                if (scoreDetail >= 2) // personalized nếu frequently/always
                {
                    personalizedDetails.Add((
                        HalitosisSurveyResources.QuestionsEn[i],
                        HalitosisSurveyResources.QuestionsVi[i],
                        HalitosisSurveyResources.AdvicesEn[i],
                        HalitosisSurveyResources.AdvicesVi[i],
                        scoreDetail
                    ));
                }
            }
            // Sinh HTML advice đúng script
            model.PersonalizedAdvice = HalitosisAdviceBuilder.BuildPersonalizedAdviceHtml(
                personalizedDetails,
                lang
            );
            model.EmailBody = HalitosisAdviceBuilder.BuildHalitosisAdviceHtml(
                model.TotalScore ?? 0,
                severityEn,
                severityVi,
                personalizedDetails,
                lang
            );
            // GeneralAdvice là phần bullet HTML chung
            if (model.TotalScore <= 2)
                model.GeneralAdvice = HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlMinimal(lang);
            else if (model.TotalScore <= 18)
                model.GeneralAdvice = HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlModerate(lang);
            else
                model.GeneralAdvice = HalitosisAdviceBuilder.GeneralAdviceBulletsHtmlSevere(lang);

            var item = new System.Text.Json.Nodes.JsonObject
            {
                ["Lang"] = model.Lang,
                ["TotalScore"] = model.TotalScore,
                ["RiskLevel"] = model.RiskLevel,
                ["SubmittedDate"] = model.SubmittedDate,
                ["q1_Answer"] = model.q1_Answer,
                ["q2_Answer"] = model.q2_Answer,
                ["q3_Answer"] = model.q3_Answer,
                ["q4_Answer"] = model.q4_Answer,
                ["q5_Answer"] = model.q5_Answer,
                ["q6_Answer"] = model.q6_Answer,
                ["q7_Answer"] = model.q7_Answer,
                ["q8_Answer"] = model.q8_Answer,
                ["q9_Answer"] = model.q9_Answer,
                ["q10_Answer"] = model.q10_Answer,
                ["q11_Answer"] = model.q11_Answer,
                ["q12_Answer"] = model.q12_Answer,
                ["q13_Answer"] = model.q13_Answer,
                ["q14_Answer"] = model.q14_Answer,
                ["q15_Answer"] = model.q15_Answer,
                ["UserEmail"] = model.UserEmail,
                ["PersonalizedAdvice"] = model.PersonalizedAdvice,
                ["EmailBody"] = model.EmailBody,
                ["SendEmail"] = model.SendEmail,
                ["GeneralAdvice"] = model.GeneralAdvice
            };

            var result = await _sharepointRepository.PostItemAsync<object>(url, item);
            if (!result.IsSuccessed)
                return BadRequest(result);
            // Trả về PersonalizedAdvice, GeneralAdvice, TotalScore, RiskLevel cho frontend
            return Ok(new
            {
                PersonalizedAdvice = model.PersonalizedAdvice,
                GeneralAdvice = model.GeneralAdvice,
                TotalScore = model.TotalScore,
                RiskLevel = model.RiskLevel
            });
        }

        // POST api/<SharepointsController>/item?url={url}
        [HttpPost("item")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Post(string url, [FromBody] JsonObject value)
        {

            var result = await _sharepointRepository.PostItemAsync<JsonObject>(url, value);

            if (result.IsSuccessed)
                return Ok(result.ResultObj);

            return BadRequest(result.ResultObj);
        }

        // PUT api/<SharepointsController>/item?url={url}
        [HttpPut("item")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Put(string url, [FromBody] JsonObject value)
        {
            var result = await _sharepointRepository.PutItemAsync<JsonObject>(url, value);

            if (result.IsSuccessed)
                return NoContent();

            return BadRequest(result.ResultObj);

        }

        // POST api/<SharepointsController>/file?url={url}
        [HttpPost("file")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Post(string url, [FromForm] IFormFile file)
        {

            var result = await _sharepointRepository.PostFileAsync<JsonObject>(url, file);

            if (result.IsSuccessed)
                return Ok(result.ResultObj);

            return BadRequest(result.ResultObj);
        }

        // PUT api/<SharepointsController>/file?url={url}
        [HttpPut("file")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Put(string url, [FromForm] IFormFile file)
        {
            var result = await _sharepointRepository.PutFileAsync<JsonObject>(url, file);

            if (result.IsSuccessed)
                return NoContent();

            return BadRequest(result.ResultObj);
        }

        // DELETE api/<SharepointsController>/5
        [HttpDelete]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Delete(string url)
        {

            var result = await _sharepointRepository.DeleteItemAsync<JsonObject>(url);

            if (result.IsSuccessed)
                return Ok();

            return BadRequest(result.ResultObj);

        }

        // POST api/<SharepointsController>/bulkinsert?url={url}
        [HttpPost("items")]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status200OK)]
        [ProducesResponseType(typeof(JsonObject), StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Post(string url, [FromBody] List<JsonObject> values)
        {

            var result = await _sharepointRepository.PostItemsAsync<JsonObject>(url, values);

            if (result.IsSuccessed)
                return Ok(result.ResultObj);

            return BadRequest(result.ResultObj);
        }



        // POST api/<SharepointsController>/bulkinsert?url={url}
        [HttpGet("test")]
        [AllowAnonymous]
        public async Task<IActionResult> GetTest()
        {
            var clientId = _configuration["SPInfo:client_id"];
            var authority = "https://login.microsoftonline.com/" + _configuration["SPInfo:tenant_id"];
            var clientCertificate = new X509Certificate2(_configuration["SPInfo:cert_path"], _configuration["SPInfo:cert_pass"]);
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

        }

        private static string? CalculateRiskLevel(int? totalScore, string lang)
        {
            if (totalScore == null) return null;
            if (lang == "vi")
            {
                if (totalScore <= 2) return "Tối thiểu";
                if (totalScore <= 9) return "Nhẹ";
                if (totalScore <= 18) return "Trung bình";
                if (totalScore <= 30) return "Nặng";
                return "Rất nặng";
            }
            else
            {
                if (totalScore <= 2) return "Minimal";
                if (totalScore <= 9) return "Mild";
                if (totalScore <= 18) return "Moderate";
                if (totalScore <= 30) return "Severe";
                return "Extreme";
            }
        }

        private static int CalculateTotalScore(Dictionary<string, string> answers)
        {
            int total = 0;
            foreach (var answer in answers.Values)
            {
                var ans = answer?.ToLower() ?? "";
                if (ans.StartsWith("never") || ans.StartsWith("không bao giờ")) total += 0;
                else if (ans.StartsWith("occasionally") || ans.StartsWith("thỉnh thoảng")) total += 1;
                else if (ans.StartsWith("frequently") || ans.StartsWith("thường xuyên")) total += 2;
                else if (ans.StartsWith("always") || ans.StartsWith("luôn luôn")) total += 3;
            }
            return total;
        }

        private static string GeneratePersonalizedAdvice(Dictionary<string, string> answers, string[] questions, string[] advices)
        {
            var sb = new System.Text.StringBuilder();
            for (int i = 0; i < questions.Length; i++)
            {
                if (!answers.TryGetValue($"q{i + 1}", out var ans)) continue;
                var ansLower = ans?.ToLower() ?? "";
                if (ansLower.StartsWith("frequently") || ansLower.StartsWith("always"))
                {
                    sb.AppendLine($"- {questions[i]}: {advices[i]}");
                }
            }
            return sb.Length > 0 ? sb.ToString() : null;
        }

        private async Task<object?> GetPublicDataAsync(string url)
        {
            string? listName = url.Split("getbytitle('")?[1]?.Split("')")?[0];
            if (string.IsNullOrEmpty(listName))
            {
                throw new ArgumentException("Invalid list name from URL.");
            }

            // 1. Lấy data từ SharePoint
            var datasResult = await _sharepointRepository.GetItemsAsync(url);

            if (!datasResult.IsSuccessed)
            {
                throw new Exception("Could not retrieve list url.");
            }

            if (!_listMappings.TryGetValue(listName ?? string.Empty, out var modelType))
            {
                throw new Exception($"Unsupported list name: {listName}");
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

    }



    // Tạo một class để chứa request body
    public class FormResultSubmissionRequest
    {
        public string SubmissionToken { get; set; }
        public object Data { get; set; } // Dữ liệu câu trả lời
    }
}
