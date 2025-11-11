using Microsoft.AspNetCore.Http;
using System.IO;
using System.Linq;
using UIP_EConsent_API.Utilities;
namespace UIP_EConsent_API.Utilities
{
    public static class FileValidationHelper
    {
        public static bool IsValidFile(IFormFile file, out string error)
        {
            error = string.Empty;

            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();

            // 1. Validate file extension
            if (!SystemConstant.AllowedExtensions.Contains(extension))
            {
                error = $"File type not allowed: {extension}";
                return false;
            }

            // 2. Validate content type
            if (!SystemConstant.AllowedContentTypes.Contains(file.ContentType))
            {
                error = $"Invalid MIME type: {file.ContentType}";
                return false;
            }

            // 3. Validate file size
            if (file.Length > SystemConstant.MaxFileSizeBytes)
            {
                var maxSizeMb = SystemConstant.MaxFileSizeBytes / (1024 * 1024);
                error = $"File '{file.FileName}' exceeds the maximum allowed size of {maxSizeMb} MB.";
                return false;
            }

            // 4. Validate file signature (magic bytes)
            if (!HasValidSignature(file, extension))
            {
                error = $"File '{file.FileName}' does not have a valid file signature for type {extension}.";
                return false;
            }

            return true;
        }

        private static bool HasValidSignature(IFormFile file, string extension)
        {
            if (!SystemConstant.FileSignatures.ContainsKey(extension))
                return false;

            var expectedSignature = SystemConstant.FileSignatures[extension];
            using var reader = new BinaryReader(file.OpenReadStream());
            var headerBytes = reader.ReadBytes(expectedSignature.Length);

            return expectedSignature.SequenceEqual(headerBytes);
        }
    }
}