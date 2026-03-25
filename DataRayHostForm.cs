using System;
using System.Windows.Forms;
using AxDATARAYOCXLib;
using DataRayDriver.Enums;

namespace DataRayDriver.Forms
{
    /// <summary>
    /// WinForms host for all DataRay OCX ActiveX controls.
    ///
    /// The DataRay OCX is a COM / ActiveX GUI component — it MUST be created
    /// on an STA thread that pumps a Windows message loop (i.e. a WinForms
    /// Application.Run loop). This form provides that host.
    ///
    /// When <c>ShowGUI</c> is false the form is kept invisible; all OCX controls
    /// still operate normally.
    /// </summary>
    internal sealed partial class DataRayHostForm : Form
    {
        // ── OCX controls ──────────────────────────────────────────────────
        internal AxGetData      GetDataCtrl  { get; private set; } = null!;
        internal AxCCDimage     CcdImageCtrl { get; private set; } = null!;
        internal AxProfiles     XProfileCtrl { get; private set; } = null!;
        internal AxProfiles     YProfileCtrl { get; private set; } = null!;
        internal AxButton       StatusButton { get; private set; } = null!;

        // ── Callback fired on successful OCX initialisation ───────────────
        internal Action?        OnInitialised;

        // ── Callback fired on each DataReady event ────────────────────────
        internal Action?        OnDataReady;

        // ── Error callback ────────────────────────────────────────────────
        internal Action<string, Exception?>? OnError;

        private readonly bool _showGui;
        private readonly string _title;

        internal DataRayHostForm(bool showGui, string title)
        {
            _showGui = showGui;
            _title   = title;

            InitializeComponent();

            // Hide the form window if GUI is not requested.
            // We still need the form to exist so the OCX message pump runs.
            if (!_showGui)
            {
                ShowInTaskbar = false;
                WindowState   = FormWindowState.Minimized;
                Opacity       = 0;
            }

            Text = _title;
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);

            try
            {
                // ── Step 1: Start the DataRay driver ──────────────────────
                // StartDriver() must be called before StartDevice().
                // It registers the OCX with Windows and initialises internals.
                bool driverOk = GetDataCtrl.StartDriver();
                if (!driverOk)
                    throw new InvalidOperationException(
                        "GetDataCtrl.StartDriver() returned false. " +
                        "Ensure the DataRay software is installed and the OCX is registered.");

                // ── Step 2: Start the device (camera) ─────────────────────
                bool deviceOk = GetDataCtrl.StartDevice();
                if (!deviceOk)
                    throw new InvalidOperationException(
                        "GetDataCtrl.StartDevice() returned false. " +
                        "Check that the WinCamD-LCM is connected and powered on.");

                // ── Step 3: Configure profile control IDs ─────────────────
                XProfileCtrl.ProfileID = (short)WinCamDProfileID.XProfile;
                YProfileCtrl.ProfileID = (short)WinCamDProfileID.YProfile;

                // ── Step 4: Configure the Status/Ready button ─────────────
                StatusButton.ButtonID = (short)WinCamDButtonID.StatusButton;

                // ── Step 5: Wire up the DataReady event ───────────────────
                GetDataCtrl.DataReady += (s, ev) => OnDataReady?.Invoke();

                // ── Step 6: Notify the driver that OCX is ready ───────────
                OnInitialised?.Invoke();
            }
            catch (Exception ex)
            {
                OnError?.Invoke("DataRay OCX initialisation failed.", ex);
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Prevent the user from closing the invisible host form accidentally
            // in headless mode.  The driver disposes of the form deliberately.
            if (!_showGui && e.CloseReason == CloseReason.UserClosing)
            {
                e.Cancel = true;
                return;
            }

            SafeStopDevice();
            base.OnFormClosing(e);
        }

        /// <summary>Stops the camera cleanly. Safe to call multiple times.</summary>
        internal void SafeStopDevice()
        {
            try
            {
                if (GetDataCtrl != null && !GetDataCtrl.IsDisposed)
                {
                    GetDataCtrl.StopDevice();
                }
            }
            catch { /* swallow — we are tearing down */ }
        }
    }
}
