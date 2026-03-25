namespace DataRayDriver.Models
{
    /// <summary>
    /// Configuration settings passed to <see cref="Core.DataRayWinCamDriver"/> at construction.
    /// All settings can also be changed at runtime via the driver's property setters
    /// (changes take effect on the next DataReady cycle).
    /// </summary>
    public sealed class DataRayDriverConfig
    {
        // ── Measurement method ────────────────────────────────────────────

        /// <summary>
        /// Clip level A expressed as a decimal fraction (0–1).
        /// Default 0.135 corresponds to the 1/e² (13.5%) clip commonly used
        /// for Gaussian beam diameter measurements.
        /// </summary>
        public double ClipLevel1 { get; set; } = 0.135;

        /// <summary>Clip level B (0–1). Default 0.50 (50% / FWHM).</summary>
        public double ClipLevel2 { get; set; } = 0.50;

        /// <summary>
        /// Clip mode for level A.
        /// 0 = clip-level method (uses ClipLevel1).
        /// 1 = 4-sigma method (ClipLevel1 is ignored).
        /// </summary>
        public short ClipMode1 { get; set; } = 0;

        /// <summary>Clip mode for level B. See <see cref="ClipMode1"/>.</summary>
        public short ClipMode2 { get; set; } = 0;

        /// <summary>
        /// Apply ISO 11146 measurement standard.
        /// Adds MajorWidth_ISO, MinorWidth_ISO, and Orientation_ISO to each
        /// <see cref="BeamMeasurement"/>.
        /// </summary>
        public bool UseISO11146 { get; set; } = true;

        // ── Averaging / acquisition ───────────────────────────────────────

        /// <summary>
        /// Number of frames to average before raising a DataReady event.
        /// 1 = no averaging (every frame is reported).
        /// </summary>
        public int AverageCount { get; set; } = 1;

        /// <summary>
        /// Camera exposure time in milliseconds.
        /// Set to 0 to leave the current hardware setting unchanged.
        /// Valid range: 0.01 – 1000 ms (camera-dependent).
        /// </summary>
        public double Exposure_ms { get; set; } = 0;

        /// <summary>
        /// Camera analogue gain (1.0 – 5.7).
        /// Set to 0 to leave the current hardware setting unchanged.
        /// </summary>
        public double Gain { get; set; } = 0;

        // ── Background subtraction ────────────────────────────────────────

        /// <summary>
        /// Enable DataRay HyperCal background subtraction
        /// (SetBackgroundSubtraction2 New_Remove = 100).
        /// When false, standard background subtraction is used (New_Remove = 1).
        /// </summary>
        public bool UseHyperCal { get; set; } = false;

        // ── Optional data collection ──────────────────────────────────────

        /// <summary>
        /// When true, each DataReady event includes the full 2-D raw pixel
        /// array (<see cref="BeamMeasurement.ImageData"/>).
        /// Incurs additional OCX call overhead per frame — enable only when needed.
        /// </summary>
        public bool RequestImageData { get; set; } = false;

        /// <summary>
        /// When true, each DataReady event includes the X and Y beam profile
        /// arrays (<see cref="BeamMeasurement.XProfileData"/> and
        /// <see cref="BeamMeasurement.YProfileData"/>).
        /// </summary>
        public bool RequestProfileData { get; set; } = false;

        // ── GUI options ───────────────────────────────────────────────────

        /// <summary>
        /// Show the full DataRay OCX GUI window.
        /// Useful for visual confirmation and manual parameter adjustment
        /// during development or operator-supervised runs.
        /// When false the host form is invisible; the OCX still runs normally.
        /// </summary>
        public bool ShowGUI { get; set; } = false;

        /// <summary>
        /// Title shown on the GUI window when <see cref="ShowGUI"/> is true.
        /// </summary>
        public string GUITitle { get; set; } = "DataRay WinCamD-LCM";

        // ── Physical parameters ───────────────────────────────────────────

        /// <summary>
        /// Laser wavelength in nanometres, written to the DataRay software.
        /// Set to 0 to leave the current software setting unchanged.
        /// </summary>
        public double Wavelength_nm { get; set; } = 0;

        /// <summary>
        /// Source-to-imager distance in millimetres.
        /// Used for divergence calculations. Set to 0 to leave unchanged.
        /// </summary>
        public double SourceToImagerDistance_mm { get; set; } = 0;
    }
}
