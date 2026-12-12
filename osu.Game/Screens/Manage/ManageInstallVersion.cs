// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Gets the client version of an installation, from the version information of its executable.
    /// </summary>
    public static class ManageInstallVersion
    {
        private static readonly string[] executable_names =
        {
            @"g0v0.exe",
            @"osu!.exe",
            @"lazer.exe",
            @"osu!.app",
        };

        /// <summary>
        /// The version of the client which is currently running, or <see langword="null"/> if it could not be determined.
        /// </summary>
        /// <remarks>
        /// The installation of the running client does not need an executable of its own to report a version, as it is the
        /// build which is reading it.
        /// </remarks>
        public static string? GetRunningVersion()
        {
            Assembly assembly = typeof(OsuGameBase).Assembly;

            string? informationalVersion = assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;

            // mirrors OsuGameBase.Version, which is not reachable from here: "2026.1013.0-robin+d934e574..." -> "2026.1013.0-robin".
            if (!string.IsNullOrEmpty(informationalVersion))
                return informationalVersion.Split('+').First();

            return assembly.GetName().Version?.ToString();
        }

        /// <summary>
        /// The client version of the installation at <paramref name="root"/>, or <see langword="null"/> if no
        /// executable with version information could be found.
        /// </summary>
        public static string? GetClientVersion(string root)
        {
            foreach (string name in executable_names)
            {
                string path = Path.Combine(root, name);

                if (!File.Exists(path))
                    continue;

                try
                {
                    var info = FileVersionInfo.GetVersionInfo(path);

                    string? version = info.FileVersion ?? info.ProductVersion;

                    if (!string.IsNullOrWhiteSpace(version))
                        return version.Trim();
                }
                catch (Exception)
                {
                    // Not a PE file (or the platform cannot read version information) - try the next candidate.
                }
            }

            return null;
        }
    }
}
