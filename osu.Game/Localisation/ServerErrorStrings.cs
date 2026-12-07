// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Localisation;

namespace osu.Game.Localisation
{
    /// <summary>
    /// Messages returned by g0v0-server as a <c>msg_key</c>, so that errors raised by the server can be shown
    /// in the user's language instead of the server's English fallback text.
    /// </summary>
    /// <remarks>
    /// The keys mirror <c>ErrorType</c> in g0v0-server's <c>app/models/error.py</c>. Unknown keys (for example when
    /// the server is newer than the client) resolve to <see langword="null"/> and the server's own text is shown.
    /// </remarks>
    public static class ServerErrorStrings
    {
        private const string prefix = @"osu.Game.Resources.Localisation.ServerError";

        /// <summary>
        /// A <see cref="LocalisableString"/> with no value.
        /// </summary>
        /// <remarks>
        /// Using <see langword="null"/> will cause a CS0037 compiling error, since the compiler will
        /// try to convert null into LocalisableString, while the latter is a non-null readonly struct.
        /// </remarks>
        // ReSharper disable once PreferConcreteValueOverDefault
        private static LocalisableString? notLocalised => default;

        /// <summary>
        /// Looks up a server error key.
        /// </summary>
        /// <param name="key">The <c>msg_key</c> sent by the server. May be <see langword="null"/> or empty.</param>
        /// <param name="argument">The single format argument sent alongside the key (<c>args</c>, or a joined <c>required</c> list).</param>
        /// <returns>
        /// The localisable message, or <see langword="null"/> if the key is unknown or must keep the server's text.
        /// </returns>
        public static LocalisableString? TryCreate(string? key, string? argument)
        {
            return key switch
            {
                // These keys are sent together with a free-form details["error"] override on the server, which replaces
                // the canonical message. Localising them would hide that text, so the server's own message is used.
                @"invalid_request" or @"internal_error" or @"score_not_found" or @"user_not_verified" or null or @"" => notLocalised,
                _ => key switch
                {
                    @"account_restricted" => AccountRestricted,
                    @"achievement_not_found" => AchievementNotFound,
                    @"already_in_team" => AlreadyInTeam,
                    @"api_key_not_found" => ApiKeyNotFound,
                    @"audio_file_too_large" => AudioFileTooLarge,
                    @"audio_preview_not_available" => AudioPreviewNotAvailable,
                    @"audio_preview_not_found" => AudioPreviewNotFound,
                    @"auth_code_required" => AuthCodeRequired,
                    @"beatmap_id_mismatch_playlist_item" => BeatmapIdMismatchPlaylistItem,
                    @"beatmap_lookup_args_missing" => BeatmapLookupArgsMissing,
                    @"beatmap_not_found" => BeatmapNotFound,
                    @"beatmapset_has_been_rated" => BeatmapsetHasBeenRated,
                    @"beatmapset_has_not_been_played" => BeatmapsetHasNotBeenPlayed,
                    @"beatmapset_ids_too_many" => BeatmapsetIdsTooMany,
                    @"beatmapset_not_found" => BeatmapsetNotFound,
                    @"beatmapset_rating_forbidden" => BeatmapsetRatingForbidden,
                    @"cannot_add_relationship_to_self" => CannotAddRelationshipToSelf,
                    @"cannot_calculate_difficulty" => CannotCalculateDifficulty,
                    @"cannot_check_relationship_with_self" => CannotCheckRelationshipWithSelf,
                    @"cannot_delete_current_session" => CannotDeleteCurrentSession,
                    @"cannot_delete_current_trusted_device" => CannotDeleteCurrentTrustedDevice,
                    @"cannot_leave_as_team_leader" => CannotLeaveAsTeamLeader,
                    @"channel_not_found" => ChannelNotFound,
                    @"error_processing_image" => ErrorProcessingImage(argument ?? string.Empty),
                    @"failed_connect_osu_servers" => FailedConnectOsuServers,
                    @"fields_missing" => FieldsMissing(argument ?? string.Empty),
                    @"file_empty" => FileEmpty,
                    @"file_size_exceeds_limit" => FileSizeExceedsLimit,
                    @"forbidden" => Forbidden,
                    @"forbidden_not_owner" => ForbiddenNotOwner,
                    @"image_dimensions_exceed_limit" => ImageDimensionsExceedLimit(argument ?? string.Empty),
                    @"incorrect_signin" => IncorrectSignin,
                    @"insufficient_scope" => InsufficientScope,
                    @"internal_error_fetching_audio" => InternalErrorFetchingAudio,
                    @"invalid_api_key" => InvalidApiKey,
                    @"invalid_auth_client" => InvalidAuthClient,
                    @"invalid_auth_code" => InvalidAuthCode,
                    @"invalid_beatmapset_type" => InvalidBeatmapsetType,
                    @"invalid_client_hash" => InvalidClientHash,
                    @"invalid_image_format" => InvalidImageFormat,
                    @"invalid_or_expired_token" => InvalidOrExpiredToken,
                    @"invalid_or_missing_beatmap_hash" => InvalidOrMissingBeatmapHash,
                    @"invalid_password" => InvalidPassword,
                    @"invalid_profile_colour_hex" => InvalidProfileColourHex,
                    @"invalid_profile_order" => InvalidProfileOrder,
                    @"invalid_refresh_token" => InvalidRefreshToken,
                    @"invalid_ruleset_id" => InvalidRulesetId,
                    @"invalid_scope" => InvalidScope,
                    @"invalid_totp_code" => InvalidTotpCode,
                    @"invalid_totp_format" => InvalidTotpFormat(argument ?? string.Empty),
                    @"invalid_totp_or_backup_code" => InvalidTotpOrBackupCode,
                    @"invalid_username" => InvalidUsername,
                    @"invalid_verification_token" => InvalidVerificationToken,
                    @"join_request_already_exists" => JoinRequestAlreadyExists,
                    @"join_request_not_found" => JoinRequestNotFound,
                    @"leader_not_found" => LeaderNotFound,
                    @"leader_not_team_member" => LeaderNotTeamMember,
                    @"max_attempts_reached" => MaxAttemptsReached,
                    @"messaging_restricted" => MessagingRestricted,
                    @"mismatch_scope" => MismatchScope,
                    @"missing_api_key" => MissingApiKey,
                    @"missing_beatmap_id_playlist" => MissingBeatmapIdPlaylist,
                    @"name_already_exists" => NameAlreadyExists,
                    @"no_download_endpoints_available" => NoDownloadEndpointsAvailable,
                    @"no_totp_setup_or_invalid_data" => NoTotpSetupOrInvalidData,
                    @"not_authenticated" => NotAuthenticated,
                    @"not_found" => NotFound,
                    @"not_team_leader" => NotTeamLeader,
                    @"oauth_app_not_found" => OauthAppNotFound,
                    @"password_incorrect" => PasswordIncorrect,
                    @"password_required" => PasswordRequired,
                    @"playlist_empty_on_creation" => PlaylistEmptyOnCreation,
                    @"playlist_item_already_played" => PlaylistItemAlreadyPlayed,
                    @"playlist_item_expired" => PlaylistItemExpired,
                    @"playlist_item_not_found" => PlaylistItemNotFound,
                    @"playlist_not_found" => PlaylistNotFound,
                    @"playlist_win_condition_invalid" => PlaylistWinConditionInvalid,
                    @"redirect_uri_not_allowed" => RedirectUriNotAllowed,
                    @"refresh_token_required" => RefreshTokenRequired,
                    @"relationship_not_found" => RelationshipNotFound,
                    @"relationship_type_mismatch" => RelationshipTypeMismatch,
                    @"replay_file_not_found" => ReplayFileNotFound,
                    @"room_ended_cannot_accept_new" => RoomEndedCannotAcceptNew,
                    @"room_has_ended" => RoomHasEnded,
                    @"room_invalid_password" => RoomInvalidPassword,
                    @"room_not_found" => RoomNotFound,
                    @"room_password_required" => RoomPasswordRequired,
                    @"ruleset_mismatch_playlist_item" => RulesetMismatchPlaylistItem,
                    @"ruleset_version_check_failed" => RulesetVersionCheckFailed,
                    @"scope_not_allowed" => ScopeNotAllowed,
                    @"score_not_pinned" => ScoreNotPinned,
                    @"score_token_not_found" => ScoreTokenNotFound,
                    @"score_token_playlist_item_mismatch" => ScoreTokenPlaylistItemMismatch,
                    @"score_token_room_mismatch" => ScoreTokenRoomMismatch,
                    @"score_token_user_mismatch" => ScoreTokenUserMismatch,
                    @"screenshot_not_found" => ScreenshotNotFound,
                    @"session_fallback_unneeded" => SessionFallbackUnneeded,
                    @"session_not_found" => SessionNotFound,
                    @"short_name_already_exists" => ShortNameAlreadyExists,
                    @"signin_info_required" => SigninInfoRequired,
                    @"tag_not_found" => TagNotFound,
                    @"target_user_not_found" => TargetUserNotFound,
                    @"team_not_found" => TeamNotFound,
                    @"too_many_failed_attempts" => TooManyFailedAttempts,
                    @"totp_already_enabled" => TotpAlreadyEnabled,
                    @"totp_code_required" => TotpCodeRequired,
                    @"totp_not_enabled" => TotpNotEnabled,
                    @"trusted_device_not_found" => TrustedDeviceNotFound,
                    @"unknown" => Unknown,
                    @"user_already_team_member" => UserAlreadyTeamMember,
                    @"user_not_found" => UserNotFound,
                    @"user_not_team_member" => UserNotTeamMember,
                    @"username_exists" => UsernameExists,
                    @"you_are_not_in_channel" => YouAreNotInChannel,
                    @"you_cannot_end_realtime_room_by_api" => YouCannotEndRealtimeRoom,
                    @"you_cannot_end_room" => YouCannotEndRoom,
                    @"you_cannot_join_or_leave_realtime_room_by_api" => YouCannotJoinOrLeaveRealtimeRoomByApi,
                    @"you_cannot_let_others_join_or_remove" => YouCannotLetOthersJoinOrRemove,
                    _ => notLocalised,
                },
            };
        }

