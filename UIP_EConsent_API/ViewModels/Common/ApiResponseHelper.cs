using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using UIP_EConsent_API.ViewModels.Common;

namespace UIP_EConsent_API.ViewModels.Common
{
    public static class ApiResponseHelper
    {
        /// <summary>
        /// Wrap result object into ApiSuccessResult, or return file if it's byte[]
        /// </summary>
        public static IActionResult OkOrFile<T>(T resultObj)
        {
            if (resultObj is byte[] bytes)
            {
                return new FileContentResult(bytes, "application/octet-stream");
            }

            var successResult = new ApiSuccessResult<T>(resultObj);
            return new OkObjectResult(successResult);
        }

        /// <summary>
        /// Wrap error message into ApiErrorResult (BadRequest)
        /// </summary>
        public static IActionResult Error(string message)
        {
            var errorResult = new ApiErrorResult<object>(message);
            return new BadRequestObjectResult(errorResult);
        }

        /// <summary>
        /// Wrap error with custom object (BadRequest)
        /// </summary>
        public static IActionResult Error<T>(T resultObj, string message = "")
        {
            var errorResult = new ApiErrorResult<T>(resultObj)
            {
                Message = message
            };
            return new BadRequestObjectResult(errorResult);
        }

        /// <summary>
        /// Wrap validation errors into ApiErrorResult (BadRequest)
        /// </summary>
        public static IActionResult ValidationError(string[] validationErrors)
        {
            var errorResult = new ApiErrorResult<object>(validationErrors);
            return new BadRequestObjectResult(errorResult);
        }

        /// <summary>
        /// Wrap NotFound response into ApiErrorResult
        /// </summary>
        public static IActionResult NotFoundResult(string message = "Resource not found")
        {
            var errorResult = new ApiErrorResult<object>(message);
            return new NotFoundObjectResult(errorResult);
        }

        /// <summary>
        /// Wrap Unauthorized response into ApiErrorResult
        /// </summary>
        public static IActionResult UnauthorizedResult(string message = "Unauthorized")
        {
            var errorResult = new ApiErrorResult<object>(message);
            return new UnauthorizedObjectResult(errorResult);
        }

        /// <summary>
        /// Wrap Forbidden response into ApiErrorResult
        /// </summary>
        public static IActionResult ForbiddenResult(string message = "Forbidden")
        {
            var errorResult = new ApiErrorResult<object>(message);
            return new ObjectResult(errorResult) { StatusCode = 403 };
        }

        /// <summary>
        /// Wrap Internal Server Error into ApiErrorResult with optional logging
        /// </summary>
        public static IActionResult InternalServerError(string message = "Internal Server Error", ILogger? logger = null, Exception? ex = null)
        {
            if (logger != null && ex != null)
            {
                logger.LogError(ex, "Internal server error: {Message}", message);
            }

            var errorResult = new ApiErrorResult<object>(message);
            return new ObjectResult(errorResult) { StatusCode = 500 };
        }
    }
}