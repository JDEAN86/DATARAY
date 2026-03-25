using System.Windows.Forms;
using AxDATARAYOCXLib;

namespace DataRayDriver.Forms
{
    partial class DataRayHostForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null)
                components.Dispose();
            base.Dispose(disposing);
        }

        /// <summary>
        /// Initialises all DataRay OCX ActiveX controls and places them on
        /// this form. Sizes are chosen to be functional for both visible-GUI
        /// and headless modes.
        ///
        /// Control layout (visible GUI mode):
        ///   ┌─────────────────────────────────────────┐
        ///   │  [StatusButton]                          │
        ///   │  ┌─────────────────────────────────────┐│
        ///   │  │           CcdImageCtrl               ││  (beam image)
        ///   │  └─────────────────────────────────────┘│
        ///   │  ┌──────────────┐  ┌──────────────────┐ │
        ///   │  │ XProfileCtrl │  │  YProfileCtrl    │ │  (profiles)
        ///   │  └──────────────┘  └──────────────────┘ │
        ///   └─────────────────────────────────────────┘
        /// </summary>
        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            // ── Instantiate OCX controls ──────────────────────────────────
            this.GetDataCtrl  = new AxGetData();
            this.CcdImageCtrl = new AxCCDimage();
            this.XProfileCtrl = new AxProfiles();
            this.YProfileCtrl = new AxProfiles();
            this.StatusButton = new AxButton();

            // Begin OCX initialisation sequences (required by Windows Forms host)
            ((System.ComponentModel.ISupportInitialize)this.GetDataCtrl).BeginInit();
            ((System.ComponentModel.ISupportInitialize)this.CcdImageCtrl).BeginInit();
            ((System.ComponentModel.ISupportInitialize)this.XProfileCtrl).BeginInit();
            ((System.ComponentModel.ISupportInitialize)this.YProfileCtrl).BeginInit();
            ((System.ComponentModel.ISupportInitialize)this.StatusButton).BeginInit();

            this.SuspendLayout();

            // ── Form properties ───────────────────────────────────────────
            this.AutoScaleMode = AutoScaleMode.None; // Required per DataRay app note
            this.ClientSize    = new System.Drawing.Size(900, 700);
            this.Text          = "DataRay WinCamD-LCM";
            this.MinimumSize   = new System.Drawing.Size(920, 740);

            // ── StatusButton (Ready/Run – green button, ButtonID 297) ──────
            this.StatusButton.Location = new System.Drawing.Point(12, 12);
            this.StatusButton.Size     = new System.Drawing.Size(200, 40);
            this.StatusButton.TabIndex = 0;
            this.StatusButton.Name     = "StatusButton";

            // ── GetData control (invisible, drives everything) ────────────
            // Only one GetData control is needed; it is the heart of the OCX.
            // Position/size don't matter for headless use but it must be on the form.
            this.GetDataCtrl.Location = new System.Drawing.Point(12, 60);
            this.GetDataCtrl.Size     = new System.Drawing.Size(300, 50);
            this.GetDataCtrl.TabIndex = 1;
            this.GetDataCtrl.Name     = "GetDataCtrl";

            // ── CCDimage control (2-D beam image display) ─────────────────
            this.CcdImageCtrl.Location = new System.Drawing.Point(12, 120);
            this.CcdImageCtrl.Size     = new System.Drawing.Size(460, 380);
            this.CcdImageCtrl.TabIndex = 2;
            this.CcdImageCtrl.Name     = "CcdImageCtrl";

            // ── X profile control ─────────────────────────────────────────
            this.XProfileCtrl.Location = new System.Drawing.Point(12, 510);
            this.XProfileCtrl.Size     = new System.Drawing.Size(430, 160);
            this.XProfileCtrl.TabIndex = 3;
            this.XProfileCtrl.Name     = "XProfileCtrl";

            // ── Y profile control ─────────────────────────────────────────
            this.YProfileCtrl.Location = new System.Drawing.Point(455, 510);
            this.YProfileCtrl.Size     = new System.Drawing.Size(430, 160);
            this.YProfileCtrl.TabIndex = 4;
            this.YProfileCtrl.Name     = "YProfileCtrl";

            // ── Add controls to form ──────────────────────────────────────
            this.Controls.Add(this.StatusButton);
            this.Controls.Add(this.GetDataCtrl);
            this.Controls.Add(this.CcdImageCtrl);
            this.Controls.Add(this.XProfileCtrl);
            this.Controls.Add(this.YProfileCtrl);

            // ── End OCX initialisation sequences ─────────────────────────
            ((System.ComponentModel.ISupportInitialize)this.GetDataCtrl).EndInit();
            ((System.ComponentModel.ISupportInitialize)this.CcdImageCtrl).EndInit();
            ((System.ComponentModel.ISupportInitialize)this.XProfileCtrl).EndInit();
            ((System.ComponentModel.ISupportInitialize)this.YProfileCtrl).EndInit();
            ((System.ComponentModel.ISupportInitialize)this.StatusButton).EndInit();

            this.ResumeLayout(false);
        }
    }
}