        /// <summary>
        /// "Your account is restricted and cannot perform this action."
        /// </summary>
        public static LocalisableString AccountRestricted => new TranslatableString(getKey(@"account_restricted"), @"Your account is restricted and cannot perform this action.");

        /// <summary>
        /// "Achievement not found"
        /// </summary>
        public static LocalisableString AchievementNotFound => new TranslatableString(getKey(@"achievement_not_found"), @"Achievement not found");

        /// <summary>
        /// "You are already in a team"
        /// </summary>
        public static LocalisableString AlreadyInTeam => new TranslatableString(getKey(@"already_in_team"), @"You are already in a team");

        /// <summary>
        /// "API key not found"
        /// </summary>
        public static LocalisableString ApiKeyNotFound => new TranslatableString(getKey(@"api_key_not_found"), @"API key not found");

        /// <summary>
        /// "Audio file too large"
        /// </summary>
        public static LocalisableString AudioFileTooLarge => new TranslatableString(getKey(@"audio_file_too_large"), @"Audio file too large");

        /// <summary>
        /// "Audio preview not available for this beatmapset"
        /// </summary>
        public static LocalisableString AudioPreviewNotAvailable => new TranslatableString(getKey(@"audio_preview_not_available"), @"Audio preview not available for this beatmapset");

