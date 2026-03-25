namespace DataRayDriver.Enums
{
    /// <summary>
    /// Button IDs for the WinCamD-LCM device, sourced directly from the
    /// DataRay <c>IndexToDataTestParameters</c> enum (dataray-index-to-test-parameters-enum.pdf).
    /// Pass these values to <c>GetOcxResult()</c>, <c>GetParameter()</c>, or
    /// set them as a Button control's <c>ButtonID</c> property.
    /// Valid range is 1 – 440.
    /// </summary>
    public enum WinCamDButtonID : short
    {
        // ── WinCamD beam widths (clip-level) ──────────────────────────────
        U_Width_Clip1        = 78,
        U_Width_Clip2        = 79,
        U_GFit               = 80,
        U_TopHat             = 81,
        V_Width_Clip1        = 82,
        V_Width_Clip2        = 83,
        V_GFit               = 84,
        V_TopHat             = 85,

        // ── WinCamD centroid / position ───────────────────────────────────
        /// <summary>X-axis mathematical centroid position (µm).</summary>
        Xc                   = 171,
        /// <summary>Y-axis mathematical centroid position (µm).</summary>
        Yc                   = 172,
        /// <summary>X-axis geometric centroid position (µm).</summary>
        Xg                   = 173,
        /// <summary>Y-axis geometric centroid position (µm).</summary>
        Yg                   = 174,
        /// <summary>X-axis peak position (µm).</summary>
        Xp                   = 175,
        /// <summary>Y-axis peak position (µm).</summary>
        Yp                   = 176,

        // ── WinCamD shape / power ─────────────────────────────────────────
        /// <summary>Beam ellipticity (0–1).</summary>
        Ellipticity          = 177,
        /// <summary>Relative power value in the selected units.</summary>
        Power                = 178,
        /// <summary>Orientation of the ellipse in degrees.</summary>
        Orientation          = 179,
        /// <summary>Ellipse major diameter 2W_Major (µm).</summary>
        MajorWidth           = 180,
        /// <summary>Ellipse minor diameter 2W_Minor (µm).</summary>
        MinorWidth           = 181,
        /// <summary>Ellipse mean diameter 2W_Mean (µm).</summary>
        MeanWidth            = 182,
        /// <summary>Peak value as a percentage of the maximum possible ADC level.</summary>
        Peak                 = 183,
        /// <summary>Average fluence value from the fluence dialog.</summary>
        AverageFluence       = 184,

        // ── WinCamD Gaussian-fit widths ───────────────────────────────────
        U_GFitWidth          = 224,
        V_GFitWidth          = 225,

        // ── ISO 11146 ─────────────────────────────────────────────────────
        MajorWidth_ISO11146  = 226,
        MinorWidth_ISO11146  = 227,
        Orientation_ISO11146 = 228,

        // ── WinCamD divergence ────────────────────────────────────────────
        Divergence_X_Clip1   = 229,
        Divergence_X_Clip2   = 230,
        Divergence_Y_Clip1   = 231,
        Divergence_Y_Clip2   = 232,

        // ── Second-aperture / alt WinCamD measurements ───────────────────
        U2_Width_Clip1       = 235,
        U2_Width_Clip2       = 236,
        U2_GFit              = 237,
        U2_TopHat            = 238,
        V2_Width_Clip1       = 239,
        V2_Width_Clip2       = 240,
        V2_GFit              = 241,
        V2_TopHat            = 242,

        // ── Control / UI buttons ──────────────────────────────────────────
        SetClipLevel1        = 294,
        SetClipLevel2        = 295,
        /// <summary>Peak display button.</summary>
        PeakButton           = 296,
        /// <summary>Status / Ready (green run) button – ButtonID 297.</summary>
        StatusButton         = 297,
        /// <summary>Zero / tare button.</summary>
        ZeroButton           = 298,
        ZoomButton           = 301,
        CrossHairButton      = 302,
        /// <summary>Set wavelength button.</summary>
        WavelengthButton     = 321,
    }
}
