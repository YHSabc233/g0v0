// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Extensions;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Graphics.Shapes;
using osu.Framework.Graphics.Sprites;
using osu.Framework.Localisation;
using osu.Framework.Platform;
using osu.Game.Database;
using osu.Game.Extensions;
using osu.Game.Graphics.UserInterface;
using osu.Game.Graphics.UserInterfaceV2;
using osu.Game.IO;
using osu.Game.Localisation;
using osu.Game.Overlays;
using osu.Game.Overlays.Dialog;
using osu.Game.Overlays.Notifications;
using osu.Game.Utils;
using osuTK;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// One half of the manage screen: the installation displayed there, and everything that can be done to it.
    /// </summary>
    /// <remarks>
    /// Both panes are entirely independent: each reads its own installation on a background thread, shows its own
    /// loading state, and can be pointed at a different installation without disturbing the other one.
    /// </remarks>
    public partial class ManagePane : CompositeDrawable, IManageEntryActions
    {
        public const float SEARCH_HEIGHT = 36;

        private const int max_export_name_length = 120;

        public readonly ManagePaneHeader Header;

        /// <summary>
        /// Fired whenever the entries shown by the pane, or the installation they come from, change.
        /// </summary>
        public event Action? ContentChanged;

        public bool IsReady { get; private set; }

        /// <summary>
        /// Fired with a short message describing the outcome of an operation performed by the pane.
        /// </summary>
        public event Action<LocalisableString>? StatusReported;

        public ManageContentType Content => content;

        public ManageInstance? Instance => Header.Instance.Value;

        /// <summary>
        /// The other half of the screen, which must never display the same installation as this one.
        /// </summary>
        /// <remarks>
        /// Two panes showing the same directory would open its database twice, and realm refuses a second connection with
        /// different access to a database which is already open in the process.
        /// </remarks>
        public ManagePane? Sibling { get; set; }

        /// <summary>
        /// What the running client knows about itself, which is needed to display its own installation.
        /// </summary>
        public ManageInstanceEnvironment Environment => environment;

        /// <summary>
        /// The rows on the current page.
        /// </summary>
        public IReadOnlyList<ManageEntryRow> Rows => list.Rows;
        internal IReadOnlyList<ManageContentList.Item> Items => list.Items;

        /// <summary>
        /// The keys of the entries the user ticked.
        /// </summary>
        public IEnumerable<string> SelectedKeys => list.SelectedKeys;

        internal IEnumerable<string> DeletableSelectedKeys => SelectedKeys.Where(key => entries.TryGetValue(key, out object? entry) && entry is not ManageSkinEntry { BuiltIn: true });

        private readonly Box background;
        private readonly Container viewHolder;
        private readonly ManageContentList list;
        private readonly ManageStatisticsView statistics;
        private readonly Container emptyState;
        private readonly ManagePaneLoadingOverlay loading;
        private SearchTextBox search = null!;
        private readonly Drawable listArea;

        private readonly Dictionary<string, object> entries = new Dictionary<string, object>();

        private Drawable? currentView;
        private ManageContentType content = ManageContentType.Statistics;
        private ManageInstanceEnvironment environment;
        private CancellationTokenSource? loadCancellation;
        private bool revertingInstance;
        private bool disposed;

        private Storage exportStorage = null!;
        private GameHost gameHost = null!;

        [Resolved(canBeNull: true)]
        private IDialogOverlay? dialogs { get; set; }

        [Resolved(canBeNull: true)]
        private INotificationOverlay? notifications { get; set; }

        [Resolved(canBeNull: true)]
        private RealmAccess? realmAccess { get; set; }

        public ManagePane()
        {
            RelativeSizeAxes = Axes.Both;

            statistics = new ManageStatisticsView();
            emptyState = new Container { RelativeSizeAxes = Axes.Both };
            list = new ManageContentList();
            list.SelectionChanged += () => ContentChanged?.Invoke();
            listArea = createListArea();

            AddInternal(background = new Box
            {
                RelativeSizeAxes = Axes.Both,
            });

            AddInternal(new GridContainer
            {
                RelativeSizeAxes = Axes.Both,
                RowDimensions = new[]
                {
                    new Dimension(GridSizeMode.Absolute, ManagePaneHeader.HEIGHT),
                    new Dimension(),
                },
                Content = new[]
                {
                    new Drawable?[] { Header = new ManagePaneHeader() },
                    new Drawable?[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Children = new Drawable[]
                            {
                                viewHolder = new Container { RelativeSizeAxes = Axes.Both },
                                loading = new ManagePaneLoadingOverlay { RelativeSizeAxes = Axes.Both },
                            },
                        },
                    },
                },
            });
        }

        [BackgroundDependencyLoader]
        private void load(OverlayColourProvider colours, Storage storage, GameHost gameHost)
        {
            this.gameHost = gameHost;

            exportStorage = (storage as OsuStorage)?.GetExportStorage() ?? storage.GetStorageForDirectory(@"exports");

            background.Colour = colours.Background5;
            loading.DimColour = colours.Background6;

            environment = new ManageInstanceEnvironment
            {
                RunningPath = storage.GetFullPath(string.Empty),
                RunningRealm = realmAccess,
            };

            Header.Environment = environment;

            // the installations the user may pick are known by now, so the empty state can offer the running one as well.
            emptyState.Add(createEmptyStateContent());

            Header.Instance.BindValueChanged(instanceChanged, true);
            Header.RefreshRequested += reload;
            Header.OpenRequested += openDirectory;
            Header.CloseRequested += () => Header.Instance.Value = null;

            search.Current.BindValueChanged(term => list.Search(term.NewValue));
        }

        private Drawable createListArea()
        {
            return new GridContainer
            {
                RelativeSizeAxes = Axes.Both,
                RowDimensions = new[]
                {
                    new Dimension(GridSizeMode.Absolute, SEARCH_HEIGHT),
                    new Dimension(),
                },
                Content = new[]
                {
                    new Drawable?[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding { Horizontal = 10, Vertical = 4 },
                            Child = new GridContainer
                            {
                                RelativeSizeAxes = Axes.Both,
                                ColumnDimensions = new[]
                                {
                                    new Dimension(),
                                    new Dimension(GridSizeMode.AutoSize),
                                },
                                Content = new[]
                                {
                                    new Drawable?[]
                                    {
                                        search = new SearchTextBox
                                        {
                                            RelativeSizeAxes = Axes.Both,
                                            Height = 1,
                                            PlaceholderText = ManageScreenStrings.SearchPlaceholder,
                                        },
                                        new Container
                                        {
                                            RelativeSizeAxes = Axes.Y,
                                            AutoSizeAxes = Axes.X,
                                            Padding = new MarginPadding { Left = 4 },
                                            Child = new IconButton
                                            {
                                                Anchor = Anchor.CentreRight,
                                                Origin = Anchor.CentreRight,
                                                Size = new Vector2(ManageEntryRow.BUTTON_SIZE),
                                                IconScale = new Vector2(0.7f),
                                                Icon = FontAwesome.Regular.CheckSquare,
                                                TooltipText = ManageScreenStrings.SelectAll,
                                                Action = toggleSelectAll,
                                            },
                                        },
                                    },
                                },
                            },
                        },
                    },
                    new Drawable?[]
                    {
                        new Container
                        {
                            RelativeSizeAxes = Axes.Both,
                            Padding = new MarginPadding
                            {
                                Left = 10,
                                Right = 10,
                                Bottom = 10,
                            },
                            Child = list,
                        },
                    },
                },
            };
        }

        private Drawable createEmptyStateContent()
        {
            var buttons = new FillFlowContainer
            {
                Anchor = Anchor.TopCentre,
                Origin = Anchor.TopCentre,
                AutoSizeAxes = Axes.Both,
                Direction = FillDirection.Horizontal,
                Spacing = new Vector2(8, 0),
                Children = new Drawable[]
                {
                    new RoundedButton
                    {
                        Text = ManageScreenStrings.SelectInstance,
                        Size = new Vector2(200, 40),
                        Action = () => Header.ShowInstancePicker(),
                    },
                },
            };

            if (environment.CanOpenRunning)
            {
                buttons.Add(new RoundedButton
                {
                    Text = ManageScreenStrings.OpenCurrentInstance,
                    Size = new Vector2(200, 40),
                    Action = openRunningInstance,
                });
            }

            return new FillFlowContainer
            {
                Anchor = Anchor.Centre,
                Origin = Anchor.Centre,
                AutoSizeAxes = Axes.Both,
                Direction = FillDirection.Vertical,
                Spacing = new Vector2(0, 16),
                Children = new Drawable[]
                {
                    new ManageRowText(dim: true, fill: false)
                    {
                        Anchor = Anchor.TopCentre,
                        Origin = Anchor.TopCentre,
                        Text = ManageScreenStrings.EmptyStateDescription,
                    },
                    buttons,
                },
            };
        }

        /// <summary>
        /// Displays the installation of the running client, which is the only one whose database is already open.
        /// </summary>
        private void openRunningInstance()
        {
            if (environment.RunningPath is not { } path)
                return;

            ManageInstance? instance = ManageInstance.Create(ManageInstanceKind.Lazer, path, out ManageInstanceValidationError error, environment);

            if (instance == null)
            {
                notifications?.Post(new SimpleErrorNotification { Text = ManageInstance.DescribeError(error) });
                StatusReported?.Invoke(ManageInstance.DescribeError(error));
                return;
            }

            Header.Instance.Value = instance;
        }

        /// <summary>
        /// Switches the category shown by this pane.
        /// </summary>
        public void SetContent(ManageContentType newContent)
        {
            if (content == newContent)
                return;

            content = newContent;
            reload();
        }

        /// <summary>
        /// Re-reads the installation.
        /// </summary>
        public void Refresh() => reload();

        /// <summary>
        /// The identity an entry is matched by when the two sides are compared, or <see langword="null"/> when it has none.
        /// </summary>
        public string? GetIdentity(string key) => entries.TryGetValue(key, out object? entry) ? ManageTransferIdentity.Get(content, entry) : null;

        internal object GetEntry(string key) => entries[key];

        /// <summary>
        /// Builds the item which transfers or exports a single entry.
        /// </summary>
        public async Task<ManageTransferItem?> CreateTransferItemAsync(string key, CancellationToken cancellationToken)
        {
            ManageInstance? instance = Instance;

            if (instance == null || !entries.TryGetValue(key, out object? entry))
                return null;

            switch (entry)
            {
                case ManageBeatmapSetEntry set:
                    return ManageTransferItem.ForBeatmapSet(set, await instance.GetFilesAsync(ManageContentType.Beatmaps, set.Key, cancellationToken).ConfigureAwait(true));

                case ManageSkinEntry skin:
                    return ManageTransferItem.ForSkin(skin, await instance.GetFilesAsync(ManageContentType.Skins, skin.Key, cancellationToken).ConfigureAwait(true));

                case ManageCollectionEntry collection:
                    return ManageTransferItem.ForCollection(collection);

                case ManageScoreEntry score:
                    return ManageTransferItem.ForScore(score, await instance.GetFilesAsync(ManageContentType.Replays, score.Key, cancellationToken).ConfigureAwait(true));

                case ManageRulesetEntry ruleset:
                    return ManageTransferItem.ForRuleset(ruleset, await instance.GetFilesAsync(ManageContentType.Rulesets, ruleset.Key, cancellationToken).ConfigureAwait(true));

                default:
                    return null;
            }
        }

        /// <summary>
        /// Shows or hides the loading state which covers this pane's content.
        /// </summary>
        public void SetBusy(bool busy) => loading.SetBusy(busy);

        private void instanceChanged(ValueChangedEvent<ManageInstance?> change)
        {
            if (disposed)
                return;

            // the same installation cannot be opened on both sides: the second connection to its database would be rejected
            // by realm once either side needs to write to it.
            if (!revertingInstance && change.NewValue != null && Sibling?.Instance is { } other && ManageInstance.IsSameDirectory(other.Path, change.NewValue.Path))
            {
                revertingInstance = true;

                try
                {
                    // going back to the previous instance disposes the rejected one, as it never became owned by the pane.
                    Header.Instance.Value = change.OldValue;
                }
                finally
                {
                    revertingInstance = false;
                }

                StatusReported?.Invoke(ManageScreenStrings.InstanceAlreadyOpen);
                return;
            }

            if (change.OldValue != null && !ReferenceEquals(change.OldValue, change.NewValue))
                change.OldValue.Dispose();

            reload();
        }

        private void openDirectory()
        {
            string? path = Instance?.Path;

            if (!string.IsNullOrEmpty(path) && Directory.Exists(path))
                gameHost.OpenFileExternally(path);
        }

        private void reload()
        {
            IsReady = false;
            cancelLoad();

            var cancellation = new CancellationTokenSource();
            loadCancellation = cancellation;

            entries.Clear();
            list.EmptyContentText = default;
            list.SetItems(Array.Empty<ManageContentList.Item>());
            list.SetLoading(true);
            statistics.Display(null);

            updateView();

            ManageInstance? instance = Instance;

            if (instance == null)
            {
                list.SetLoading(false);
                SetBusy(false);
                ContentChanged?.Invoke();
                return;
            }

            SetBusy(true);

            if (content == ManageContentType.Statistics)
                loadStatistics(instance, cancellation);
            else
                loadEntries(instance, cancellation);

            ContentChanged?.Invoke();
        }

        private async void loadStatistics(ManageInstance instance, CancellationTokenSource cancellation)
        {
            var progress = new Progress<ManageStatistics>(result =>
            {
                if (loadCancellation == cancellation)
                    statistics.Display(result);
            });

            try
            {
                ManageStatistics result = await instance.LoadStatisticsAsync(progress, cancellation.Token).ConfigureAwait(true);

                if (loadCancellation == cancellation)
                    statistics.Display(result);
            }
            catch (OperationCanceledException)
            {
                // the pane was pointed somewhere else while the scan was running.
            }
            catch (Exception e)
            {
                reportFailure(e);
            }
            finally
            {
                if (loadCancellation == cancellation)
                {
                    SetBusy(false);
                    ContentChanged?.Invoke();
                }
            }
        }

        private async void loadEntries(ManageInstance instance, CancellationTokenSource cancellation)
        {
            try
            {
                IReadOnlyList<object> loaded = await instance.LoadAsync(content, cancellation.Token).ConfigureAwait(true);

                if (loadCancellation != cancellation)
                    return;

                applyEntries(loaded);
                IsReady = true;
            }
            catch (OperationCanceledException)
            {
                // the pane was pointed somewhere else while the list was being read.
            }
            catch (Exception e)
            {
                if (loadCancellation == cancellation)
                    reportFailure(e);
            }
            finally
            {
                if (loadCancellation == cancellation)
                {
                    list.SetLoading(false);
                    SetBusy(false);
                    ContentChanged?.Invoke();
                }
            }
        }

        private void applyEntries(IReadOnlyList<object> loaded)
        {
            entries.Clear();

            var items = new List<ManageContentList.Item>(loaded.Count);

            foreach (object entry in loaded)
            {
                var item = describeEntry(entry);
                entries[item.Key] = entry;
                items.Add(item);
            }

            list.EmptyContentText = ManageScreenStrings.NoContent(content.GetLocalisableDescription());
            list.SetItems(items);
        }

        private ManageContentList.Item describeEntry(object entry)
        {
            var (key, name, searchText, selectable) = entry switch
            {
                ManageBeatmapSetEntry set => (set.Key, string.IsNullOrEmpty(set.Artist) ? set.Title : $@"{set.Artist} - {set.Title}", set.SearchText, true),
                ManageSkinEntry skin => (skin.Key, skin.Name, skin.SearchText, !skin.BuiltIn),
                ManageCollectionEntry collection => (collection.Key, collection.Name, collection.SearchText, true),
                ManageScoreEntry score => (score.Key, $@"{score.Player} - {score.BeatmapDescription}", score.SearchText, true),
                ManageRulesetEntry ruleset => (ruleset.Key, ruleset.Name, ruleset.SearchText, false),
                ManageSettingEntry setting => (setting.Key, setting.Key, setting.SearchText, false),
                _ => throw new ArgumentOutOfRangeException(nameof(entry)),
            };

            return new ManageContentList.Item(key, name, searchText, () => createRow(entry), selectable);
        }

        private ManageEntryRow createRow(object entry) => entry switch
        {
            ManageBeatmapSetEntry set => new ManageBeatmapSetRow(set, this, Instance?.SupportsDifficultyVisibility == true),
            ManageSkinEntry skin => new ManageSkinRow(skin, this),
            ManageCollectionEntry collection => new ManageCollectionRow(collection, this),
            ManageScoreEntry score => new ManageScoreRow(score, this),
            ManageRulesetEntry ruleset => new ManageRulesetRow(ruleset, this),
            ManageSettingEntry setting => new ManageSettingRow(setting, this),
            _ => throw new ArgumentOutOfRangeException(nameof(entry), entry, null),
        };

        private void updateView()
        {
            Drawable view;

            if (Instance == null)
                view = emptyState;
            else if (content == ManageContentType.Statistics)
                view = statistics;
            else
                view = listArea;

            if (currentView == view)
                return;

            currentView = view;
            viewHolder.Clear(false);
            viewHolder.Add(view);
        }

        private void cancelLoad()
        {
            loadCancellation?.Cancel();
            loadCancellation = null;
        }

        private void toggleSelectAll() => list.ToggleSelectMatches();

        private ManageEntryRow? findRow(string key) => list.Rows.FirstOrDefault(r => r.Key == key);

        private void reportFailure(Exception exception)
        {
            notifications?.Post(new SimpleErrorNotification
            {
                Text = ManageScreenStrings.OperationFailed(exception.Message),
            });

            StatusReported?.Invoke(ManageScreenStrings.OperationFailed(exception.Message));
        }

        #region Entry actions

        public Task DeleteAsync(ManageContentType contentType, string key, string displayName)
        {
            if (dialogs == null)
                return Task.CompletedTask;

            dialogs.Push(new ConfirmDialog(ManageScreenStrings.DeleteHeader(displayName), () => _ = deleteAsync(contentType, key))
            {
                BodyText = ManageScreenStrings.DeleteBody,
            });

            return Task.CompletedTask;
        }

        private async Task deleteAsync(ManageContentType contentType, string key)
        {
            ManageInstance? instance = Instance;

            if (instance == null)
                return;

            SetBusy(true);

            try
            {
                await instance.DeleteAsync(contentType, new[] { key }, CancellationToken.None).ConfigureAwait(true);
            }
            catch (Exception e)
            {
                reportFailure(e);
            }
            finally
            {
                SetBusy(false);
                reload();
            }
        }

        public async Task ExportAsync(ManageContentType contentType, string key)
        {
            ManageInstance? instance = Instance;

            if (instance == null || !entries.TryGetValue(key, out object? entry))
                return;

            string name = getExportName(contentType, entry);
            string extension = getExportExtension(contentType);

            var notification = new ProgressNotification
            {
                State = ProgressNotificationState.Active,
                Text = NotificationsStrings.FileExportOngoing(name),
            };

            notifications?.Post(notification);

            string? filename = null;

            try
            {
                List<ManageFile> files = await instance.GetFilesAsync(contentType, key, CancellationToken.None).ConfigureAwait(true);

                if (files.Count == 0)
                {
                    notification.State = ProgressNotificationState.Cancelled;
                    StatusReported?.Invoke(ManageScreenStrings.NothingToDo);
                    return;
                }

                filename = getAvailableFilename(name, extension);

                string target = filename;

                await Task.Run(() => writeExport(files, target, contentType), CancellationToken.None).ConfigureAwait(true);

                notification.CompletionText = NotificationsStrings.FileExportFinished(name);
                notification.CompletionClickAction = () => exportStorage.PresentFileExternally(target);
                notification.State = ProgressNotificationState.Completed;

                StatusReported?.Invoke(NotificationsStrings.FileExportFinished(name));
            }
            catch (Exception e)
            {
                notification.State = ProgressNotificationState.Cancelled;

                if (filename != null)
                    exportStorage.Delete(filename);

                reportFailure(e);
            }
        }

        public async Task SetDifficultyHiddenAsync(ManageBeatmapSetEntry set, ManageDifficultyEntry difficulty, bool hidden)
        {
            ManageInstance? instance = Instance;

            if (instance == null)
                return;

            try
            {
                await instance.SetDifficultyHiddenAsync(set, difficulty, hidden, CancellationToken.None).ConfigureAwait(true);

                difficulty.Hidden = hidden;

                // rebuilding the expansion is far cheaper than re-reading the whole installation, and keeps the row's
                // position (and therefore the scroll position) intact.
                if (findRow(set.Key) is { } row && row.Expanded.Value)
                {
                    row.Expanded.Value = false;
                    row.Expanded.Value = true;
                }
            }
            catch (Exception e)
            {
                reportFailure(e);
            }
        }

        public async Task SetRulesetEnabledAsync(ManageRulesetEntry ruleset, bool enabled)
        {
            ManageInstance? instance = Instance;

            if (instance == null)
                return;

            try
            {
                await instance.SetRulesetEnabledAsync(ruleset.ShortName, enabled, CancellationToken.None).ConfigureAwait(true);
            }
            catch (Exception e)
            {
                reportFailure(e);
                reload();
            }
        }

        public Task EditSettingAsync(ManageSettingEntry setting)
        {
            if (dialogs == null)
                return Task.CompletedTask;

            dialogs.Push(new ManageSettingEditDialog(setting, value => _ = saveSettingAsync(setting, value)));

            return Task.CompletedTask;
        }

        private async Task saveSettingAsync(ManageSettingEntry setting, string value)
        {
            ManageInstance? instance = Instance;

            if (instance == null || setting.Value == value)
                return;

            try
            {
                await instance.SetSettingValueAsync(setting, value, CancellationToken.None).ConfigureAwait(true);
            }
            catch (Exception e)
            {
                reportFailure(e);
            }
            finally
            {
                reload();
            }
        }

        public async Task RemoveFromCollectionAsync(ManageCollectionEntry collection, string hash)
        {
            ManageInstance? instance = Instance;

            if (instance == null)
                return;

            try
            {
                await instance.RemoveFromCollectionAsync(collection, hash, CancellationToken.None).ConfigureAwait(true);
            }
            catch (Exception e)
            {
                reportFailure(e);
            }
            finally
            {
                reload();
            }
        }

        #endregion

        #region Export helpers

        private static string getExportName(ManageContentType contentType, object entry) => contentType switch
        {
            ManageContentType.Skins when entry is ManageSkinEntry skin => skin.Name,
            ManageContentType.Replays when entry is ManageScoreEntry score => $@"{score.Player} - {score.BeatmapDescription}",
            ManageContentType.Beatmaps when entry is ManageBeatmapSetEntry set => string.IsNullOrEmpty(set.Artist) ? set.Title : $@"{set.Artist} - {set.Title}",
            _ => contentType.GetLocalisableDescription().ToString(),
        };

        private static string getExportExtension(ManageContentType contentType) => contentType switch
        {
            ManageContentType.Beatmaps => @".osz",
            ManageContentType.Skins => @".osk",
            ManageContentType.Replays => @".osr",
            _ => @".zip",
        };

        private string getAvailableFilename(string name, string extension)
        {
            string trimmed = name.GetValidFilename();

            if (trimmed.Length > max_export_name_length)
                trimmed = trimmed.Substring(0, max_export_name_length);

            IEnumerable<string> existing = exportStorage.GetFiles(string.Empty, $"*{extension}").Concat(exportStorage.GetDirectories(string.Empty));

            return NamingUtils.GetNextBestFilename(existing, $@"{trimmed}{extension}");
        }

        private void writeExport(List<ManageFile> files, string filename, ManageContentType contentType)
        {
            using (var output = exportStorage.CreateFileSafely(filename))
            {
                // a replay is a single file, so it can be copied out as-is rather than wrapped in an archive.
                if (contentType == ManageContentType.Replays && files.Count == 1)
                {
                    using (Stream input = files[0].Open())
                        input.CopyTo(output);

                    return;
                }

                using (var archive = new ZipArchive(output, ZipArchiveMode.Create))
                {
                    foreach (ManageFile file in files)
                    {
                        ZipArchiveEntry zipEntry = archive.CreateEntry(file.Filename, CompressionLevel.Fastest);

                        using (Stream entryStream = zipEntry.Open())
                        using (Stream input = file.Open())
                            input.CopyTo(entryStream);
                    }
                }
            }
        }

        #endregion

        protected override void Dispose(bool isDisposing)
        {
            disposed = true;

            cancelLoad();

            if (isDisposing)
                Header.Instance.Value?.Dispose();

            base.Dispose(isDisposing);
        }

        /// <summary>
        /// The dimming layer which covers the pane while its content is being read or written.
        /// </summary>
        private partial class ManagePaneLoadingOverlay : OverlayContainer
        {
            private readonly Box dim;
            private readonly LoadingSpinner spinner;

            public ManagePaneLoadingOverlay()
            {
                AddInternal(dim = new Box
                {
                    RelativeSizeAxes = Axes.Both,
                    Alpha = 0.75f,
                });

                AddInternal(spinner = new LoadingSpinner
                {
                    Anchor = Anchor.Centre,
                    Origin = Anchor.Centre,
                });
            }

            public Colour4 DimColour
            {
                set => dim.Colour = value;
            }

            public void SetBusy(bool busy)
            {
                if (busy)
                    Show();
                else
                    Hide();
            }

            protected override bool BlockNonPositionalInput => State.Value == Visibility.Visible;

            protected override void PopIn()
            {
                this.FadeIn(150, Easing.OutQuint);
                spinner.State.Value = Visibility.Visible;
            }

            protected override void PopOut()
            {
                this.FadeOut(150, Easing.OutQuint);
                spinner.State.Value = Visibility.Hidden;
            }
        }
    }
}