        /// <summary>
        /// "Audio preview not found for this beatmapset"
        /// </summary>
        public static LocalisableString AudioPreviewNotFound => new TranslatableString(getKey(@"audio_preview_not_found"), @"Audio preview not found for this beatmapset");

        /// <summary>
        /// "Authorization code required"
        /// </summary>
        public static LocalisableString AuthCodeRequired => new TranslatableString(getKey(@"auth_code_required"), @"Authorization code required");

        /// <summary>
        /// "Beatmap ID mismatch in playlist item"
        /// </summary>
        public static LocalisableString BeatmapIdMismatchPlaylistItem => new TranslatableString(getKey(@"beatmap_id_mismatch_playlist_item"), @"Beatmap ID mismatch in playlist item");

        /// <summary>
        /// "At least one of 'id', 'checksum', or 'filename' must be provided."
        /// </summary>
        public static LocalisableString BeatmapLookupArgsMissing => new TranslatableString(getKey(@"beatmap_lookup_args_missing"), @"At least one of 'id', 'checksum', or 'filename' must be provided.");

        /// <summary>
        /// "Beatmap not found"
        /// </summary>
        public static LocalisableString BeatmapNotFound => new TranslatableString(getKey(@"beatmap_not_found"), @"Beatmap not found");

        /// <summary>
        /// "You've already rated this beatmap set"
        /// </summary>
        public static LocalisableString BeatmapsetHasBeenRated => new TranslatableString(getKey(@"beatmapset_has_been_rated"), @"You've already rated this beatmap set");

        /// <summary>
        /// "You have not played this beatmap set yet"
        /// </summary>
        public static LocalisableString BeatmapsetHasNotBeenPlayed => new TranslatableString(getKey(@"beatmapset_has_not_been_played"), @"You have not played this beatmap set yet");

        /// <summary>
        /// "beatmapset_ids cannot exceed 50 items"
        /// </summary>
        public static LocalisableString BeatmapsetIdsTooMany => new TranslatableString(getKey(@"beatmapset_ids_too_many"), @"beatmapset_ids cannot exceed 50 items");

        /// <summary>
        /// "Beatmapset not found"
        /// </summary>
        public static LocalisableString BeatmapsetNotFound => new TranslatableString(getKey(@"beatmapset_not_found"), @"Beatmapset not found");

        /// <summary>
        /// "User Cannot Rate This Beatmapset"
        /// </summary>
        public static LocalisableString BeatmapsetRatingForbidden => new TranslatableString(getKey(@"beatmapset_rating_forbidden"), @"User Cannot Rate This Beatmapset");

