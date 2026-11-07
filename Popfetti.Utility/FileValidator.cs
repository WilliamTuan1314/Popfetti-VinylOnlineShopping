// Author: Jinhao Liu (Merchant Portal & Inventory Specialist
using System.IO;

namespace Popfetti.Utility
{
    public static class FileValidator
    {
        /// <summary>
        /// Validates that the stream begins with a genuine image header (JPEG, PNG, or WEBP).
        /// Protects against malicious files disguised as images.
        /// </summary>
        public static bool IsValidImageMagicNumber(Stream stream, out string extension)
        {
            extension = string.Empty;
            if (stream == null || stream.Length < 12) return false;

            byte[] header = new byte[12];
            long originalPos = stream.Position;
            stream.Position = 0;
            int read = stream.Read(header, 0, 12);
            stream.Position = originalPos;

            if (read < 12) return false;

            // JPEG / JPG: FF D8 FF
            if (header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF)
            {
                extension = ".jpg";
                return true;
            }

            // PNG: 89 50 4E 47 0D 0A 1A 0A
            if (header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A)
            {
                extension = ".png";
                return true;
            }

            // WEBP: RIFF....WEBP (52 49 46 46 .... 57 45 42 50)
            if (header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50)
            {
                extension = ".webp";
                return true;
            }

            return false;
        }
    }
}
