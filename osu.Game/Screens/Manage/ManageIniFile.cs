// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Reads and rewrites the <c>key = value</c> configuration files used by both osu!stable and g0v0!/lazer.
    /// </summary>
    public static class ManageIniFile
    {
        /// <summary>
        /// A single setting of a configuration file.
        /// </summary>
        public readonly record struct Entry(string Section, string Key, string Value);

        /// <summary>
        /// Reads every setting of the file, in file order.
        /// </summary>
        public static List<Entry> Read(string path)
        {
            var result = new List<Entry>();

            if (!File.Exists(path))
                return result;

            string section = string.Empty;

            foreach (string rawLine in File.ReadAllLines(path))
            {
                string line = rawLine.Trim();

                if (line.Length == 0 || line[0] == ';' || line[0] == '#')
                    continue;

                if (line[0] == '[' && line[^1] == ']')
                {
                    section = line.Substring(1, line.Length - 2).Trim();
                    continue;
                }

                int separator = line.IndexOf('=');

                if (separator <= 0)
                    continue;

                string key = line.Substring(0, separator).Trim();
                string value = line.Substring(separator + 1).Trim();

                if (key.Length == 0)
                    continue;

                result.Add(new Entry(section, key, value));
            }

            return result;
        }

        /// <summary>
        /// Writes a single value back into the file, leaving everything else (including comments, ordering and
        /// encoding) untouched.
        /// </summary>
        public static void WriteValue(string path, string section, string key, string value)
        {
            bool hasBom = hasUtf8Bom(path);
            string text = File.Exists(path) ? readAllText(path) : string.Empty;
            string newline = text.Contains("\r\n") ? "\r\n" : "\n";

            string[] lines = text.Length == 0 ? Array.Empty<string>() : text.Split('\n');

            string currentSection = string.Empty;
            bool replaced = false;
            int insertAt = -1;

            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                string trimmed = line.TrimEnd('\r').Trim();

                if (trimmed.Length > 0 && trimmed[0] == '[' && trimmed[^1] == ']')
                {
                    if (currentSection.Length > 0 && !replaced && insertAt < 0 && string.Equals(currentSection, section, StringComparison.Ordinal))
                        insertAt = i;

                    currentSection = trimmed.Substring(1, trimmed.Length - 2).Trim();
                    continue;
                }

                if (currentSection != section && section.Length > 0)
                    continue;

                int separator = trimmed.IndexOf('=');

                if (separator <= 0)
                    continue;

                if (!string.Equals(trimmed.Substring(0, separator).Trim(), key, StringComparison.Ordinal))
                    continue;

                string prefix = line.Substring(0, line.Length - line.TrimStart().Length);
                lines[i] = $@"{prefix}{key} = {value}";
                replaced = true;
                break;
            }

            if (!replaced)
            {
                var rewritten = new List<string>(lines);

                if (section.Length > 0 && insertAt < 0)
                {
                    // The section does not exist yet, so it is appended (with the new setting) at the end of the file.
                    if (rewritten.Count > 0 && rewritten[^1].TrimEnd('\r').Length > 0)
                        rewritten.Add(string.Empty);

                    rewritten.Add($@"[{section}]");
                    rewritten.Add($@"{key} = {value}");
                }
                else
                {
                    int index = insertAt < 0 ? rewritten.Count : insertAt;

                    if (insertAt < 0 && rewritten.Count > 0 && rewritten[^1].TrimEnd('\r').Length > 0)
                        rewritten.Add(string.Empty);

                    rewritten.Insert(Math.Min(index, rewritten.Count), $@"{key} = {value}");
                }

                lines = rewritten.ToArray();
            }

            File.WriteAllText(path, string.Join(newline, lines), new System.Text.UTF8Encoding(hasBom));
        }

        private static string readAllText(string path)
        {
            using (var stream = File.OpenRead(path))
            using (var reader = new StreamReader(stream, System.Text.Encoding.UTF8, true))
                return reader.ReadToEnd();
        }

        private static bool hasUtf8Bom(string path)
        {
            if (!File.Exists(path))
                return false;

            using (var stream = File.OpenRead(path))
            {
                int first = stream.ReadByte();
                int second = stream.ReadByte();
                int third = stream.ReadByte();

                return first == 0xEF && second == 0xBB && third == 0xBF;
            }
        }
    }
}