        /// <summary>
        /// "Cannot add relationship to yourself"
        /// </summary>
        public static LocalisableString CannotAddRelationshipToSelf => new TranslatableString(getKey(@"cannot_add_relationship_to_self"), @"Cannot add relationship to yourself");

        /// <summary>
        /// "Cannot calculate difficulty for the specified ruleset"
        /// </summary>
        public static LocalisableString CannotCalculateDifficulty => new TranslatableString(getKey(@"cannot_calculate_difficulty"), @"Cannot calculate difficulty for the specified ruleset");

        /// <summary>
        /// "Cannot check relationship with yourself"
        /// </summary>
        public static LocalisableString CannotCheckRelationshipWithSelf => new TranslatableString(getKey(@"cannot_check_relationship_with_self"), @"Cannot check relationship with yourself");

        /// <summary>
        /// "Cannot delete the current session"
        /// </summary>
        public static LocalisableString CannotDeleteCurrentSession => new TranslatableString(getKey(@"cannot_delete_current_session"), @"Cannot delete the current session");

        /// <summary>
        /// "Cannot delete the current trusted device"
        /// </summary>
        public static LocalisableString CannotDeleteCurrentTrustedDevice => new TranslatableString(getKey(@"cannot_delete_current_trusted_device"), @"Cannot delete the current trusted device");

        /// <summary>
        /// "You cannot leave because you are the team leader"
        /// </summary>
        public static LocalisableString CannotLeaveAsTeamLeader => new TranslatableString(getKey(@"cannot_leave_as_team_leader"), @"You cannot leave because you are the team leader");

        /// <summary>
        /// "Channel not found"
        /// </summary>
        public static LocalisableString ChannelNotFound => new TranslatableString(getKey(@"channel_not_found"), @"Channel not found");

        /// <summary>
        /// "Error processing image: {0}"
        /// </summary>
        public static LocalisableString ErrorProcessingImage(string argument) => new TranslatableString(getKey(@"error_processing_image"), @"Error processing image: {0}", argument);

        /// <summary>
        /// "Failed to connect to osu! servers"
        /// </summary>
        public static LocalisableString FailedConnectOsuServers => new TranslatableString(getKey(@"failed_connect_osu_servers"), @"Failed to connect to osu! servers");

        /// <summary>
        /// "The following fields are required: {0}"
        /// </summary>
        public static LocalisableString FieldsMissing(string argument) => new TranslatableString(getKey(@"fields_missing"), @"The following fields are required: {0}", argument);

        /// <summary>
        /// "File cannot be empty"
        /// </summary>
        public static LocalisableString FileEmpty => new TranslatableString(getKey(@"file_empty"), @"File cannot be empty");

        /// <summary>
        /// "File size exceeds 10MB limit"
        /// </summary>
        public static LocalisableString FileSizeExceedsLimit => new TranslatableString(getKey(@"file_size_exceeds_limit"), @"File size exceeds 10MB limit");

        /// <summary>
        /// "You are not permitted to perform this action"
        /// </summary>
        public static LocalisableString Forbidden => new TranslatableString(getKey(@"forbidden"), @"You are not permitted to perform this action");

        /// <summary>
        /// "Forbidden: Not the owner of this app"
        /// </summary>
        public static LocalisableString ForbiddenNotOwner => new TranslatableString(getKey(@"forbidden_not_owner"), @"Forbidden: Not the owner of this app");

        /// <summary>
        /// "Image size exceeds the limit of {0}"
        /// </summary>
        public static LocalisableString ImageDimensionsExceedLimit(string argument) => new TranslatableString(getKey(@"image_dimensions_exceed_limit"), @"Image size exceeds the limit of {0}", argument);

        /// <summary>
        /// "Incorrect sign-in"
        /// </summary>
        public static LocalisableString IncorrectSignin => new TranslatableString(getKey(@"incorrect_signin"), @"Incorrect sign-in");

        /// <summary>
        /// "Insufficient scope"
        /// </summary>
        public static LocalisableString InsufficientScope => new TranslatableString(getKey(@"insufficient_scope"), @"Insufficient scope");

        /// <summary>
        /// "Internal server error while fetching audio"
        /// </summary>
        public static LocalisableString InternalErrorFetchingAudio => new TranslatableString(getKey(@"internal_error_fetching_audio"), @"Internal server error while fetching audio");

        /// <summary>
        /// "Invalid API key"
        /// </summary>
        public static LocalisableString InvalidApiKey => new TranslatableString(getKey(@"invalid_api_key"), @"Invalid API key");

