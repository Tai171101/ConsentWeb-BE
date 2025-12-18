using Microsoft.Extensions.Caching.Memory;
using Newtonsoft.Json;
using UIP_EConsent_API.Extensions;
using UIP_EConsent_API.ViewModels.Common;
using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Identity.Client;
using System.Text.RegularExpressions;
using System.Text.Json;

namespace UIP_EConsent_API.Repositories.Sharepoints

{
    public class SharepointRepository : ISharepointRepository
    {

        private readonly IMemoryCache _cache;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _configuration;
        public SharepointRepository(IHttpClientFactory httpClientFactory, IConfiguration configuration, IMemoryCache cache)
        {
            _httpClientFactory = httpClientFactory;
            _configuration = configuration;
            _cache = cache;
        }
        public Task<T> CreateAttachment<T>(string listName, int id, Stream fileStream)
        {
            throw new NotImplementedException();
        }

        public Task<T> CreateFile<T>(string folderPath, Stream fileStream, string fileName, bool overwrite)
        {
            throw new NotImplementedException();
        }
        public async Task<ApiResult<T>> CreateItem<T>(string listName, T item)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Convert the item to JSON content
            var httpContent = new StringContent(JsonConvert.SerializeObject(item), Encoding.UTF8, "application/json");

            // Make the POST request to create the item
            var response = await client.PostAsync($"_api/web/lists/getbytitle('{listName}')/items", httpContent);

            if (response.IsSuccessStatusCode)
            {
                // Return success with the created item details if required
                var createdItem = await response.Content.ReadFromJsonAsync<T>();
                return new ApiSuccessResult<T>(createdItem);
            }

