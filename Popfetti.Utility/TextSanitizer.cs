// Author: Jinhao Liu (Merchant Portal & Inventory Specialist
#nullable enable
using System.Net;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Popfetti.Utility
{
    public static class TextSanitizer
    {
        /// <summary>
        /// Thoroughly strips HTML tags, inline styles, meta tags, and decodes HTML entities into clean plain text paragraphs.
        /// </summary>
        public static string StripHtml(string? html)
        {
            if (string.IsNullOrWhiteSpace(html))
                return string.Empty;

            // 1. Replace common newline and paragraph break tags with a standard newline
            string text = Regex.Replace(html, @"<(br\s*/?|/p|/div|/li|/tr|/h[1-6])>", "\n", RegexOptions.IgnoreCase);

            // 2. Strip <script> and <style> tags and all their embedded content
            text = Regex.Replace(text, @"<(script|style)[^>]*>[\s\S]*?</\1>", "", RegexOptions.IgnoreCase);

            // 3. Strip all remaining HTML tags (e.g., <meta...>, <span...>, <div>, <em>, etc.)
            text = Regex.Replace(text, @"<[^>]+>", "", RegexOptions.IgnoreCase);

            // 4. Decode HTML entities (&amp; -> &, &nbsp; -> ' ', &#39; -> ', &quot; -> ", &ndash; -> -)
            text = WebUtility.HtmlDecode(text);

            // 5. Replace non-breaking spaces (\u00A0) with standard space characters
            text = text.Replace('\u00A0', ' ');

            // 6. Normalize line endings and remove redundant blank lines, preserving double newlines between paragraphs
            var lines = text.Split(new[] { "\r\n", "\r", "\n" }, StringSplitOptions.None)
                            .Select(l => l.Trim())
                            .Where(l => !string.IsNullOrWhiteSpace(l));

            return string.Join("\n\n", lines).Trim();
        }

        /// <summary>
        /// Normalizes newline- or comma-delimited image URLs into a standardized JSON array string for storage.
        /// </summary>
        public static string? NormalizeDetailImagesToJson(string? input)
        {
            if (string.IsNullOrWhiteSpace(input))
                return null;

            string trimmed = input.Trim();

            // If already formatted as a JSON array, attempt to parse and validate URL entries
            if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
            {
                try
                {
                    var parsed = JsonSerializer.Deserialize<List<string>>(trimmed);
                    if (parsed != null)
                    {
                        var cleanList = parsed
                            .Where(u => !string.IsNullOrWhiteSpace(u))
                            .Select(u => u.Trim().Trim('"', '\'', '[', ']', '\\'))
                            .Where(u => !string.IsNullOrWhiteSpace(u))
                            .Distinct()
                            .ToList();

                        return cleanList.Count > 0 ? JsonSerializer.Serialize(cleanList) : null;
                    }
                }
                catch
                {
                    // If JSON parsing fails, fall back to regex text splitting
                }
            }

            // Split clean URLs by newlines or commas
            var urls = Regex.Split(trimmed, @"[\r\n,]+")
                .Select(u => u.Trim().Trim('"', '\'', '[', ']', '\\'))
                .Where(u => !string.IsNullOrWhiteSpace(u) && (u.StartsWith("http://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("https://", StringComparison.OrdinalIgnoreCase) || u.StartsWith("/images/", StringComparison.OrdinalIgnoreCase)))
                .Distinct()
                .ToList();

            return urls.Count > 0 ? JsonSerializer.Serialize(urls) : null;
        }

        /// <summary>
        /// Unpacks stored JSON array or raw string into plain text URLs (one per line, without JSON brackets or quotes).
        /// </summary>
        public static string FormatDetailImagesToLines(string? detailImages)
        {
            if (string.IsNullOrWhiteSpace(detailImages))
                return string.Empty;

            string trimmed = detailImages.Trim();

            if (trimmed.StartsWith("[") && trimmed.EndsWith("]"))
            {
                try
                {
                    var list = JsonSerializer.Deserialize<List<string>>(trimmed);
                    if (list != null && list.Count > 0)
                    {
                        var clean = list
                            .Where(u => !string.IsNullOrWhiteSpace(u))
                            .Select(u => u.Trim().Trim('"', '\'', '[', ']', '\\'))
                            .Where(u => !string.IsNullOrWhiteSpace(u));
                        return string.Join("\n", clean);
                    }
                }
                catch
                {
                    // Fallback to regex cleanup
                }
            }

            // Fallback: strip brackets and quotes, re-group by commas or newlines
            var fallback = Regex.Split(trimmed.Trim('[', ']'), @"[\r\n,]+")
                .Select(u => u.Trim().Trim('"', '\''))
                .Where(u => !string.IsNullOrWhiteSpace(u));

            return string.Join("\n", fallback);
        }
    }
}