        /// <summary>
        /// "Invalid client credentials"
        /// </summary>
        public static LocalisableString InvalidAuthClient => new TranslatableString(getKey(@"invalid_auth_client"), @"Invalid client credentials");

        /// <summary>
        /// "Invalid authorization code"
        /// </summary>
        public static LocalisableString InvalidAuthCode => new TranslatableString(getKey(@"invalid_auth_code"), @"Invalid authorization code");

        /// <summary>
        /// "Invalid beatmapset type"
        /// </summary>
        public static LocalisableString InvalidBeatmapsetType => new TranslatableString(getKey(@"invalid_beatmapset_type"), @"Invalid beatmapset type");

        /// <summary>
        /// "invalid client hash"
        /// </summary>
        public static LocalisableString InvalidClientHash => new TranslatableString(getKey(@"invalid_client_hash"), @"invalid client hash");

        /// <summary>
        /// "Invalid image format"
        /// </summary>
        public static LocalisableString InvalidImageFormat => new TranslatableString(getKey(@"invalid_image_format"), @"Invalid image format");

        /// <summary>
        /// "Invalid or expired token"
        /// </summary>
        public static LocalisableString InvalidOrExpiredToken => new TranslatableString(getKey(@"invalid_or_expired_token"), @"Invalid or expired token");

        /// <summary>
        /// "invalid or missing beatmap_hash"
        /// </summary>
        public static LocalisableString InvalidOrMissingBeatmapHash => new TranslatableString(getKey(@"invalid_or_missing_beatmap_hash"), @"invalid or missing beatmap_hash");

        /// <summary>
        /// "Invalid password"
        /// </summary>
        public static LocalisableString InvalidPassword => new TranslatableString(getKey(@"invalid_password"), @"Invalid password");

        /// <summary>
        /// "Invalid profile colour hex value"
        /// </summary>
        public static LocalisableString InvalidProfileColourHex => new TranslatableString(getKey(@"invalid_profile_colour_hex"), @"Invalid profile colour hex value");

        /// <summary>
        /// "Invalid profile order"
        /// </summary>
        public static LocalisableString InvalidProfileOrder => new TranslatableString(getKey(@"invalid_profile_order"), @"Invalid profile order");

        /// <summary>
        /// "Invalid refresh token"
        /// </summary>
        public static LocalisableString InvalidRefreshToken => new TranslatableString(getKey(@"invalid_refresh_token"), @"Invalid refresh token");

        /// <summary>
        /// "Invalid ruleset ID"
        /// </summary>
        public static LocalisableString InvalidRulesetId => new TranslatableString(getKey(@"invalid_ruleset_id"), @"Invalid ruleset ID");

        /// <summary>
        /// "The requested scope is invalid, unknown, or malformed. The client may not request more than one scope at a time."
        /// </summary>
        public static LocalisableString InvalidScope => new TranslatableString(getKey(@"invalid_scope"), @"The requested scope is invalid, unknown, or malformed. The client may not request more than one scope at a time.");

        /// <summary>
        /// "Invalid TOTP code"
        /// </summary>
        public static LocalisableString InvalidTotpCode => new TranslatableString(getKey(@"invalid_totp_code"), @"Invalid TOTP code");

        /// <summary>
        /// "Invalid TOTP code format. Expected 6-digit code or {0}-character backup code."
        /// </summary>
        public static LocalisableString InvalidTotpFormat(string argument) => new TranslatableString(getKey(@"invalid_totp_format"), @"Invalid TOTP code format. Expected 6-digit code or {0}-character backup code.", argument);

        /// <summary>
        /// "Invalid TOTP code or backup code"
        /// </summary>
        public static LocalisableString InvalidTotpOrBackupCode => new TranslatableString(getKey(@"invalid_totp_or_backup_code"), @"Invalid TOTP code or backup code");

        /// <summary>
        /// "Invalid username"
        /// </summary>
        public static LocalisableString InvalidUsername => new TranslatableString(getKey(@"invalid_username"), @"Invalid username");

        /// <summary>
        /// "Invalid or expired verification token"
        /// </summary>
        public static LocalisableString InvalidVerificationToken => new TranslatableString(getKey(@"invalid_verification_token"), @"Invalid or expired verification token");

        /// <summary>
        /// "Join request already exists"
        /// </summary>
        public static LocalisableString JoinRequestAlreadyExists => new TranslatableString(getKey(@"join_request_already_exists"), @"Join request already exists");

        /// <summary>
        /// "Join request not found"
        /// </summary>
        public static LocalisableString JoinRequestNotFound => new TranslatableString(getKey(@"join_request_not_found"), @"Join request not found");

