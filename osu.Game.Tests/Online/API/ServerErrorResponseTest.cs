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
