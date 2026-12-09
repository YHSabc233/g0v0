// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using NUnit.Framework;
using osu.Framework.Localisation;
using osu.Game.Online.API;

namespace osu.Game.Tests.Online.API
{
    [TestFixture]
    public class ServerErrorResponseTest
    {
        private const string prefix = @"osu.Game.Resources.Localisation.ServerError";

        [Test]
        public void TestParameterisedKey()
        {
            const string body = @"{
                ""error"": ""The following fields are required: ['score', 'beatmap_id']"",
                ""msg_key"": ""fields_missing"",
                ""required"": [""score"", ""beatmap_id""]
            }";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);

            Assert.That(response.Message, Is.EqualTo(@"The following fields are required: ['score', 'beatmap_id']"));
            Assert.That(response.MessageKey, Is.EqualTo(@"fields_missing"));
            Assert.That(response.Argument, Is.EqualTo(@"score, beatmap_id"));

            // the localised string must be keyed by the server's msg_key, and substitute the joined list into {0}.
            LocalisableString expected = new TranslatableString($@"{prefix}:fields_missing", @"The following fields are required: {0}", @"score, beatmap_id");

            Assert.That(response.LocalisedMessage, Is.EqualTo(expected));
            Assert.That(response.LocalisedMessage?.ToString(), Is.EqualTo(@"The following fields are required: score, beatmap_id"));
        }

        [Test]
        public void TestNumericArgument()
        {
            const string body = @"{
                ""error"": ""Invalid TOTP code format. Expected 6-digit code or 8-character backup code."",
                ""msg_key"": ""invalid_totp_format"",
                ""args"": 8
            }";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.Argument, Is.EqualTo(@"8"));
            Assert.That(response.LocalisedMessage?.ToString(), Is.EqualTo(@"Invalid TOTP code format. Expected 6-digit code or 8-character backup code."));
        }

        [Test]
        public void TestOAuthBodyUsesDescription()
        {
            // the token endpoint puts a machine-readable code in `error` and the human-readable text in
            // `error_description`, so the code must not be what the user ends up seeing.
            const string body = @"{
                ""msg_key"": ""invalid_auth_client"",
                ""error"": ""invalid_client"",
                ""error_description"": ""Invalid client credentials"",
                ""hint"": null
            }";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);

            Assert.That(response.Message, Is.EqualTo(@"invalid_client"));
            Assert.That(response.ErrorDescription, Is.EqualTo(@"Invalid client credentials"));
            Assert.That(response.Hint, Is.Null);
            Assert.That(response.DisplayText, Is.EqualTo(@"Invalid client credentials"));

            LocalisableString expected = new TranslatableString($@"{prefix}:invalid_auth_client", @"Invalid client credentials");

            Assert.That(response.LocalisedMessage, Is.EqualTo(expected));
        }

        [Test]
        public void TestOAuthHintIsPreferred()
        {
            const string body = @"{
                ""msg_key"": ""incorrect_signin"",
                ""error"": ""invalid_grant"",
                ""error_description"": ""Incorrect sign-in"",
                ""hint"": ""Your password is incorrect""
            }";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.DisplayText, Is.EqualTo(@"Your password is incorrect"));
        }

        [Test]
        public void TestOAuthEmptyHintIsIgnored()
        {
            const string body = @"{
                ""msg_key"": ""incorrect_signin"",
                ""error"": ""invalid_grant"",
                ""error_description"": ""Incorrect sign-in"",
                ""hint"": """"
            }";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.Hint, Is.Null);
            Assert.That(response.DisplayText, Is.EqualTo(@"Incorrect sign-in"));
        }

        [Test]
        public void TestNullArgumentFallsBackToRequired()
        {
            const string body = @"{
                ""error"": ""The following fields are required: ['score']"",
                ""msg_key"": ""fields_missing"",
                ""args"": null,
                ""required"": [""score""]
            }";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.Argument, Is.EqualTo(@"score"));
        }

        [Test]
        public void TestOAuthBodyWithoutDescriptionFallsBackToCode()
        {
            // some server errors are raised without a hint, leaving only the RFC 6749 code; that is all we can show
            // when the key is unknown, but the localised message must still take over when the key is known.
            const string body = @"{""msg_key"":""some_future_error"",""error"":""invalid_grant""}";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.DisplayText, Is.EqualTo(@"invalid_grant"));
            Assert.That(response.LocalisedMessage, Is.Null);
        }

        [Test]
        public void TestPlainKey()
        {
            const string body = @"{""error"":""User not found"",""msg_key"":""user_not_found""}";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);

            LocalisableString expected = new TranslatableString($@"{prefix}:user_not_found", @"User not found");

            Assert.That(response.LocalisedMessage, Is.EqualTo(expected));
        }

        [Test]
        public void TestFreeTextKeyIsNotLocalised()
        {
            // the server overwrites `error` with arbitrary text for these keys (see RequestError details),
            // so showing a fixed translation would drop information the user needs.
            const string body = @"{""error"":""BBCode 解析失败"",""msg_key"":""invalid_request""}";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.Message, Is.EqualTo(@"BBCode 解析失败"));
            Assert.That(response.LocalisedMessage, Is.Null);
        }

        [Test]
        public void TestUnknownKey()
        {
            // a newer server may send a key this client does not know about.
            const string body = @"{""error"":""Some brand new error"",""msg_key"":""some_future_error""}";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.MessageKey, Is.EqualTo(@"some_future_error"));
            Assert.That(response.LocalisedMessage, Is.Null);
        }

        [Test]
        public void TestMissingKey()
        {
            const string body = @"{""error"":""Not found""}";

            Assert.That(ServerErrorResponse.TryParse(body, out var response), Is.True);
            Assert.That(response.MessageKey, Is.Null);
            Assert.That(response.LocalisedMessage, Is.Null);
        }

        [TestCase(null, false)]
        [TestCase("", false)]
        [TestCase("""{"foo":1}""", false)]
        [TestCase("""{"error":"","msg_key":"not_found"}""", false)]
        [TestCase("""not json {"error":""", false)]
        [TestCase("""
                  "a string"
                  """, false)]
        public void TestNotAnErrorBody(string? response, bool result)
        {
            Assert.That(ServerErrorResponse.TryParse(response, out _), Is.EqualTo(result));
        }
    }
}