        /// <summary>
        /// "Leader not found"
        /// </summary>
        public static LocalisableString LeaderNotFound => new TranslatableString(getKey(@"leader_not_found"), @"Leader not found");

        /// <summary>
        /// "Leader is not a member of the team"
        /// </summary>
        public static LocalisableString LeaderNotTeamMember => new TranslatableString(getKey(@"leader_not_team_member"), @"Leader is not a member of the team");

        /// <summary>
        /// "You have reached the maximum attempts for this room"
        /// </summary>
        public static LocalisableString MaxAttemptsReached => new TranslatableString(getKey(@"max_attempts_reached"), @"You have reached the maximum attempts for this room");

        /// <summary>
        /// "You are restricted from sending messages."
        /// </summary>
        public static LocalisableString MessagingRestricted => new TranslatableString(getKey(@"messaging_restricted"), @"You are restricted from sending messages.");

        /// <summary>
        /// "The requested scope does not match the client's allowed scopes"
        /// </summary>
        public static LocalisableString MismatchScope => new TranslatableString(getKey(@"mismatch_scope"), @"The requested scope does not match the client's allowed scopes");

        /// <summary>
        /// "Missing API key"
        /// </summary>
        public static LocalisableString MissingApiKey => new TranslatableString(getKey(@"missing_api_key"), @"Missing API key");

        /// <summary>
        /// "beatmap_id is missing for some playlist items"
        /// </summary>
        public static LocalisableString MissingBeatmapIdPlaylist => new TranslatableString(getKey(@"missing_beatmap_id_playlist"), @"beatmap_id is missing for some playlist items");

        /// <summary>
        /// "Name already exists"
        /// </summary>
        public static LocalisableString NameAlreadyExists => new TranslatableString(getKey(@"name_already_exists"), @"Name already exists");

        /// <summary>
        /// "No download endpoints available"
        /// </summary>
        public static LocalisableString NoDownloadEndpointsAvailable => new TranslatableString(getKey(@"no_download_endpoints_available"), @"No download endpoints available");

        /// <summary>
        /// "No TOTP setup in progress or invalid data"
        /// </summary>
        public static LocalisableString NoTotpSetupOrInvalidData => new TranslatableString(getKey(@"no_totp_setup_or_invalid_data"), @"No TOTP setup in progress or invalid data");

        /// <summary>
        /// "Not authenticated"
        /// </summary>
        public static LocalisableString NotAuthenticated => new TranslatableString(getKey(@"not_authenticated"), @"Not authenticated");

        /// <summary>
        /// "Not found"
        /// </summary>
        public static LocalisableString NotFound => new TranslatableString(getKey(@"not_found"), @"Not found");

        /// <summary>
        /// "You are not the team leader"
        /// </summary>
        public static LocalisableString NotTeamLeader => new TranslatableString(getKey(@"not_team_leader"), @"You are not the team leader");

        /// <summary>
        /// "OAuth app not found"
        /// </summary>
        public static LocalisableString OauthAppNotFound => new TranslatableString(getKey(@"oauth_app_not_found"), @"OAuth app not found");

        /// <summary>
        /// "Current password is incorrect"
        /// </summary>
        public static LocalisableString PasswordIncorrect => new TranslatableString(getKey(@"password_incorrect"), @"Current password is incorrect");

        /// <summary>
        /// "Password required"
        /// </summary>
        public static LocalisableString PasswordRequired => new TranslatableString(getKey(@"password_required"), @"Password required");

        /// <summary>
        /// "At least one playlist item is required to create a room"
        /// </summary>
        public static LocalisableString PlaylistEmptyOnCreation => new TranslatableString(getKey(@"playlist_empty_on_creation"), @"At least one playlist item is required to create a room");

        /// <summary>
        /// "Playlist item has already been played"
        /// </summary>
        public static LocalisableString PlaylistItemAlreadyPlayed => new TranslatableString(getKey(@"playlist_item_already_played"), @"Playlist item has already been played");

        /// <summary>
        /// "Playlist item has expired"
        /// </summary>
        public static LocalisableString PlaylistItemExpired => new TranslatableString(getKey(@"playlist_item_expired"), @"Playlist item has expired");

        /// <summary>
        /// "Playlist item not found"
        /// </summary>
        public static LocalisableString PlaylistItemNotFound => new TranslatableString(getKey(@"playlist_item_not_found"), @"Playlist item not found");

        /// <summary>
        /// "Playlist not found"
        /// </summary>
        public static LocalisableString PlaylistNotFound => new TranslatableString(getKey(@"playlist_not_found"), @"Playlist not found");

        /// <summary>
        /// "Invalid win condition for playlist item (maybe freestyle is enabled?)"
        /// </summary>
        public static LocalisableString PlaylistWinConditionInvalid => new TranslatableString(getKey(@"playlist_win_condition_invalid"), @"Invalid win condition for playlist item (maybe freestyle is enabled?)");

