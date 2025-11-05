using System.Text.Json;
using UIP_EConsent_API.ViewModels.Common;
using UIP_EConsent_API.Mapping;
using System.Reflection;

namespace UIP_EConsent_API.Graph
{
    public static class SharePointHelper
    {

        public static async Task<List<T>> GetListItemsAsync<T>(ApiResult<object> apiResult) where T : new()
        {
            var resultList = new List<T>();

            if (!apiResult.IsSuccessed || apiResult.ResultObj == null)
                return resultList;

            try
            {
                JsonElement? valueElement = null;

                // Nếu ResultObj là JsonElement
                if (apiResult.ResultObj is JsonElement je)
                {
                    if (je.TryGetProperty("value", out var val))
                        valueElement = val;
                }
                else
                {
                    var json = JsonSerializer.Serialize(apiResult.ResultObj);
                    var wrapper = JsonSerializer.Deserialize<JsonElement>(json);
                    if (wrapper.TryGetProperty("value", out var val))
                        valueElement = val;
                }

                if (valueElement != null)
                {
                    // Deserialize
                    resultList = JsonSerializer.Deserialize<List<T>>(valueElement.Value.GetRawText()) ?? new List<T>();

                    foreach (var itemElement in valueElement.Value.EnumerateArray().Select((val, i) => new { val, i }))
                    {
                        var itemObj = resultList[itemElement.i];

                        // Check có field Department_Id không
                        if (itemElement.val.TryGetProperty("Department_Id", out var deptElement))
                        {
                            if (deptElement.TryGetProperty("Department_Name", out var deptNameProp))
                            {
                                string? deptName = deptNameProp.GetString();

                                // Set sang property Department_Name nếu có
                                var targetProp = typeof(T).GetProperty("Department_Name", BindingFlags.Public | BindingFlags.Instance);
                                if (targetProp != null && targetProp.CanWrite)
                                {
                                    targetProp.SetValue(itemObj, deptName);
                                }
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Deserialize error: {ex.Message}");
            }
            return resultList;
        }

        public static int? GetCreatedItemId(ApiResult<object> postResult)
        {
            if (postResult?.ResultObj == null)
                return null;

            try
            {
                // Nếu ResultObj là JsonElement
                if (postResult.ResultObj is JsonElement je)
                {
                    // Trường SharePoint return: {"d": { "Id": 42 }}
                    if (je.TryGetProperty("d", out var d) &&
                        d.TryGetProperty("Id", out var idProp))
                    {
                        return idProp.GetInt32();
                    }

                    // Trường hợp API trả trực tiếp {"Id": 42}
                    if (je.TryGetProperty("Id", out var idProp2))
                    {
                        return idProp2.GetInt32();
                    }
                }
                else
                {
                    // Deserialize nhanh nếu không phải JsonElement
                    var json = JsonSerializer.Serialize(postResult.ResultObj);
                    using var doc = JsonDocument.Parse(json);

                    if (doc.RootElement.TryGetProperty("d", out var d) &&
                        d.TryGetProperty("Id", out var idProp))
                    {
                        return idProp.GetInt32();
                    }

                    if (doc.RootElement.TryGetProperty("Id", out var idProp2))
                    {
                        return idProp2.GetInt32();
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[GetCreatedItemId] Error: {ex.Message}");
            }

            return null;
        }

    }
}
