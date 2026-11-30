// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using osu.Framework.Allocation;
using osu.Framework.Audio;
using osu.Framework.IO.Stores;
using osu.Framework.Platform;
using osu.Framework.Threading;
using osu.Game.Database;
using osu.Game.Online.API;
using osu.Game.Online.Multiplayer;
using osu.Game.Online.Spectator;
using osu.Game.Overlays;
using osu.Game.Rulesets;
using osu.Game.Scoring;
using osu.Game.Skinning;

namespace osu.Game.Recording.Export
{
    /// <summary>
    /// Supplies the game services required by ordinary gameplay components in a private export scope.
    /// Network clients and the game remain unloaded; concrete model managers use disposable private storage.
    /// </summary>
    internal sealed partial class OfflineGameplayServices : IDisposable
    {
        private readonly List<IDisposable> resources = new List<IDisposable>();
        private readonly NativeStorage storage = new NativeStorage(Path.Combine(Path.GetTempPath(), $@"g0v0-replay-export-{Guid.NewGuid():N}"));
        private bool disposed;

        public SkinManager Skins { get; }

        public OfflineGameplayServices(DependencyContainer dependencies, GameHost host, IResourceStore<byte[]> bytes, AudioManager audio,
                                       IAPIProvider api, Skin selectedSkin)
        {
            try
            {
                var realm = own(new OfflineRealmAccess(storage));
                var rulesets = own(new AssemblyRulesetStore());
                var scores = new ScoreManager(rulesets, () => throw new NotSupportedException(@"Offline export cannot import beatmaps."), storage, realm, api);
                dependencies.CacheAs(scores);

                Skins = new SkinManager(storage, realm, host, new BorrowedResourceStore<byte[]>(bytes), audio, new Scheduler());
                // Retain the manager's private defaults for disposal. The supplied selected skin belongs to the session.
                foreach (var skin in Skins.AllSources.OfType<Skin>().Append(Skins.DefaultClassicSkin).Distinct())
                    own(skin);

                Skins.CurrentSkinInfo.Value = selectedSkin.SkinInfo.PerformRead(s => s.Detach().ToLiveUnmanaged());
                own(Skins.CurrentSkin.Value);
                Skins.CurrentSkin.Value = selectedSkin;
                dependencies.CacheAs(Skins);

                // MusicController's normal initial state is a silent virtual track, with mod adjustments disabled.
                // Do not load it: loading would bind it to the global beatmap and install music ducking.
                var music = own(new MusicController());
                own(music.CurrentTrack);
                dependencies.CacheAs(music);
                dependencies.CacheAs<SpectatorClient>(own(new OfflineSpectatorClient()));
                dependencies.CacheAs<MultiplayerClient>(own(new OfflineMultiplayerClient()));

                var game = own(new PlaceholderGame());
                dependencies.CacheAs<OsuGameBase>(game);
                dependencies.CacheAs<Framework.Game>(game);
            }
            catch
            {
                try { Dispose(); }
                catch (Exception) { }

                throw;
            }
        }

        private T own<T>(T resource) where T : IDisposable
        {
            resources.Add(resource);
            return resource;
        }

        public void Dispose()
        {
            if (disposed)
                return;

            disposed = true;
            Exception? failure = null;

            for (int i = resources.Count - 1; i >= 0; i--)
            {
                try { resources[i].Dispose(); }
                catch (Exception ex) { failure ??= ex; }
            }

            resources.Clear();

            try { storage.DeleteDirectory(string.Empty); }
            catch (Exception ex) { failure ??= ex; }

            if (failure != null)
                throw new InvalidOperationException(@"Unable to release offline gameplay services.", failure);
        }

        /// <summary>
        /// Satisfies screen and player dependencies without starting a second game or sharing the live one.
        /// </summary>
        private partial class PlaceholderGame : OsuGameBase
        {
        }
    }
}