        /// <summary>
        /// "Redirect URI not allowed for this client"
        /// </summary>
        public static LocalisableString RedirectUriNotAllowed => new TranslatableString(getKey(@"redirect_uri_not_allowed"), @"Redirect URI not allowed for this client");

        /// <summary>
        /// "Refresh token required"
        /// </summary>
        public static LocalisableString RefreshTokenRequired => new TranslatableString(getKey(@"refresh_token_required"), @"Refresh token required");

        /// <summary>
        /// "Relationship not found"
        /// </summary>
        public static LocalisableString RelationshipNotFound => new TranslatableString(getKey(@"relationship_not_found"), @"Relationship not found");

        /// <summary>
        /// "Relationship type mismatch"
        /// </summary>
        public static LocalisableString RelationshipTypeMismatch => new TranslatableString(getKey(@"relationship_type_mismatch"), @"Relationship type mismatch");

        /// <summary>
        /// "Replay file not found"
        /// </summary>
        public static LocalisableString ReplayFileNotFound => new TranslatableString(getKey(@"replay_file_not_found"), @"Replay file not found");

        /// <summary>
        /// "Room has ended and cannot accept new participants"
        /// </summary>
        public static LocalisableString RoomEndedCannotAcceptNew => new TranslatableString(getKey(@"room_ended_cannot_accept_new"), @"Room has ended and cannot accept new participants");

        /// <summary>
        /// "Room has ended"
        /// </summary>
        public static LocalisableString RoomHasEnded => new TranslatableString(getKey(@"room_has_ended"), @"Room has ended");

        /// <summary>
        /// "Invalid password"
        /// </summary>
        public static LocalisableString RoomInvalidPassword => new TranslatableString(getKey(@"room_invalid_password"), @"Invalid password");

        /// <summary>
        /// "Room not found"
        /// </summary>
        public static LocalisableString RoomNotFound => new TranslatableString(getKey(@"room_not_found"), @"Room not found");

        /// <summary>
        /// "Password required"
        /// </summary>
        public static LocalisableString RoomPasswordRequired => new TranslatableString(getKey(@"room_password_required"), @"Password required");

        /// <summary>
        /// "Ruleset mismatch in playlist item"
        /// </summary>
        public static LocalisableString RulesetMismatchPlaylistItem => new TranslatableString(getKey(@"ruleset_mismatch_playlist_item"), @"Ruleset mismatch in playlist item");

        /// <summary>
        /// "Ruleset version check failed"
        /// </summary>
        public static LocalisableString RulesetVersionCheckFailed => new TranslatableString(getKey(@"ruleset_version_check_failed"), @"Ruleset version check failed");

        /// <summary>
        /// "Scope not allowed for this method"
        /// </summary>
        public static LocalisableString ScopeNotAllowed => new TranslatableString(getKey(@"scope_not_allowed"), @"Scope not allowed for this method");

        /// <summary>
        /// "Score is not pinned"
        /// </summary>
        public static LocalisableString ScoreNotPinned => new TranslatableString(getKey(@"score_not_pinned"), @"Score is not pinned");

        /// <summary>
        /// "Score token not found"
        /// </summary>
        public static LocalisableString ScoreTokenNotFound => new TranslatableString(getKey(@"score_token_not_found"), @"Score token not found");

        /// <summary>
        /// "Score token playlist item mismatch"
        /// </summary>
        public static LocalisableString ScoreTokenPlaylistItemMismatch => new TranslatableString(getKey(@"score_token_playlist_item_mismatch"), @"Score token playlist item mismatch");

        /// <summary>
        /// "Score token room mismatch"
        /// </summary>
        public static LocalisableString ScoreTokenRoomMismatch => new TranslatableString(getKey(@"score_token_room_mismatch"), @"Score token room mismatch");

        /// <summary>
        /// "Score token user mismatch"
        /// </summary>
        public static LocalisableString ScoreTokenUserMismatch => new TranslatableString(getKey(@"score_token_user_mismatch"), @"Score token user mismatch");

        /// <summary>
        /// "Screenshot not found"
        /// </summary>
        public static LocalisableString ScreenshotNotFound => new TranslatableString(getKey(@"screenshot_not_found"), @"Screenshot not found");

        /// <summary>
        /// "Fallback is unnecessary for the current session"
        /// </summary>
        public static LocalisableString SessionFallbackUnneeded => new TranslatableString(getKey(@"session_fallback_unneeded"), @"Fallback is unnecessary for the current session");

