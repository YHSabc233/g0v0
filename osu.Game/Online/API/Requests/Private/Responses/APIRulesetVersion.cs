// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Private.Responses
{
    /// <summary>
    /// Version and release information of a custom ruleset registered on a private server.
    /// </summary>
    [Serializable]
    public class APIRulesetVersion
    {
        [JsonProperty("id")]
        public int Id { get; set; }

        [JsonProperty("name")]
        public string Name { get; set; } = string.Empty;

        [JsonProperty("readable")]
        public string ReadableName { get; set; } = string.Empty;

        /// <summary>
        /// The version the server considers the most recent one.
        /// </summary>
        [JsonProperty("latest_version")]
        public string LatestVersion { get; set; } = string.Empty;

        /// <summary>
        /// Mapping of a ruleset version to the MD5 hash of the ruleset assembly released with it.
        /// Used to work out which version is installed locally.
        /// </summary>
        [JsonProperty("versions")]
        public Dictionary<string, string> Versions { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Release link of <see cref="LatestVersion"/>, if the server provides one.
        /// On newer servers this points at the latest ruleset assembly.
        /// </summary>
        [JsonProperty("download_url")]
        public string? DownloadUrl { get; set; }

        /// <summary>
        /// Direct download link of the latest ruleset assembly, if the server provides one.
        /// </summary>
        [JsonProperty("dll_url")]
        public string? DllUrl { get; set; }

        /// <summary>
        /// Download link of the latest resource package (main assembly, localized satellite assemblies and manifest),
        /// if the server provides one.
        /// </summary>
        [JsonProperty("package_url")]
        public string? PackageUrl { get; set; }

        /// <summary>
        /// SHA-256 hash of the latest resource package archive, if the server provides one.
        /// </summary>
        [JsonProperty("package_sha256")]
        public string? PackageSha256 { get; set; }

        /// <summary>
        /// Size in bytes of the latest resource package archive, if the server provides one.
        /// </summary>
        [JsonProperty("package_size")]
        public long? PackageSize { get; set; }
    }
}
