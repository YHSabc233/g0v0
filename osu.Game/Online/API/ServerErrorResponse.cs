// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using Newtonsoft.Json.Linq;
using osu.Framework.Localisation;
using osu.Game.Localisation;

namespace osu.Game.Online.API
{
    /// <summary>
    /// The structured error body returned by g0v0-server on a failed request.
    /// </summary>
    /// <remarks>
    /// The server answers with <c>{"error": "...", "msg_key": "...", ...details}</c>: <c>error</c> is an English message
    /// that has already been interpolated, <c>msg_key</c> identifies the error for localisation, and any remaining
    /// top-level properties are the values that were interpolated into the message.
    /// </remarks>
    /// <param name="Message">The server's own (English) message, used verbatim whenever <paramref name="LocalisedMessage"/> is unavailable.</param>
    /// <param name="MessageKey">The <c>msg_key</c>, or <see langword="null"/> if the server did not send one.</param>
    /// <param name="Argument">The single format argument sent alongside the key, if any.</param>
    /// <param name="LocalisedMessage">The message translated into the current language, or <see langword="null"/> if the key is unknown.</param>
    /// <param name="ErrorDescription">The <c>error_description</c> of an OAuth-style body, if any.</param>
    /// <param name="Hint">The <c>hint</c> of an OAuth-style body, if any.</param>
    public readonly record struct ServerErrorResponse(string Message, string? MessageKey, string? Argument, LocalisableString? LocalisedMessage, string? ErrorDescription, string? Hint)
    {
        /// <summary>
        /// The most descriptive text the server sent: <c>hint</c>, then <c>error_description</c>, then <c>error</c>.
        /// </summary>
        /// <remarks>
        /// OAuth-style bodies (the token endpoint) carry a machine-readable code in <c>error</c> — <c>invalid_client</c>,
        /// <c>invalid_grant</c> and friends — and put the human-readable text in <c>error_description</c> / <c>hint</c>,
        /// so <see cref="Message"/> on its own would surface a bare code.
        /// </remarks>
        public string DisplayText => Hint ?? ErrorDescription ?? Message;

        /// <summary>
        /// Parses a response body.
        /// </summary>
        /// <param name="responseString">The raw response body. May be <see langword="null"/> or empty, or not be an error body at all.</param>
        /// <param name="response">The parsed error, only valid if the return value is <see langword="true"/>.</param>
        /// <returns>Whether the body contained a displayable error.</returns>
        public static bool TryParse(string? responseString, out ServerErrorResponse response)
        {
            response = default;

            // cheap bail-out before paying for JSON parsing, matching the behaviour of the upstream client.
            if (string.IsNullOrEmpty(responseString) || !responseString.Contains(@"""error"""))
                return false;

            try
            {
                var body = JObject.Parse(responseString);

                if ((string?)body[@"error"] is not { Length: > 0 } message)
                    return false;

                string? messageKey = (string?)body[@"msg_key"];

                // every parameterised error carries exactly one value: `args`, or the `required` list, which is
                // joined here because the localised string has no way of iterating an array on its own.
                string? argument = body[@"args"] is JToken { Type: not JTokenType.Null } args
                    ? args.ToString()
                    : body[@"required"] is JArray required
                        ? string.Join(@", ", required)
                        : null;

                // an empty `hint` / `error_description` must not win over the other texts in DisplayText.
                response = new ServerErrorResponse(message, messageKey, argument, ServerErrorStrings.TryCreate(messageKey, argument),
                    nullIfEmpty((string?)body[@"error_description"]), nullIfEmpty((string?)body[@"hint"]));
                return true;
            }
            catch
            {
                // not an error body after all (or a malformed one); the caller falls back to the exception it already has.
                return false;
            }
        }

        private static string? nullIfEmpty(string? value) => string.IsNullOrEmpty(value) ? null : value;
    }
}
