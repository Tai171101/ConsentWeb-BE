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
            // Fixed per Pentest Finding: OData Injection trong QueryUserId - Email Input
            // Security: Sanitize email to prevent OData injection
            if (string.IsNullOrWhiteSpace(email))
            {
                return new ApiErrorResult<int>("Email is required.");
            }

            // Remove single quotes and OData operators to prevent injection
            var sanitizedEmail = email.Replace("'", "''"); // Escape single quotes for OData
            sanitizedEmail = sanitizedEmail.Replace(" eq ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                          .Replace(" ne ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                          .Replace(" and ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                          .Replace(" or ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                          .Replace("(", string.Empty)
                                          .Replace(")", string.Empty)
                                          .Replace("$", string.Empty);

            // Validate email format (basic check)
            if (sanitizedEmail.Length > 254 || !sanitizedEmail.Contains("@"))
            {
                return new ApiErrorResult<int>("Invalid email format.");
            }

            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=verbose");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Define the endpoint to get user by email - use sanitized email
            var endpoint = $"_api/web/siteusers/getbyemail('{sanitizedEmail}')";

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

            // Security: Don't expose SharePoint error details
            return new ApiErrorResult<int>("Failed to retrieve user information.");
        }

        public async Task<ApiResult<List<int>>> QueryUserIds(List<string> emails)
        {
            // Fixed per Pentest Finding: OData Injection trong QueryUserIds - Email Input
            // Security: Validate and limit input
            if (emails == null || emails.Count == 0)
            {
                return new ApiErrorResult<List<int>>("Email list is required.");
            }

            // Security: Limit number of emails to prevent abuse
            const int maxEmails = 100;
            if (emails.Count > maxEmails)
            {
                return new ApiErrorResult<List<int>>($"Exceeded maximum emails limit ({maxEmails}).");
            }

            var accessToken = await GetAccessToken();

            using var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=verbose");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            var userIds = new List<int>();
            var errors = new List<string>();

            foreach (var email in emails)
            {
                // Security: Sanitize email to prevent OData injection
                if (string.IsNullOrWhiteSpace(email))
                {
                    errors.Add("Empty email address provided.");
                    continue;
                }

                // Remove single quotes and OData operators to prevent injection
                var sanitizedEmail = email.Replace("'", "''"); // Escape single quotes for OData
                sanitizedEmail = sanitizedEmail.Replace(" eq ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                              .Replace(" ne ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                              .Replace(" and ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                              .Replace(" or ", string.Empty, StringComparison.OrdinalIgnoreCase)
                                              .Replace("(", string.Empty)
                                              .Replace(")", string.Empty)
                                              .Replace("$", string.Empty);

                // Validate email format (basic check)
                if (sanitizedEmail.Length > 254 || !sanitizedEmail.Contains("@"))
                {
                    errors.Add($"Invalid email format: {email}");
                    continue;
                }

                // Define the endpoint to get user by email - use sanitized email
                var endpoint = $"_api/web/siteusers/getbyemail('{sanitizedEmail}')";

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
                    // Security: Don't expose detailed error information
                    errors.Add($"Failed to retrieve user ID for email.");
                }
            }

            if (errors.Any())
            {
                return new ApiErrorResult<List<int>>("Some emails failed to retrieve user IDs.");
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
            try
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

                // ===== Security: internal logging only =====
                try
                {
                    var errorBody = await response.Content.ReadAsStringAsync();
                    Console.WriteLine(
                        $"[SharePoint API Error] Status: {response.StatusCode}, Body: {errorBody}");
                }
                catch
                {
                    // Ignore logging failure
                }

                // ===== Client-safe error message =====
                return response.StatusCode switch
                {
                    System.Net.HttpStatusCode.Unauthorized =>
                        new ApiErrorResult<object>("Unauthorized access to SharePoint."),

                    System.Net.HttpStatusCode.Forbidden =>
                        new ApiErrorResult<object>("Access to SharePoint resource is forbidden."),

                    System.Net.HttpStatusCode.NotFound =>
                        new ApiErrorResult<object>("SharePoint resource not found."),

                    _ =>
                        new ApiErrorResult<object>("Failed to retrieve data from SharePoint.")
                };
            }
            catch (Exception ex)
            {
                // ===== Security: log internal, hide detail =====
                Console.WriteLine($"[GetItemsAsync Exception] {ex}");

                return new ApiErrorResult<object>(
                    "Unexpected error occurred while processing the request."
                );
            }
        }


        public async Task<ApiResult<T>> PostFileAsync<T>(string url, IFormFile file)
        {
            try
            {
                var accessToken = await GetAccessToken();

                using var client = _httpClientFactory.CreateClient();
                client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

                using var streamContent = new StreamContent(file.OpenReadStream());

                var response = await client.PostAsync(url, streamContent);

                return await ProcessResponse<T>(response);
            }
            catch (Exception ex)
            {
                // Security: Log internally but don't expose exception details
                Console.WriteLine($"Error in PostFileAsync: {ex.Message}");
                return new ApiErrorResult<T>(default(T));
            }
        }

        public async Task<ApiResult<T>> UploadAttachmentAsync<T>(
            string listUrl, int itemId, string fileName, byte[] fileContent)
        {
            // Security: Sanitize filename to prevent path traversal
            var sanitizedFileName = SanitizeFileName(fileName);

            var accessToken = await GetAccessToken();
            var client = _httpClientFactory.CreateClient();
            client.BaseAddress = new Uri(_configuration["ApiSettings:GatewayAddress"]);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=verbose");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Security: Use sanitized filename and escape for OData
            var uploadUrl = $"{listUrl}({itemId})/AttachmentFiles/add(FileName='{Uri.EscapeDataString(sanitizedFileName)}')";

            using var content = new ByteArrayContent(fileContent);
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");

            var response = await client.PostAsync(uploadUrl, content);

            return await ProcessResponse<T>(response);
        }

        public async Task<ApiResult<T>> PostItemAsync<T>(string url, JsonObject item)
        {
            try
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
            catch (Exception ex)
            {
                // Security: Log internally but don't expose exception details
                Console.WriteLine($"Error in PostItemAsync: {ex.Message}");
                return new ApiErrorResult<T>(default(T));
            }
        }

        public async Task<ApiResult<T>> PutFileAsync<T>(string url, IFormFile file)
        {
            try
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
                // Security: Don't expose SharePoint error details
                try
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"SharePoint API error: {response.StatusCode} - {errorContent}");
                }
                catch
                {
                    // Ignore logging errors
                }

                return new ApiErrorResult<T>(default(T));
            }
            catch (Exception ex)
            {
                // Security: Log internally but don't expose exception details
                Console.WriteLine($"Error in PutFileAsync: {ex.Message}");
                return new ApiErrorResult<T>(default(T));
            }
        }

        public async Task<ApiResult<T>> PutItemAsync<T>(string url, JsonObject item)
        {
            try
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
                // Security: Don't expose SharePoint error details
                try
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"SharePoint API error: {response.StatusCode} - {errorContent}");
                }
                catch
                {
                    // Ignore logging errors
                }

                return new ApiErrorResult<T>(default(T));
            }
            catch (Exception ex)
            {
                // Security: Log internally but don't expose exception details
                Console.WriteLine($"Error in PutItemAsync: {ex.Message}");
                return new ApiErrorResult<T>(default(T));
            }

        }
        public async Task<ApiResult<T>> DeleteItemAsync<T>(string url)
        {
            try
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

                // Security: Don't expose SharePoint error details
                try
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"SharePoint API error: {response.StatusCode} - {errorContent}");
                }
                catch
                {
                    // Ignore logging errors
                }

                return new ApiErrorResult<T>(default(T));
            }
            catch (Exception ex)
            {
                // Security: Log internally but don't expose exception details
                Console.WriteLine($"Error in DeleteItemAsync: {ex.Message}");
                return new ApiErrorResult<T>(default(T));
            }
        }

        public async Task<ApiResult<T>> DeleteItemAsyncSimpleUrl<T>(string url)
        {
            try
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

                // Security: Don't expose SharePoint error details
                try
                {
                    var errorContent = await response.Content.ReadAsStringAsync();
                    Console.WriteLine($"SharePoint API error: {response.StatusCode} - {errorContent}");
                }
                catch
                {
                    // Ignore logging errors
                }

                return new ApiErrorResult<T>(default(T));
            }
            catch (Exception ex)
            {
                // Security: Log internally but don't expose exception details
                Console.WriteLine($"Error in DeleteItemAsyncSimpleUrl: {ex.Message}");
                return new ApiErrorResult<T>(default(T));
            }
        }

        public async Task<ApiResult<object>> DeleteItemsAsync(string listName, IEnumerable<int> itemIds)
        {
            // Security: Validate listName to prevent injection
            if (string.IsNullOrWhiteSpace(listName) || listName.Length > 100)
            {
                return new ApiErrorResult<object>("Invalid list name.");
            }

            // Security: Sanitize listName
            var sanitizedListName = listName.Replace("'", string.Empty);

            // Security: Validate and limit itemIds
            var validItemIds = itemIds?.Where(id => id > 0 && id <= int.MaxValue).Take(1000).ToList();
            if (validItemIds == null || !validItemIds.Any())
            {
                return new ApiErrorResult<object>("No valid item IDs provided.");
            }
            var tasks = new List<Task<ApiResult<object>>>();

            foreach (var id in validItemIds)
            {
                var url = $"_api/web/lists/getbytitle('{sanitizedListName}')/items({id})";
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
            if (response.IsSuccessStatusCode)
            {
                var content = await response.Content.ReadFromJsonAsync<T>();
                return new ApiSuccessResult<T>(content);
            }

            // Security: Don't expose internal SharePoint error details to clients
            // Log the actual error internally but return generic message
            try
            {
                var errorContent = await response.Content.ReadAsStringAsync();
                // Log error details internally (in production, use proper logging)
                Console.WriteLine($"SharePoint API error: {response.StatusCode} - {errorContent}");
            }
            catch
            {
                // Ignore logging errors
            }

            // Return generic error message
            return new ApiErrorResult<T>(default(T));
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
            // Security: Validate URL and items as defense-in-depth (controller also validates)
            if (string.IsNullOrWhiteSpace(url))
            {
                return new ApiErrorResult<T>("URL parameter is required.");
            }

            // Security: Validate items list
            if (items == null || items.Count == 0)
            {
                return new ApiErrorResult<T>("Items list is required and cannot be empty.");
            }

            // Security: Enforce maximum items limit to prevent DoS
            const int maxItemsPerBatch = 100;
            if (items.Count > maxItemsPerBatch)
            {
                return new ApiErrorResult<T>($"Exceeded maximum items limit ({maxItemsPerBatch}).");
            }

            // Security: Validate URL format contains list name (basic check)
            if (!url.Contains("getbytitle('") || !url.Contains("')"))
            {
                return new ApiErrorResult<T>("Invalid URL format.");
            }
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
            // Security: Enforce maximum items limit to prevent DoS
            const int maxItemsPerBatch = 500;
            if (items == null || items.Count == 0)
            {
                return new ApiResult<object> { IsSuccessed = false, Message = "Items list is empty." };
            }
            if (items.Count > maxItemsPerBatch)
            {
                return new ApiResult<object> { IsSuccessed = false, Message = $"Exceeded maximum items limit ({maxItemsPerBatch})." };
            }

            // Security: Validate listName format
            if (string.IsNullOrWhiteSpace(listName) || listName.Length > 100)
            {
                return new ApiResult<object> { IsSuccessed = false, Message = "Invalid list name." };
            }

            // Security: Sanitize listName - remove single quotes to prevent injection
            var sanitizedListName = listName.Replace("'", string.Empty);
            var accessToken = await GetAccessToken();
            using var client = _httpClientFactory.CreateClient();
            string fullUrl = _configuration["ApiSettings:GatewayAddress"];
            string path = new Uri(fullUrl).AbsolutePath;
            client.BaseAddress = new Uri(fullUrl);
            client.DefaultRequestHeaders.Add("Accept", "application/json;odata=nometadata");
            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

            // Lấy ListItemEntityTypeFullName - Use sanitized listName
            var listInfoResp = await client.GetAsync($"{path}_api/web/lists/getbytitle('{sanitizedListName}')?$select=ListItemEntityTypeFullName");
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
                    $"{path}_api/web/lists/getbytitle('{sanitizedListName}')/items",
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
                sb.AppendLine($"POST {path}_api/web/lists/getbytitle('{sanitizedListName}')/items HTTP/1.1");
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
        // Security: Sanitize filename to prevent path traversal and injection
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

        #endregion

    }
}
