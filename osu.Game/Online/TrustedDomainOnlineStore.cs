// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using osu.Framework.IO.Stores;
using osu.Framework.Logging;
using osu.Game.Configuration;

namespace osu.Game.Online
{
    public sealed class TrustedDomainOnlineStore : OnlineStore
    {
        private readonly OsuConfigManager? configManager;

        public TrustedDomainOnlineStore(OsuConfigManager? configManager = null)
        {
            this.configManager = configManager;
        }

        protected override string GetLookupUrl(string url)
        {
            if (IsAllowedUrl(url, configManager))
                return url;

            Logger.Log(
                $"[TrustedDomainOnlineStore] Blocked external resource lookup: {url}",
                LoggingTarget.Network,
                LogLevel.Important
            );

            return string.Empty;
        }

        /// <summary>
        /// Whether <paramref name="url"/> may be retrieved as an online asset.
        /// </summary>
        /// <param name="url">The absolute URL to check.</param>
        /// <param name="configManager">Provides the custom API host, if configured.</param>
        public static bool IsAllowedUrl(string? url, OsuConfigManager? configManager = null)
        {
            if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || !isWebUri(uri))
                return false;

            string host = uri.IdnHost.TrimEnd('.');
            if (isDomain(host, "ppy.sh") || isDomain(host, "g0v0.top"))
                return true;

            string? customApiUrl = configManager?.Get<string>(OsuSetting.CustomApiUrl)?.Trim();
            if (string.IsNullOrEmpty(customApiUrl))
                return false;

            if (!customApiUrl.StartsWith("http://", StringComparison.OrdinalIgnoreCase) && !customApiUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
                customApiUrl = "https://" + customApiUrl;

            return Uri.TryCreate(customApiUrl, UriKind.Absolute, out var customUri)
                   && isWebUri(customUri)
                   && host.Equals(customUri.IdnHost.TrimEnd('.'), StringComparison.OrdinalIgnoreCase);
        }

        private static bool isWebUri(Uri uri) => (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                                                 && uri.Host.Length > 0 && uri.UserInfo.Length == 0;

        private static bool isDomain(string host, string domain) => host.Equals(domain, StringComparison.OrdinalIgnoreCase)
                                                                    || host.EndsWith("." + domain, StringComparison.OrdinalIgnoreCase);
    }
}
