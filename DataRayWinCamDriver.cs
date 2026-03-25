using System;
using System.Threading;
using System.Windows.Forms;
using DataRayDriver.Enums;
using DataRayDriver.Forms;
using DataRayDriver.Models;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace DataRayDriver.Core
{
    /// <summary>
    /// High-level C# driver for the DataRay WinCamD-LCM beam profile camera.
    ///
    /// <para>
    /// The DataRay OCX (ActiveX) must live on an STA thread that pumps a
    /// Windows message loop. This driver spins up a dedicated STA thread
    /// automatically, so the rest of your application can be fully
    /// multi-threaded or async.
    /// </para>
    ///
    /// <para><b>Minimal usage:</b></para>
    /// <code>
    /// var config = new DataRayDriverConfig { ShowGUI = true };
    /// using var cam = new DataRayWinCamDriver(config);
    /// cam.DataReady += (s, e) => Console.WriteLine(e.Measurement);
    /// cam.Start();
    /// // ... do work ...
    /// cam.Stop();
    /// </code>
    ///
    /// <para>
    /// All public methods are thread-safe and marshal onto the OCX STA
    /// thread internally.
    /// </para>
    /// </summary>
    public sealed class DataRayWinCamDriver : IDisposable
    {
        // ── Internal state ────────────────────────────────────────────────
        private DataRayHostForm?         _hostForm;
        private Thread?                  _staThread;
        private SynchronizationContext?  _staCtx;

        private readonly ManualResetEventSlim _initDone = new(false);
        private volatile bool  _isRunning   = false;
        private volatile bool  _isDisposed  = false;
        private string?        _initError   = null;

        private volatile BeamMeasurement? _latest;

        // ── Config (mutable at runtime) ───────────────────────────────────
        private DataRayDriverConfig _config;

        // ── Logging ───────────────────────────────────────────────────────
        private readonly ILogger<DataRayWinCamDriver> _log;

        // ── Public events ─────────────────────────────────────────────────

        /// <summary>
        /// Fired on a thread-pool thread each time a new frame has been
        /// fully measured. Safe to subscribe from any thread.
        /// </summary>
        public event EventHandler<DataReadyEventArgs>?  DataReady;

        /// <summary>Fired when the driver encounters an error.</summary>
        public event EventHandler<DriverErrorEventArgs>? DriverError;

        /// <summary>Fired once the camera is running and sending frames.</summary>
        public event EventHandler? CameraStarted;

        /// <summary>Fired when the camera has been stopped.</summary>
        public event EventHandler? CameraStopped;

        // ── Public properties ─────────────────────────────────────────────

        /// <summary>True while the camera is acquiring frames.</summary>
        public bool IsRunning  => _isRunning;

        /// <summary>True after <see cref="Dispose"/> has been called.</summary>
        public bool IsDisposed => _isDisposed;

        /// <summary>
        /// The most recent completed measurement.
        /// Null before the first frame arrives.
        /// </summary>
        public BeamMeasurement? LatestMeasurement => _latest;

        /// <summary>
        /// Live-update the driver configuration.
        /// Changes to clip levels, averaging, exposure, gain etc. take
        /// effect within the next few frames.
        /// </summary>
        public DataRayDriverConfig Config
        {
            get => _config;
            set
            {
                _config = value ?? throw new ArgumentNullException(nameof(value));
                if (_isRunning)
                    MarshalToSta(() => ApplyConfig());
            }
        }

        // ── Construction ──────────────────────────────────────────────────

        /// <param name="config">
        ///   Driver settings. Pass null to use sensible defaults.
        /// </param>
        /// <param name="logger">
        ///   Optional Microsoft.Extensions.Logging logger.
        ///   Defaults to NullLogger (no output).
        /// </param>
        public DataRayWinCamDriver(
            DataRayDriverConfig?             config = null,
            ILogger<DataRayWinCamDriver>?    logger = null)
        {
            _config = config ?? new DataRayDriverConfig();
            _log    = logger ?? NullLogger<DataRayWinCamDriver>.Instance;
        }

        // ── Lifecycle ─────────────────────────────────────────────────────

        /// <summary>
        /// Initialises the DataRay OCX, configures the camera, and starts
        /// frame acquisition. Blocks until the OCX is ready (typically &lt;3 s)
        /// or until <paramref name="timeoutMs"/> elapses.
        /// </summary>
        /// <param name="timeoutMs">Initialisation timeout in milliseconds.</param>
        /// <exception cref="InvalidOperationException">
        ///   Thrown if the driver is already running, already disposed, or if
        ///   the OCX fails to initialise within the timeout.
        /// </exception>
        public void Start(int timeoutMs = 10_000)
        {
            if (_isDisposed) throw new ObjectDisposedException(nameof(DataRayWinCamDriver));
            if (_isRunning)  throw new InvalidOperationException("Driver is already running.");

            _log.LogInformation("DataRay driver starting…");

            // Spin up the dedicated STA / WinForms thread
            _staThread = new Thread(RunOcxThread)
            {
                Name         = "DataRay-STA",
                IsBackground = true,
            };
            _staThread.SetApartmentState(ApartmentState.STA);
            _staThread.Start();

            // Wait for OCX to initialise (or fail)
            if (!_initDone.Wait(timeoutMs))
            {
                throw new TimeoutException(
                    $"DataRay OCX did not initialise within {timeoutMs} ms. " +
                    "Ensure the DataRay software is installed and the camera is connected.");
            }

            if (_initError != null)
                throw new InvalidOperationException($"DataRay OCX init failed: {_initError}");

            _isRunning = true;
            _log.LogInformation("DataRay driver started successfully.");
            CameraStarted?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>
        /// Stops frame acquisition and releases the OCX. The driver can be
        /// <see cref="Start"/>ed again after calling Stop.
        /// </summary>
        public void Stop()
        {
            if (!_isRunning) return;
            _log.LogInformation("DataRay driver stopping…");

            MarshalToSta(() =>
            {
                _hostForm?.SafeStopDevice();
                Application.ExitThread();   // exits the STA message loop
            });

            _staThread?.Join(5_000);

            _isRunning  = false;
            _hostForm   = null;
            _staCtx     = null;
            _initDone.Reset();

            _log.LogInformation("DataRay driver stopped.");
            CameraStopped?.Invoke(this, EventArgs.Empty);
        }

        // ── Public camera control methods ─────────────────────────────────

        /// <summary>
        /// Programmatically press the Ready/Run button (equivalent to clicking
        /// the green Status button in the DataRay software).
        /// </summary>
        public void PressRunButton() =>
            MarshalToSta(() =>
                _hostForm?.GetDataCtrl.PressButton(
                    (long)WinCamDButtonID.StatusButton, 1));

        /// <summary>Zero / tare the centroid position.</summary>
        public void ZeroCentroid() =>
            MarshalToSta(() =>
                _hostForm?.GetDataCtrl.PressButton(
                    (long)WinCamDButtonID.ZeroButton, 1));

        /// <summary>Set camera exposure time in milliseconds (0.01 – 1000).</summary>
        public void SetExposure(double ms) =>
            MarshalToSta(() =>
                _hostForm?.GetDataCtrl.SetTargetCameraExposure(0, ms));

        /// <summary>Set camera analogue gain (1.0 – 5.7).</summary>
        public void SetGain(double gain) =>
            MarshalToSta(() =>
                _hostForm?.GetDataCtrl.SetTargetCameraGain(0, gain));

        /// <summary>
        /// Set the clip levels used for beam-width measurements.
        /// </summary>
        /// <param name="clip1">Level A as decimal fraction 0–1 (e.g. 0.135 for 1/e²).</param>
        /// <param name="clip2">Level B as decimal fraction 0–1 (e.g. 0.50 for FWHM).</param>
        /// <param name="mode1">0 = clip method, 1 = 4-sigma method for clip A.</param>
        /// <param name="mode2">0 = clip method, 1 = 4-sigma method for clip B.</param>
        public void SetClipLevels(double clip1, double clip2,
                                  short mode1 = 0, short mode2 = 0)
        {
            _config.ClipLevel1 = clip1;
            _config.ClipLevel2 = clip2;
            _config.ClipMode1  = mode1;
            _config.ClipMode2  = mode2;
            MarshalToSta(() =>
                _hostForm?.GetDataCtrl.SetClipLevel(clip1, clip2, mode1, mode2));
        }

        /// <summary>
        /// Set the number of frames to average.
        /// 1 = every frame reported individually.
        /// </summary>
        public void SetAverageCount(int count) =>
            MarshalToSta(() =>
            {
                _config.AverageCount = count;
                _hostForm?.GetDataCtrl.SetAverageNumber(count);
            });

        /// <summary>
        /// Set the laser wavelength (nm). Affects display unit calculations
        /// inside the DataRay software.
        /// </summary>
        public void SetWavelength(double nm) =>
            MarshalToSta(() =>
            {
                if (_hostForm?.GetDataCtrl != null)
                    _hostForm.GetDataCtrl.Wavelength = nm;
            });

        /// <summary>
        /// Open (or close) the DataRay GUI window at any time after Start().
        /// </summary>
        public void ShowWindow(bool show) =>
            MarshalToSta(() =>
            {
                if (_hostForm == null) return;
                if (show)
                {
                    _hostForm.Opacity       = 1;
                    _hostForm.WindowState   = FormWindowState.Normal;
                    _hostForm.ShowInTaskbar = true;
                    _hostForm.Show();
                    _hostForm.BringToFront();
                }
                else
                {
                    _hostForm.Opacity       = 0;
                    _hostForm.WindowState   = FormWindowState.Minimized;
                    _hostForm.ShowInTaskbar = false;
                }
            });

        /// <summary>
        /// Directly query a single OCX parameter by its button ID.
        /// Useful for reading parameters not exposed by the driver directly.
        /// </summary>
        /// <param name="buttonId">
        ///   Any value from <see cref="WinCamDButtonID"/> or the raw
        ///   IndexToDataTestParameters enum (1–440).
        /// </param>
        public double GetOcxResult(WinCamDButtonID buttonId)
        {
            double result = 0;
            MarshalToSta(() =>
            {
                if (_hostForm?.GetDataCtrl != null)
                    result = _hostForm.GetDataCtrl.GetOcxResult((short)buttonId);
            });
            return result;
        }

        /// <summary>
        /// Save the full 2-D beam image to a file.
        /// Supported extensions: .bmp, .jpg, .png (DataRay software dependent).
        /// </summary>
        public void SaveImage(string filePathWithExtension) =>
            MarshalToSta(() =>
                _hostForm?.CcdImageCtrl.SaveImagetoFile(filePathWithExtension));

        /// <summary>
        /// Save the current frame to a DataRay .wcf file for later recall.
        /// </summary>
        public void SaveDataFile(string wcfFilePath) =>
            MarshalToSta(() =>
                _hostForm?.GetDataCtrl.SaveCurrentDataBuffer(wcfFilePath));

        // ── IDisposable ───────────────────────────────────────────────────

        public void Dispose()
        {
            if (_isDisposed) return;
            _isDisposed = true;

            if (_isRunning)
                Stop();

            _initDone.Dispose();
            _log.LogDebug("DataRayWinCamDriver disposed.");
        }

        // ── Private: STA thread entry point ──────────────────────────────

        private void RunOcxThread()
        {
            try
            {
                // Create the invisible (or visible) WinForms host
                _hostForm = new DataRayHostForm(_config.ShowGUI, _config.GUITitle);

                // Wire callbacks from the form back into the driver
                _hostForm.OnInitialised = OnOcxInitialised;
                _hostForm.OnDataReady   = OnOcxDataReady;
                _hostForm.OnError       = OnOcxError;

                // Capture the STA sync context BEFORE Application.Run
                // (it is created when the first Control is constructed)
                _staCtx = SynchronizationContext.Current
                          ?? new WindowsFormsSynchronizationContext();

                Application.Run(_hostForm);
            }
            catch (Exception ex)
            {
                _initError = ex.Message;
                _initDone.Set();
                RaiseError("STA thread crashed during startup.", ex, isFatal: true);
            }
        }

        // ── Private: OCX callbacks (called on STA thread) ─────────────────

        private void OnOcxInitialised()
        {
            try
            {
                ApplyConfig();
                _initDone.Set();      // unblocks Start()
                _log.LogDebug("OCX initialised and configured.");
            }
            catch (Exception ex)
            {
                _initError = ex.Message;
                _initDone.Set();
            }
        }

        private void OnOcxDataReady()
        {
            // This runs on the STA thread — keep it fast.
            try
            {
                var measurement = CollectMeasurement();
                _latest = measurement;

                // Fire the public event on a thread-pool thread so the STA
                // thread is never blocked by subscriber code.
                ThreadPool.QueueUserWorkItem(_ =>
                    DataReady?.Invoke(this, new DataReadyEventArgs(measurement)));
            }
            catch (Exception ex)
            {
                RaiseError("Error collecting measurement from OCX.", ex);
            }
        }

        private void OnOcxError(string message, Exception? inner)
        {
            _initError ??= message;
            _initDone.Set();
            RaiseError(message, inner, isFatal: true);
        }

        // ── Private: measurement collection ──────────────────────────────

        /// <summary>
        /// Reads all configured measurements from the OCX on the STA thread.
        /// Returns an immutable <see cref="BeamMeasurement"/> snapshot.
        /// </summary>
        private BeamMeasurement CollectMeasurement()
        {
            var ctrl = _hostForm!.GetDataCtrl;

            // ── Core parameters (always collected) ───────────────────────
            double xc  = ctrl.GetOcxResult((short)WinCamDButtonID.Xc);
            double yc  = ctrl.GetOcxResult((short)WinCamDButtonID.Yc);
            double xg  = ctrl.GetOcxResult((short)WinCamDButtonID.Xg);
            double yg  = ctrl.GetOcxResult((short)WinCamDButtonID.Yg);
            double xp  = ctrl.GetOcxResult((short)WinCamDButtonID.Xp);
            double yp  = ctrl.GetOcxResult((short)WinCamDButtonID.Yp);

            double u1  = ctrl.GetOcxResult((short)WinCamDButtonID.U_Width_Clip1);
            double u2  = ctrl.GetOcxResult((short)WinCamDButtonID.U_Width_Clip2);
            double v1  = ctrl.GetOcxResult((short)WinCamDButtonID.V_Width_Clip1);
            double v2  = ctrl.GetOcxResult((short)WinCamDButtonID.V_Width_Clip2);

            double ugfw = ctrl.GetOcxResult((short)WinCamDButtonID.U_GFitWidth);
            double vgfw = ctrl.GetOcxResult((short)WinCamDButtonID.V_GFitWidth);

            double ell  = ctrl.GetOcxResult((short)WinCamDButtonID.Ellipticity);
            double ori  = ctrl.GetOcxResult((short)WinCamDButtonID.Orientation);
            double maj  = ctrl.GetOcxResult((short)WinCamDButtonID.MajorWidth);
            double min  = ctrl.GetOcxResult((short)WinCamDButtonID.MinorWidth);
            double mean = ctrl.GetOcxResult((short)WinCamDButtonID.MeanWidth);
            double pwr  = ctrl.GetOcxResult((short)WinCamDButtonID.Power);
            double peak = ctrl.GetOcxResult((short)WinCamDButtonID.Peak);

            // ISO 11146 (collected when enabled)
            double majIso = 0, minIso = 0, oriIso = 0;
            if (_config.UseISO11146)
            {
                majIso = ctrl.GetOcxResult((short)WinCamDButtonID.MajorWidth_ISO);
                minIso = ctrl.GetOcxResult((short)WinCamDButtonID.MinorWidth_ISO);
                oriIso = ctrl.GetOcxResult((short)WinCamDButtonID.Orientation_ISO);
            }

            // ── Optional: raw pixel image ─────────────────────────────────
            short[]? imageData        = null;
            short    hPixels          = 0;
            short    vPixels          = 0;
            long     resMode          = 0;

            if (_config.RequestImageData)
            {
                imageData = ctrl.GetWinCamDataAsVariant() as short[];
                hPixels   = ctrl.GetHorizontalPixels();
                vPixels   = ctrl.GetVerticalPixels();
                resMode   = ctrl.CaptureIsFullResolution() ? 1L : 0L;
            }

            // ── Optional: X / Y profile arrays ───────────────────────────
            int[]? xProf = null;
            int[]? yProf = null;

            if (_config.RequestProfileData)
            {
                if (_hostForm.XProfileCtrl.GetProfileDataAsVariant() is object xVar)
                {
                    var raw = xVar as int[];
                    xProf = raw;
                }
                if (_hostForm.YProfileCtrl.GetProfileDataAsVariant() is object yVar)
                {
                    var raw = yVar as int[];
                    yProf = raw;
                }
            }

            return new BeamMeasurement
            {
                Xc              = xc,
                Yc              = yc,
                Xg              = xg,
                Yg              = yg,
                Xp              = xp,
                Yp              = yp,
                U_Width_Clip1   = u1,
                U_Width_Clip2   = u2,
                V_Width_Clip1   = v1,
                V_Width_Clip2   = v2,
                U_GFitWidth     = ugfw,
                V_GFitWidth     = vgfw,
                Ellipticity     = ell,
                Orientation     = ori,
                MajorWidth      = maj,
                MinorWidth      = min,
                MeanWidth       = mean,
                Power           = pwr,
                PeakPercent     = peak,
                MajorWidth_ISO  = majIso,
                MinorWidth_ISO  = minIso,
                Orientation_ISO = oriIso,
                ImageData       = imageData,
                HorizontalPixels= hPixels,
                VerticalPixels  = vPixels,
                ResolutionMode  = resMode,
                XProfileData    = xProf,
                YProfileData    = yProf,
                Timestamp       = DateTime.UtcNow,
            };
        }

        // ── Private: apply config to the OCX ─────────────────────────────

        /// <summary>
        /// Pushes the current <see cref="_config"/> values into the OCX.
        /// Must be called on the STA thread.
        /// </summary>
        private void ApplyConfig()
        {
            var ctrl = _hostForm!.GetDataCtrl;

            // Clip levels
            ctrl.SetClipLevel(
                _config.ClipLevel1, _config.ClipLevel2,
                _config.ClipMode1,  _config.ClipMode2);

            // Frame averaging
            ctrl.SetAverageNumber(_config.AverageCount);

            // ISO 11146
            ctrl.UseISO11146 = _config.UseISO11146;

            // Background subtraction
            short bgMode = _config.UseHyperCal ? (short)100 : (short)1;
            ctrl.BackGroundSubtraction = bgMode;

            // Exposure (0 = leave unchanged)
            if (_config.Exposure_ms > 0)
                ctrl.SetTargetCameraExposure(0, _config.Exposure_ms);

            // Gain (0 = leave unchanged)
            if (_config.Gain > 0)
                ctrl.SetTargetCameraGain(0, _config.Gain);

            // Wavelength (0 = leave unchanged)
            if (_config.Wavelength_nm > 0)
                ctrl.Wavelength = _config.Wavelength_nm;

            // Source-to-imager distance (0 = leave unchanged)
            if (_config.SourceToImagerDistance_mm > 0)
                ctrl.WriteSourceToImagerDistance(_config.SourceToImagerDistance_mm);

            _log.LogDebug("OCX config applied: ClipA={C1} ClipB={C2} Avg={Avg}",
                _config.ClipLevel1, _config.ClipLevel2, _config.AverageCount);
        }

        // ── Private: helpers ──────────────────────────────────────────────

        /// <summary>
        /// Marshals an action onto the STA thread synchronously.
        /// Safe to call from any thread. No-op if the STA context is gone.
        /// </summary>
        private void MarshalToSta(Action action)
        {
            if (_staCtx == null)
            {
                _log.LogWarning("MarshalToSta called but STA context is null (driver not running?).");
                return;
            }

            Exception? captured = null;
            using var done = new ManualResetEventSlim(false);

            _staCtx.Post(_ =>
            {
                try   { action(); }
                catch (Exception ex) { captured = ex; }
                finally { done.Set(); }
            }, null);

            done.Wait();

            if (captured != null)
                throw new InvalidOperationException(
                    "Error executing action on STA thread.", captured);
        }

        private void RaiseError(string message, Exception? inner = null, bool isFatal = false)
        {
            _log.LogError(inner, "{Msg}", message);
            ThreadPool.QueueUserWorkItem(_ =>
                DriverError?.Invoke(this, new DriverErrorEventArgs(message, inner, isFatal)));
        }
    }
}
