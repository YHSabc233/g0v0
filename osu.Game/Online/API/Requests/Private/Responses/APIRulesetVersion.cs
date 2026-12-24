// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace osu.Game.Online.API.Requests.Private.Responses
{
    /// <summary>
    /// Metadata of the single ruleset assembly published for a ruleset version.
    /// </summary>
    [Serializable]
    public class APIRulesetVersionFile
    {
        /// <summary>
        /// SHA-256 checksum of the published file.
        /// </summary>
        [JsonProperty("sha256sum")]
        public string Sha256Sum { get; set; } = string.Empty;

        /// <summary>
        /// File name of the published ruleset assembly.
        /// </summary>
        [JsonProperty("filename")]
        public string Filename { get; set; } = string.Empty;

        /// <summary>
        /// Size in bytes of the published file.
        /// </summary>
        [JsonProperty("size")]
        public long Size { get; set; }
    }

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
        /// Mapping of a ruleset version to the SHA-256 checksum of the ruleset assembly released with it.
        /// Used to work out which version is installed locally.
        /// </summary>
        [JsonProperty("versions")]
        public Dictionary<string, string> Versions { get; set; } = new Dictionary<string, string>();

        /// <summary>
        /// Direct download link of <see cref="LatestVersion"/> on the release host, matching <see cref="File"/> when
        /// the server provides file metadata. Older servers may point this at the latest ruleset assembly or a page.
        /// </summary>
        [JsonProperty("download_url")]
        public string? DownloadUrl { get; set; }

        /// <summary>
        /// Direct download link of the latest ruleset assembly on the release host, if the server provides one.
        /// Localized satellite assemblies are embedded in the single DLL.
        /// </summary>
        [JsonProperty("dll_url")]
        public string? DllUrl { get; set; }

        /// <summary>
        /// Metadata of the file published for <see cref="LatestVersion"/>, if the server provides one.
        /// The client verifies the directly downloaded ruleset assembly against its size and SHA-256.
        /// </summary>
        [JsonProperty("file")]
        public APIRulesetVersionFile? File { get; set; }
    }
}
