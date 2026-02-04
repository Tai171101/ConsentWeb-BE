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
    using var reader = new BinaryReader(file.OpenReadStream());
    var header = reader.ReadBytes(16);

    // =========================
    // ZIP CONTAINER (Office + Zip)
    // =========================
    if (extension is ".docx" or ".xlsx" or ".pptx" or ".zip")
    {
        return header.Length >= 4 &&
               header[0] == 0x50 && // P
               header[1] == 0x4B && // K
               (header[2] == 0x03 || header[2] == 0x05 || header[2] == 0x07) &&
               (header[3] == 0x04 || header[3] == 0x06 || header[3] == 0x08);
    }

    // =========================
    // OLE CONTAINER (Office cũ)
    // =========================
    if (extension is ".doc" or ".xls" or ".ppt")
    {
        return header.Length >= 4 &&
               header[0] == 0xD0 &&
               header[1] == 0xCF &&
               header[2] == 0x11 &&
               header[3] == 0xE0;
    }

    // =========================
    // PDF
    // =========================
    if (extension == ".pdf")
    {
        return header.Length >= 4 &&
               header[0] == 0x25 && // %
               header[1] == 0x50 && // P
               header[2] == 0x44 && // D
               header[3] == 0x46;   // F
    }

    // =========================
    // IMAGES
    // =========================
    if (extension is ".jpg" or ".jpeg")
        return header.Length >= 2 &&
               header[0] == 0xFF &&
               header[1] == 0xD8;

    if (extension == ".png")
        return header.Length >= 4 &&
               header[0] == 0x89 &&
               header[1] == 0x50 &&
               header[2] == 0x4E &&
               header[3] == 0x47;

    if (extension == ".gif")
        return header.Length >= 4 &&
               header[0] == 0x47 &&
               header[1] == 0x49 &&
               header[2] == 0x46;

    if (extension == ".bmp")
        return header.Length >= 2 &&
               header[0] == 0x42 &&
               header[1] == 0x4D;

    if (extension == ".tiff")
        return header.Length >= 4 &&
              ((header[0] == 0x49 && header[1] == 0x49) ||   // II
               (header[0] == 0x4D && header[1] == 0x4D));    // MM

    if (extension == ".webp")
        return header.Length >= 12 &&
               header[0] == 0x52 && // RIFF
               header[1] == 0x49 &&
               header[2] == 0x46 &&
               header[3] == 0x46 &&
               header[8] == 0x57 && // WEBP
               header[9] == 0x45 &&
               header[10] == 0x42 &&
               header[11] == 0x50;

    // =========================
    // TEXT FILES (no signature)
    // =========================
    if (extension is ".txt" or ".csv")
        return true;

    // =========================
    // COMPRESSED
    // =========================
    if (extension == ".7z")
        return header.Length >= 6 &&
               header[0] == 0x37 &&
               header[1] == 0x7A &&
               header[2] == 0xBC &&
               header[3] == 0xAF;

    if (extension == ".rar")
        return header.Length >= 4 &&
               header[0] == 0x52 &&
               header[1] == 0x61 &&
               header[2] == 0x72;

    return false;
}
        /*private static bool HasValidSignature(IFormFile file, string extension)
        {
            if (!SystemConstant.FileSignatures.ContainsKey(extension))
                return false;

            var expectedSignature = SystemConstant.FileSignatures[extension];
            using var reader = new BinaryReader(file.OpenReadStream());
            var headerBytes = reader.ReadBytes(expectedSignature.Length);

            return expectedSignature.SequenceEqual(headerBytes);
        }*/
    }
}