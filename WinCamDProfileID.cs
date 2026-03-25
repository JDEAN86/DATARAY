namespace DataRayDriver.Enums
{
    /// <summary>
    /// Profile IDs used when configuring a <c>Profiles</c> OCX control's
    /// <c>ProfileID</c> property, or when requesting profile data programmatically.
    /// Set on a Profile control in the same way as ButtonID on a Button control.
    /// </summary>
    public enum WinCamDProfileID : short
    {
        // ── WinCamD standard X / Y profiles ──────────────────────────────
        /// <summary>X-axis (horizontal) beam profile.</summary>
        XProfile   = 22,
        /// <summary>Y-axis (vertical) beam profile.</summary>
        YProfile   = 23,

        // ── BeamR profiles (included for completeness) ────────────────────
        U_BeamR    = 2,
        V_BeamR    = 6,

        // ── BeamScope profiles ────────────────────────────────────────────
        U_BeamScope = 70,
        V_BeamScope = 74,
    }
}
