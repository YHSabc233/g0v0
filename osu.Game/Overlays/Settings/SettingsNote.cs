// Copyright (c) ppy Pty Ltd <contact@ppy.sh> & GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE & LICENCE-OSU file in the repository root for full licence text.

using osu.Framework.Allocation;
using osu.Framework.Bindables;
using osu.Framework.Graphics;
using osu.Framework.Graphics.Containers;
using osu.Framework.Localisation;
using osu.Game.Overlays.Settings.Templates;

namespace osu.Game.Overlays.Settings
{
    public sealed partial class SettingsNote : CompositeDrawable
    {
        public readonly Bindable<Data?> Current = new Bindable<Data?>();

        [BackgroundDependencyLoader(true)]
        private void load(ISettingsTemplate? template)
        {
            AutoSizeAxes = Axes.Y;
            InternalChild = (template ?? LazerSettingsTemplate.DEFAULT).CreateNoteTemplate(this);
        }

        public record Data(LocalisableString Text, Type Type);

        public enum Type
        {
            Informational,
            Warning,
            Critical,
        }
    }
}
