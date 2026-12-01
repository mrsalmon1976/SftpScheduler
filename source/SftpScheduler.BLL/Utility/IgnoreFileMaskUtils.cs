using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace SftpScheduler.BLL.Utility
{
    /// <summary>
    /// Helper methods for parsing, validating and matching "ignore" file masks, used by download and upload jobs to
    /// skip files (e.g. partial uploads) that should not be transferred.
    /// </summary>
    public static class IgnoreFileMaskUtils
    {
        /// <summary>
        /// The default value applied to new download jobs and to all jobs that existed before the setting was introduced (new upload jobs default to empty).
        /// </summary>
        public const string DefaultIgnoreFileMasks = "*.filepart *.tmp";

        /// <summary>
        /// Multiple masks can be separated by spaces (any whitespace), commas or semi-colons.
        /// </summary>
        private static readonly Regex SeparatorRegex = new Regex(@"[\s,;]+", RegexOptions.Compiled);

        /// <summary>
        /// Characters that are not allowed within a mask (wildcards * and ? are allowed).
        /// </summary>
        public static readonly char[] InvalidMaskChars = { '\\', '/', ':', '"', '<', '>', '|' };

        /// <summary>
        /// Splits the supplied value into individual masks, using space, comma or semi-colon as separators.
        /// Empty entries are removed.
        /// </summary>
        public static IReadOnlyList<string> Parse(string? ignoreFileMasks)
        {
            if (String.IsNullOrWhiteSpace(ignoreFileMasks))
            {
                return Array.Empty<string>();
            }

            return SeparatorRegex.Split(ignoreFileMasks)
                .Where(x => x.Length > 0)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Returns the masks within the supplied value that are invalid.  A blank value is valid.
        /// </summary>
        public static IReadOnlyList<string> GetInvalidMasks(string? ignoreFileMasks)
        {
            return Parse(ignoreFileMasks)
                .Where(mask => mask.IndexOfAny(InvalidMaskChars) >= 0 || mask.Any(Char.IsControl))
                .ToList();
        }

        /// <summary>
        /// Returns the first mask that matches the supplied file name, or null if none match.  Matching is
        /// case-insensitive, with [*] matching zero or more characters and [?] matching exactly one character.
        /// </summary>
        public static string? FindMatchingMask(string fileName, IEnumerable<string> masks)
        {
            foreach (string mask in masks)
            {
                if (IsMatch(fileName, mask))
                {
                    return mask;
                }
            }
            return null;
        }

        /// <summary>
        /// Returns true if the file name matches the supplied wildcard mask (case-insensitive).
        /// </summary>
        public static bool IsMatch(string fileName, string mask)
        {
            if (String.IsNullOrEmpty(mask))
            {
                return false;
            }

            string pattern = "^" + Regex.Escape(mask).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            return Regex.IsMatch(fileName, pattern, RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.CultureInvariant);
        }
    }
}
