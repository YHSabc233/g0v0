// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;

namespace osu.Game.Overlays.Settings.Templates.Stable
{
    /// <summary>
    /// It has no box; the whole element is hidden while there is no note.
    /// </summary>
    public partial class StableNote : StableSettingsItem
    {
        private readonly SettingsNote note;
        private IBindable<SettingsNote.Data?>? visibilityCopy;

        public StableNote(SettingsNote note)
        {
            this.note = note;
        }

        protected override IBindable<SettingsNote.Data?>? NoteBindable => note.Current;

        // the base frame already lays the note out as an element's text; there is no control above it.
        protected override Drawable? CreateContent() => null;

        protected override void LoadComplete()
        {
            base.LoadComplete();

            visibilityCopy = note.Current.GetBoundCopy();
            visibilityCopy.BindValueChanged(n =>
            {
                bool visible = n.NewValue != null;
                note.Alpha = visible ? 1 : 0;
                Alpha = visible ? 1 : 0;
            }, true);

            if (note.Parent is Container parentContainer && parentContainer.Padding.Equals(SettingsPanel.CONTENT_PADDING) && parentContainer.Children.Count == 1)
            {
                parentContainer.Padding = default;
                note.Margin = default;
            }
        }

        protected override void Dispose(bool isDisposing)
        {
            base.Dispose(isDisposing);
            visibilityCopy?.UnbindAll();
        }
    }
}