            // Return error if the response is not successful
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());
        }

        public async Task<ApiResult<T>> CreateItem<T>(string? site, string listName, T item)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Convert the item to JSON content
            var httpContent = new StringContent(JsonConvert.SerializeObject(item), Encoding.UTF8, "application/json");

            // Make the POST request to create the item
            var response = await client.PostAsync($"_api/web/lists/getbytitle('{listName}')/items", httpContent);

            if (response.IsSuccessStatusCode)
            {
                // Return success with the created item details if required
                var createdItem = await response.Content.ReadFromJsonAsync<T>();
                return new ApiSuccessResult<T>(createdItem);
            }

            // Return error if the response is not successful
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());
        }


        public Task<bool> DeleteAttachment(string listName, int id, string fileName)
        {
            throw new NotImplementedException();
        }

        public Task<bool> DeleteFile(string folderPath, string fileName)
        {
            throw new NotImplementedException();
        }

        public Task<bool> DeleteItem(string listName, int id)
        {
            throw new NotImplementedException();
        }

        public Task<T> GetAttachment<T>(string listName, int id, string fileName)
        {
            throw new NotImplementedException();
        }

        public Task<string> GetContextInfo()
        {
            throw new NotImplementedException();
        }

        public Task<T> GetFileByPath<T>(string folderPath, string fileName)
        {
            throw new NotImplementedException();
        }

        public async Task<T> GetItem<T>(string listName, int id)
        {
            var accessToken = await GetAccessToken();

            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var response = await client.GetAsync($"_api/web/lists/getbytitle('{listName}')/items({id})");

            if (response.IsSuccessStatusCode)
            {
                return await response.ReadSharepointLookUpAs<T>();
            }

            return default;
        }
        public async Task<T> GetItem<T>(string listName, string filterOptions)
        {
            var accessToken = await GetAccessToken();

            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var response = await client.GetAsync($"_api/web/lists/getbytitle('{listName}')/items?${filterOptions}");

            if (response.IsSuccessStatusCode)
            {
                return await response.ReadSharepointLookUpAs<T>();
            }

            return default;
        }



        public Task<List<T>> GetListAttachment<T>(string listName, int id)
        {
            throw new NotImplementedException();
        }

        public Task<List<T>> GetListFile<T>(string folderPath)
        {
            throw new NotImplementedException();
        }

        public async Task<List<T>> GetListItem<T>(string listName, string filterOptions)
        {
            var accessToken = await GetAccessToken();

            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var response = await client.GetAsync($"_api/web/lists/getbytitle('{listName}')/items?${filterOptions}");

            if (response.IsSuccessStatusCode)
            {
                return await response.ReadSharepointLookUpAs<List<T>>();
            }

            return default;
        }

        public bool IsValidToken()
        {
            string accessToken = _cache.Get("AccessToken") as string;
            DateTimeOffset? expirationTime = _cache.Get("AccessTokenExpirationTime") as DateTimeOffset?;

            if (expirationTime != null && DateTimeOffset.UtcNow < expirationTime)
            {
                // The access token is still valid, return it
                return true;
            }
            return false;
        }

        public async Task<ApiResult<int>> QueryUserId(string email)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=verbose");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Define the endpoint to get user by email
            var endpoint = $"_api/web/siteusers/getbyemail('{email}')";

            // Make the GET request to retrieve user information
            var response = await client.GetAsync(endpoint);

            if (response.IsSuccessStatusCode)
            {
                // Parse the response content to extract the user ID
                var result = await response.Content.ReadAsStringAsync();
                var userResponse = JsonConvert.DeserializeObject<dynamic>(result);

                int userId = userResponse.d.Id;
                return new ApiSuccessResult<int>(userId);
            }

            // Return error if the response is not successful
            return new ApiErrorResult<int>(await response.Content.ReadAsStringAsync());
        }

        public async Task<ApiResult<List<int>>> QueryUserIds(List<string> emails)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=verbose");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var userIds = new List<int>();
            var errors = new List<string>();

            foreach (var email in emails)
            {
                // Define the endpoint to get user by email
                var endpoint = $"_api/web/siteusers/getbyemail('{email}')";

                // Make the GET request to retrieve user information
                var response = await client.GetAsync(endpoint);

                if (response.IsSuccessStatusCode)
                {
                    // Parse the response content to extract the user ID
                    var result = await response.Content.ReadAsStringAsync();
                    var userResponse = JsonConvert.DeserializeObject<dynamic>(result);

                    int userId = userResponse.d.Id;
                    userIds.Add(userId);
                }
                else
                {
                    // Log or handle the error for this email
                    errors.Add($"Failed to retrieve user ID for email {email}: {response.StatusCode}");
                }
            }

            if (errors.Any())
            {
                return new ApiErrorResult<List<int>>(string.Join("; ", errors));
            }

            return new ApiSuccessResult<List<int>>(userIds);
        }



        public Task<T> UpdateAttachment<T>(string listName, int id, Stream fileStream)
        {
            throw new NotImplementedException();
        }

        public Task<T> UpdateFile<T>(string folderPath, Stream fileStream, string fileName)
        {
            throw new NotImplementedException();
        }
        public async Task<ApiResult<T>> UpdateItem<T>(string listName, int id, T item)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Add("X-HTTP-Method", "MERGE");
            client.DefaultRequestHeaders.Add("IF-MATCH", "*");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var httpContent = new StringContent(JsonConvert.SerializeObject(item), Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"_api/web/lists/getbytitle('{listName}')/items({id})", httpContent);

            if (response.IsSuccessStatusCode)
            {
                return new ApiSuccessResult<T>();
            }
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());
        }

        public async Task<ApiResult<T>> UpdateItem<T>(string? site, string listName, int id, T item)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Add("X-HTTP-Method", "MERGE");
            client.DefaultRequestHeaders.Add("IF-MATCH", "*");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var httpContent = new StringContent(JsonConvert.SerializeObject(item), Encoding.UTF8, "application/json");

            var response = await client.PostAsync($"{site}/_api/web/lists/getbytitle('{listName}')/items({id})", httpContent);

            if (response.IsSuccessStatusCode)
            {
                return new ApiSuccessResult<T>();
            }
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());
        }


        #region Update
        public async Task<ApiResult<object>> GetItemsAsync(string url)
        {
            var accessToken = await GetAccessToken();

            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var response = await client.GetAsync(url);

            if (response.IsSuccessStatusCode)
            {
                var contentType = response.Content.Headers.ContentType.MediaType;
                if (contentType.Equals("application/json", StringComparison.OrdinalIgnoreCase))
                {
                    var result = await response.Content.ReadFromJsonAsync<object>();
                    return new ApiSuccessResult<object>(result);
                }
                else
                {
                    var bytes = await response.Content.ReadAsByteArrayAsync();
                    var fileName = response.Content.Headers.ContentDisposition.FileName;
                    // Do something with the file stream
                    return new ApiSuccessResult<object>(bytes);
                }
            }
            return new ApiErrorResult<object>(response.Content.ReadFromJsonAsync<object>());
        }


        public async Task<ApiResult<T>> PostFileAsync<T>(string url, IFormFile file)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var streamContent = new StreamContent(file.OpenReadStream());

            var response = await client.PostAsync(url, streamContent);

            return await ProcessResponse<T>(response);
        }

        public async Task<ApiResult<T>> UploadAttachmentAsync<T>(
            string listUrl, int itemId, string fileName, byte[] fileContent)
        {
            var accessToken = await GetAccessToken();
            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=verbose");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var uploadUrl = $"{listUrl}({itemId})/AttachmentFiles/add(FileName='{Uri.EscapeDataString(fileName)}')";

            using var content = new ByteArrayContent(fileContent);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            var response = await client.PostAsync(uploadUrl, content);

            return await ProcessResponse<T>(response);
        }

        public async Task<ApiResult<T>> PostItemAsync<T>(string url, JsonObject item)
        {
            var accessToken = await GetAccessToken();
            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=verbose");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            var httpContent = new StringContent(item.ToJsonString(), Encoding.UTF8, "application/json");

            var response = await client.PostAsync(url, httpContent);

            return await ProcessResponse<T>(response);
        }

        public async Task<ApiResult<T>> PutFileAsync<T>(string url, IFormFile file)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Add("X-HTTP-Method", "PUT");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            using var streamContent = new StreamContent(file.OpenReadStream());

            var response = await client.PostAsync(url, streamContent);

            if (response.IsSuccessStatusCode)
            {
                return new ApiSuccessResult<T>();
            }
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());
        }

        public async Task<ApiResult<T>> PutItemAsync<T>(string url, JsonObject item)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Add("X-HTTP-Method", "MERGE");
            client.DefaultRequestHeaders.Add("IF-MATCH", "*");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);


            var httpContent = new StringContent(item.ToJsonString(), Encoding.UTF8, "application/json");

            var response = await client.PostAsync(url, httpContent);

            if (response.IsSuccessStatusCode)
            {
                return new ApiSuccessResult<T>();
            }
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());

        }
        public async Task<ApiResult<T>> DeleteItemAsync<T>(string url)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Add("X-HTTP-Method", "DELETE");
            client.DefaultRequestHeaders.Add("If-Match", "*");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await client.DeleteAsync(url);

            if (response.IsSuccessStatusCode)
            {
                return new ApiSuccessResult<T>();
            }
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());
        }

        public async Task<ApiResult<T>> DeleteItemAsyncSimpleUrl<T>(string url)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Add("X-HTTP-Method", "DELETE");
            client.DefaultRequestHeaders.Add("If-Match", "*");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var response = await client.DeleteAsync(url);

            if (response.IsSuccessStatusCode)
            {
                return new ApiSuccessResult<T>();
            }
            return new ApiErrorResult<T>(await response.Content.ReadFromJsonAsync<T>());
        }

        public async Task<ApiResult<object>> DeleteItemsAsync(string listName, IEnumerable<int> itemIds)
        {
            var tasks = new List<Task<ApiResult<object>>>();

            foreach (var id in itemIds)
            {
                var url = $"_api/web/lists/getbytitle('{listName}')/items({id})";
                tasks.Add(DeleteItemAsyncSimpleUrl<object>(url));
            }

            await Task.WhenAll(tasks);

            // Kiểm tra có lỗi không
            var errors = tasks.Where(t => !t.Result.IsSuccessed).ToList();

            if (errors.Any())
            {
                return new ApiErrorResult<object>(new
                {
                    message = "Some items failed to delete",
                    failedItems = errors.Select(e => e.Result).ToList()
                });
            }

            return new ApiSuccessResult<object>();
        }


        private async Task<ApiResult<T>> ProcessResponse<T>(HttpResponseMessage response)
        {
            var content = await response.Content.ReadFromJsonAsync<T>();

            if (response.IsSuccessStatusCode)
            {
                return new ApiSuccessResult<T>(content);
            }
            return new ApiErrorResult<T>(content);
        }
        public async Task<string> GetAccessToken()
        {
            string accessToken = _cache.Get("AccessToken") as string;
            DateTimeOffset? expirationTime = _cache.Get("AccessTokenExpirationTime") as DateTimeOffset?;

            if (accessToken is not null && expirationTime is not null && DateTimeOffset.UtcNow < expirationTime)
            {
                // The access token is still valid, return it
                return accessToken;
            }

            var clientId = _configuration["SPInfo:client_id"];
            var authority = "https://login.microsoftonline.com/" + _configuration["SPInfo:tenant_id"];
            var clientCertificate = LoadCertificate();
            //var clientCertificate = new X509Certificate2(_configuration["SPInfo:cert_path"], _configuration["SPInfo:cert_pass"]);
            var scopes = new[] { _configuration["SPInfo:scope"] };

            var cca = ConfidentialClientApplicationBuilder
                .Create(clientId)
                .WithAuthority(new Uri(authority))
                .WithCertificate(clientCertificate)
                .Build();
            AuthenticationResult tokenResult = await cca.AcquireTokenForClient(scopes)
                    .ExecuteAsync();

            if (!string.IsNullOrEmpty(tokenResult.AccessToken))
            {
                // Store the new access token and its expiration time in the cache
                _cache.Set("AccessToken", tokenResult.AccessToken, tokenResult.ExpiresOn);
                _cache.Set("AccessTokenExpirationTime", tokenResult.ExpiresOn);
                return tokenResult.AccessToken;
            }

            throw new Exception("Failed to obtain access token.");
        }

        public async Task<ApiResult<T>> PostItemsAsync<T>(string url, List<JsonObject> items)
        {
            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Generate a unique batch ID
            var batchId = Guid.NewGuid();

            // Start building the batch request
            var batchContent = new MultipartContent("mixed", $"batch_{batchId}");
            var batchBoundary = batchContent.Headers.ContentType.Parameters.FirstOrDefault()?.Value ?? string.Empty;

            var changeSetId = Guid.NewGuid().ToString();
            var changeSetContent = new StringContent(string.Empty, Encoding.UTF8, "multipart/mixed; boundary=batchchangeset_" + changeSetId);
            changeSetContent.Headers.Remove("Content-Type");
            changeSetContent.Headers.TryAddWithoutValidation("Content-Type", "multipart/mixed; boundary=changeset_" + changeSetId);

            foreach (var item in items)
            {
                // Create the JSON payload for the item
                var itemPayload = item.ToJsonString();

                // Create the batch operation for creating the item
                var operationContent = new StringContent(itemPayload, Encoding.UTF8, "application/json");
                var operationHeaders = new StringBuilder();
                operationHeaders.AppendLine($"Content-Type: application/http");
                operationHeaders.AppendLine($"Content-Transfer-Encoding: binary");
                operationHeaders.AppendLine($"Content-ID: {Guid.NewGuid()}");
                operationHeaders.AppendLine($"X-HTTP-Method: POST");
                operationHeaders.AppendLine($"Accept: application/json;odata=nometadata");
                operationHeaders.AppendLine();

                // Combine headers and content
                var operation = $"{operationHeaders}{operationContent.ReadAsStringAsync().Result}";
                changeSetContent.ReadAsStringAsync().Wait();
                changeSetContent = new StringContent(changeSetContent.ReadAsStringAsync().Result + $"--changeset_{changeSetId}\r\n{operation}\r\n--changeset_{changeSetId}--\r\n", Encoding.UTF8, "multipart/mixed; boundary=changeset_" + changeSetId);
            }

            // Add the changeset to the batch request
            batchContent.Add(changeSetContent);

            // Create the batch request
            var batchRequest = new HttpRequestMessage(HttpMethod.Post, "_api/$batch")
            {
                Content = batchContent
            };

            // Set the batch request headers
            batchRequest.Headers.Add("Accept", "application/json");
            batchRequest.Headers.Add("Content-Type", $"multipart/mixed; boundary=batch_{batchId}");

            // Send the batch request
            var response = await client.SendAsync(batchRequest);

            return await ProcessResponse<T>(response);
        }


        public async Task<ApiResult<object>> PostItemsAsyncFixMultiSave(string listName, List<JsonObject> items)
        {
            var accessToken = await GetAccessToken();
            using var client = _httpClientFactory.CreateClient();
            string fullUrl = _configuration["ApiSettings:GatewayAddress"];
            string path = new Uri(fullUrl).AbsolutePath;
            client.BaseAddress = new Uri(fullUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Lấy ListItemEntityTypeFullName
            var listInfoResp = await client.GetAsync($"{path}_api/web/lists/getbytitle('{listName}')?$select=ListItemEntityTypeFullName");
            listInfoResp.EnsureSuccessStatusCode();
            var listInfoJson = JsonNode.Parse(await listInfoResp.Content.ReadAsStringAsync());
            var entityType = listInfoJson?["ListItemEntityTypeFullName"]?.ToString();
            if (string.IsNullOrEmpty(entityType))
                return new ApiResult<object> { IsSuccessed = false, Message = "Cannot get ListItemEntityTypeFullName" };

            // POST đơn lẻ
            if (items.Count == 1)
            {
                var item = JsonNode.Parse(items[0].ToJsonString()) as JsonObject;
                var json = item.ToJsonString();
                var resp = await client.PostAsync(
                    $"{path}_api/web/lists/getbytitle('{listName}')/items",
                    new StringContent(json, Encoding.UTF8, "application/json"));
                var content = await resp.Content.ReadAsStringAsync();

                int? createdId = null;
                if (resp.IsSuccessStatusCode)
                {
                    var createdJson = JsonNode.Parse(content);
                    createdId = createdJson?["Id"]?.GetValue<int>();
                }

                return new ApiResult<object>
                {
                    IsSuccessed = resp.IsSuccessStatusCode,
                    Message = content,
                    ResultObj = createdId
                };
            }

            // POST batch nhiều item
            var batchId = $"batch_{Guid.NewGuid():N}";
            var changeSetId = $"changeset_{Guid.NewGuid():N}";
            var sb = new StringBuilder();

            sb.AppendLine($"--{batchId}");
            sb.AppendLine($"Content-Type: multipart/mixed; boundary={changeSetId}");
            sb.AppendLine();

            foreach (var originalItem in items)
            {
                var item = JsonNode.Parse(originalItem.ToJsonString()) as JsonObject;
                item["__metadata"] = new JsonObject { ["type"] = entityType };

                sb.AppendLine($"--{changeSetId}");
                sb.AppendLine("Content-Type: application/http");
                sb.AppendLine("Content-Transfer-Encoding: binary");
                sb.AppendLine();
                sb.AppendLine($"POST {path}_api/web/lists/getbytitle('{listName}')/items HTTP/1.1");
                sb.AppendLine("Content-Type: application/json;odata=verbose");
                sb.AppendLine();
                sb.AppendLine(item.ToJsonString());
            }

            sb.AppendLine($"--{changeSetId}--");
            sb.AppendLine($"--{batchId}--");

            var batchContent = new StringContent(sb.ToString());
            batchContent.Headers.ContentType = MediaTypeHeaderValue.Parse($"multipart/mixed; boundary={batchId}");

            var batchResp = await client.PostAsync($"{path}_api/$batch", batchContent);
            var batchRespText = await batchResp.Content.ReadAsStringAsync();

            // Parse Id từ response batch
            var createdIds = new List<int>();
            var matches = Regex.Matches(batchRespText, "\"Id\":(\\d+)");
            foreach (Match m in matches)
                createdIds.Add(int.Parse(m.Groups[1].Value));

            return new ApiResult<object>
            {
                IsSuccessed = batchResp.IsSuccessStatusCode,
                Message = batchRespText,
                ResultObj = createdIds
            };
        }
        // -----------------------------
        // Lấy certificate theo Thumbprint
        // -----------------------------
        private X509Certificate2 TryGetCertificateByThumbprint(string thumbprint)
        {
            try
            {
                using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);

                var certs = store.Certificates.Find(
                    X509FindType.FindByThumbprint, thumbprint, false);

                return certs.Count > 0 ? certs[0] : null;
            }
            catch
            {
                return null;
            }
        }

        private X509Certificate2 TryGetCertificateBySubject(string subject)
        {
            try
            {
                using var store = new X509Store(StoreName.My, StoreLocation.LocalMachine);
                store.Open(OpenFlags.ReadOnly);

                var certs = store.Certificates.Find(
                    X509FindType.FindBySubjectName, subject, false);

                return certs.Count > 0 ? certs[0] : null;
            }
            catch
            {
                return null;
            }
        }

        private X509Certificate2 LoadCertificate()
        {
            //var thumbprint = _configuration["SPInfo:cert_thumbprint"];
            //var subject = _configuration["SPInfo:cert_subject"];
            //var certPath = _configuration["SPInfo:cert_path"];
            //var certPass = _configuration["SPInfo:cert_pass"];
            var certPath = Environment.GetEnvironmentVariable("CERT_PFX_PATH");
            var certPass = Environment.GetEnvironmentVariable("CERT_PFX_PASSWORD");
            var subject = Environment.GetEnvironmentVariable("CERT_PFX_SUBJECT");
            var thumbprint = Environment.GetEnvironmentVariable("CERT_PFX_THUMBPRINT");

            X509Certificate2 cert = null;

            // Try 1: Thumbprint
            if (!string.IsNullOrEmpty(thumbprint))
            {
                cert = TryGetCertificateByThumbprint(thumbprint);
                if (cert != null)
                {
                    Console.WriteLine("Loaded certificate by thumbprint.");
                    return cert;
                }
            }

            // Try 2: Subject
            if (!string.IsNullOrEmpty(subject))
            {
                cert = TryGetCertificateBySubject(subject);
                if (cert != null)
                {
                    Console.WriteLine("Loaded certificate by subject.");
                    return cert;
                }
            }

            // Try 3: Fallback to PFX file
            Console.WriteLine("Fallback: loading certificate from PFX.");
            cert = new X509Certificate2(
                certPath,
                certPass,
                X509KeyStorageFlags.MachineKeySet |
                X509KeyStorageFlags.PersistKeySet |
                X509KeyStorageFlags.Exportable
            );

            return cert;
        }

        #endregion

    }
}
