// Copyright (c) GooGuTeam. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Linq;
using osu.Game.Localisation;
using osu.Game.Overlays.Dialog;

namespace osu.Game.Screens.Manage
{
    /// <summary>
    /// Shown before the manage screen is entered: most of what it offers cannot be undone, and nothing can recover data
    /// which was deleted through it.
    /// </summary>
    public partial class ManageDisclaimerDialog : DangerousActionDialog
    {
        public ManageDisclaimerDialog(Action continueAction)
        {
            HeaderText = ManageScreenStrings.DisclaimerHeader;
            BodyText = ManageScreenStrings.DisclaimerBody;

            // the generic confirmation text of a dangerous action ("Yes. Go for it.") reads wrong for a warning which is
            // only meant to be acknowledged, so both buttons say what they actually do here.
            Buttons.OfType<PopupDialogDangerousButton>().First().Text = ManageScreenStrings.DisclaimerContinue;
            Buttons.OfType<PopupDialogCancelButton>().First().Text = ManageScreenStrings.Cancel;

            DangerousAction = continueAction;
        }
    }
}
