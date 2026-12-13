// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Filesystem operations shared by the installations shown on the manage screen.
    /// </summary>
    public static class ManageFileSystem
    {
        /// <summary>
        /// The total size of every file below <paramref name="directory"/>, in bytes.
        /// </summary>
        public static long DirectorySize(string directory, CancellationToken cancellationToken = default, bool allowPartial = true)
        {
            if (!Directory.Exists(directory))
                return 0;

            long total = 0;

            IEnumerable<string> files;

            try
            {
                files = Directory.EnumerateFiles(directory, @"*", SearchOption.AllDirectories);
            }
            catch (Exception) when (allowPartial)
            {
                return 0;
            }

            try
            {
                foreach (string file in files)
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    try
                    {
                        total += new System.IO.FileInfo(file).Length;
                    }
                    catch (Exception) when (allowPartial)
                    {
                        // Files which disappear mid-scan are simply not counted.
                    }
                }
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (Exception) when (allowPartial)
            {
                // A directory which cannot be fully enumerated contributes what could be read.
            }

            return total;
        }

        /// <summary>
        /// Deletes a directory which must be located below <paramref name="root"/>.
        /// </summary>
        /// <remarks>
        /// The path is resolved and checked before anything is removed, so that a manipulated entry key cannot make the
        /// manage screen delete something outside of the installation it belongs to.
        /// </remarks>
        public static bool DeleteDirectoryUnder(string root, string relative)
        {
            string resolved = ResolvePathUnder(root, relative);

            if (!Directory.Exists(resolved))
                return false;

            Directory.Delete(resolved, true);
            return true;
        }

        internal static string ResolvePathUnder(string root, string relative)
        {
            string path = Path.GetFullPath(root);
            string[] components = relative.Split(new[] { '/', '\\' });

            foreach (string component in components)
            {
                if (component.Length == 0 || component is "." or ".." || component.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || component.Contains(':'))
                    throw new IOException(@"The entry contains an invalid file path.");

                path = Path.Combine(path, component);

                try
                {
                    if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                        throw new IOException(@"The entry path crosses a symbolic link or junction.");
                }
                catch (FileNotFoundException)
                {
                }
                catch (DirectoryNotFoundException)
                {
                }
            }

            return path;
        }

        /// <summary>
        /// Writes <paramref name="source"/> into <paramref name="destination"/>, creating any missing directories.
        /// </summary>
        public static void CopyFile(Stream source, string destination)
        {
            string? directory = Path.GetDirectoryName(destination);

            if (!string.IsNullOrEmpty(directory))
                Directory.CreateDirectory(directory);

            using (var output = File.Create(destination))
                source.CopyTo(output);
        }
    }
}