        /// <summary>
        /// "Session not found"
        /// </summary>
        public static LocalisableString SessionNotFound => new TranslatableString(getKey(@"session_not_found"), @"Session not found");

        /// <summary>
        /// "Short name already exists"
        /// </summary>
        public static LocalisableString ShortNameAlreadyExists => new TranslatableString(getKey(@"short_name_already_exists"), @"Short name already exists");

        /// <summary>
        /// "Username and password required"
        /// </summary>
        public static LocalisableString SigninInfoRequired => new TranslatableString(getKey(@"signin_info_required"), @"Username and password required");

        /// <summary>
        /// "Tag not found"
        /// </summary>
        public static LocalisableString TagNotFound => new TranslatableString(getKey(@"tag_not_found"), @"Tag not found");

        /// <summary>
        /// "Target user not found"
        /// </summary>
        public static LocalisableString TargetUserNotFound => new TranslatableString(getKey(@"target_user_not_found"), @"Target user not found");

        /// <summary>
        /// "Team not found"
        /// </summary>
        public static LocalisableString TeamNotFound => new TranslatableString(getKey(@"team_not_found"), @"Team not found");

        /// <summary>
        /// "Too many failed attempts. Please start over."
        /// </summary>
        public static LocalisableString TooManyFailedAttempts => new TranslatableString(getKey(@"too_many_failed_attempts"), @"Too many failed attempts. Please start over.");

        /// <summary>
        /// "TOTP is already enabled for this user"
        /// </summary>
        public static LocalisableString TotpAlreadyEnabled => new TranslatableString(getKey(@"totp_already_enabled"), @"TOTP is already enabled for this user");

        /// <summary>
        /// "TOTP code is required. Please provide 6-digit code or backup code."
        /// </summary>
        public static LocalisableString TotpCodeRequired => new TranslatableString(getKey(@"totp_code_required"), @"TOTP code is required. Please provide 6-digit code or backup code.");

        /// <summary>
        /// "TOTP is not enabled for this user"
        /// </summary>
        public static LocalisableString TotpNotEnabled => new TranslatableString(getKey(@"totp_not_enabled"), @"TOTP is not enabled for this user");

        /// <summary>
        /// "Trusted device not found"
        /// </summary>
        public static LocalisableString TrustedDeviceNotFound => new TranslatableString(getKey(@"trusted_device_not_found"), @"Trusted device not found");

        /// <summary>
        /// "Something bad has happened, please try again later."
        /// </summary>
        public static LocalisableString Unknown => new TranslatableString(getKey(@"unknown"), @"Something bad has happened, please try again later.");

        /// <summary>
        /// "User is already a member of the team"
        /// </summary>
        public static LocalisableString UserAlreadyTeamMember => new TranslatableString(getKey(@"user_already_team_member"), @"User is already a member of the team");

        /// <summary>
        /// "User not found"
        /// </summary>
        public static LocalisableString UserNotFound => new TranslatableString(getKey(@"user_not_found"), @"User not found");

        /// <summary>
        /// "User is not a member of the team"
        /// </summary>
        public static LocalisableString UserNotTeamMember => new TranslatableString(getKey(@"user_not_team_member"), @"User is not a member of the team");

        /// <summary>
        /// "Username Exists"
        /// </summary>
        public static LocalisableString UsernameExists => new TranslatableString(getKey(@"username_exists"), @"Username Exists");

        /// <summary>
        /// "You are not in this channel"
        /// </summary>
        public static LocalisableString YouAreNotInChannel => new TranslatableString(getKey(@"you_are_not_in_channel"), @"You are not in this channel");

        /// <summary>
        /// "You cannot end a realtime room by API"
        /// </summary>
        public static LocalisableString YouCannotEndRealtimeRoom => new TranslatableString(getKey(@"you_cannot_end_realtime_room_by_api"), @"You cannot end a realtime room by API");

        /// <summary>
        /// "You cannot end this room"
        /// </summary>
        public static LocalisableString YouCannotEndRoom => new TranslatableString(getKey(@"you_cannot_end_room"), @"You cannot end this room");

        /// <summary>
        /// "You cannot join or leave a realtime room by API"
        /// </summary>
        public static LocalisableString YouCannotJoinOrLeaveRealtimeRoomByApi => new TranslatableString(getKey(@"you_cannot_join_or_leave_realtime_room_by_api"), @"You cannot join or leave a realtime room by API");

        /// <summary>
        /// "You cannot let others join or remove from this room"
        /// </summary>
        public static LocalisableString YouCannotLetOthersJoinOrRemove => new TranslatableString(getKey(@"you_cannot_let_others_join_or_remove"), @"You cannot let others join or remove from this room");

        private static string getKey(string key) => $@"{prefix}:{key}";
    }
}
