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



    }
}
