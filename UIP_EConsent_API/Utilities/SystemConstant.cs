using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace UIP_EConsent_API.Utilities
{
    public static class SystemConstant
    {
        public const int NumberLimitRequestForSubmitted = 20;
        public const int NumberLimitMinuteForGetFormToken = 30;
        public const int NumberLimitMinuteForSubmissionToken = 15;
        public const int NumberLimitMinuteForOtpExpiration = 15;
        public const int NumberLimitMaxResendOtpCount = 5;
        public const int NumberLimitMinOtpInterval = 60;
        public const int NumberLimitMaxUploadFileRetries = 3;
        public const int NumberLimitBaseDelayMsFile = 1000;
        public const int NumberLimitFileUpload = 1;
        public const int NumberLimitFieldTextInput = 255;
        public const int NumberLimitFieldMultiTextInput = 500;
        public const int NumberLimitMaxFields = 500;
        public const int NumberLimitMaxConsents = 500;

        // Cấu hình upload file
        public static readonly string[] AllowedExtensions =
        {
            // Documents
            ".pdf", ".doc", ".docx", ".xls", ".xlsx", ".ppt", ".pptx", ".txt",

            // Images
            ".jpg", ".jpeg", ".png", ".gif", ".bmp", ".tiff", ".webp",

            // Compressed
            ".zip", ".rar", ".7z",

            // Others (optional)
            ".csv"
        };

        public static readonly string[] AllowedContentTypes =
        {
            // Documents
            "application/pdf",
            "application/msword",
            "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
            "application/vnd.ms-excel",
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "application/vnd.ms-powerpoint",
            "application/vnd.openxmlformats-officedocument.presentationml.presentation",
            "text/plain",
            "text/csv",

            // Images
            "image/jpeg",
            "image/png",
            "image/gif",
            "image/bmp",
            "image/tiff",
            "image/webp",

            // Compressed
            "application/zip",
            "application/x-7z-compressed",
            "application/vnd.rar"
        };

        // Giới hạn kích thước file (tính bằng byte)
        public const long MaxFileSizeBytes = 1 * 1024 * 1024; // 1 MB

        // Magic bytes (file signature) để xác định loại file thật sự
        /*public static readonly Dictionary<string, byte[]> FileSignatures = new()
        {
            // Documents
            { ".pdf", new byte[] { 0x25, 0x50, 0x44, 0x46 } }, // %PDF
            { ".doc", new byte[] { 0xD0, 0xCF, 0x11, 0xE0 } }, // DOC (OLE)
            { ".xls", new byte[] { 0xD0, 0xCF, 0x11, 0xE0 } }, // XLS (OLE)
            { ".ppt", new byte[] { 0xD0, 0xCF, 0x11, 0xE0 } }, // PPT (OLE)
            { ".docx", new byte[] { 0x50, 0x4B, 0x03, 0x04 } }, // DOCX (ZIP)
            { ".xlsx", new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
            { ".pptx", new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
            { ".txt", new byte[] { 0xEF, 0xBB, 0xBF } }, // UTF-8 BOM (optional)
            { ".csv", new byte[] { 0xEF, 0xBB, 0xBF } },

            // Images
            { ".jpg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".jpeg", new byte[] { 0xFF, 0xD8, 0xFF } },
            { ".png", new byte[] { 0x89, 0x50, 0x4E, 0x47 } },
            { ".gif", new byte[] { 0x47, 0x49, 0x46, 0x38 } },
            { ".bmp", new byte[] { 0x42, 0x4D } },
            { ".tiff", new byte[] { 0x49, 0x49, 0x2A, 0x00 } },
            { ".webp", new byte[] { 0x52, 0x49, 0x46, 0x46 } },

            // Compressed files
            { ".zip", new byte[] { 0x50, 0x4B, 0x03, 0x04 } },
            { ".7z", new byte[] { 0x37, 0x7A, 0xBC, 0xAF, 0x27, 0x1C } },
            { ".rar", new byte[] { 0x52, 0x61, 0x72, 0x21 } }
        };*/

        public static readonly Dictionary<string, List<byte[]>> FileSignatures = new()
{
    [".jpg"] = new()
    {
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE1 },
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE8 }
    },

    [".jpeg"] = new()
    {
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE0 },
        new byte[] { 0xFF, 0xD8, 0xFF, 0xE1 }
    },

    [".png"] = new()
    {
        new byte[] { 0x89, 0x50, 0x4E, 0x47 }
    },

    [".tiff"] = new()
    {
        new byte[] { 0x49, 0x49, 0x2A, 0x00 },
        new byte[] { 0x4D, 0x4D, 0x00, 0x2A }
    },

    [".webp"] = new()
    {
        new byte[] { 0x52, 0x49, 0x46, 0x46 } // RIFF + WEBP check sau
    },

    [".pdf"] = new()
    {
        new byte[] { 0x25, 0x50, 0x44, 0x46 }
    },

    [".zip"] = new()
    {
        new byte[] { 0x50, 0x4B, 0x03, 0x04 }
    }
};
    }
}