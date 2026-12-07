// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using System;
using System.Net;
using osu.Framework.Localisation;

namespace osu.Game.Online.API
{
    public class APIException : InvalidOperationException
    {
        public HttpStatusCode? StatusCode { get; }

        /// <summary>
        /// The message to show to the user, translated into the current language when the server sent a key we know about.
        /// Falls back to <see langword="null"/>, in which case <see cref="Exception.Message"/> (the server's own text) should be used.
        /// </summary>
        public LocalisableString? LocalisedMessage { get; }

        public APIException(string message, Exception? innerException, HttpStatusCode? statusCode = null, LocalisableString? localisedMessage = null)
            : base(message, innerException)
        {
            StatusCode = statusCode;
            LocalisedMessage = localisedMessage;
        }
    }
}
