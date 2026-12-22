using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace MeaFreeVr
{
    public sealed class MainForm : Form
    {
        private readonly bool _autoLaunch;
        private InputBox _gameInput;
        private InputBox _viewerInput;
        private StatusCard _gameCard;
        private StatusCard _modCard;
        private StatusCard _viewerCard;
        private UiButton _launchButton;
        private UiButton _installButton;
        private UiButton _openOsirisButton;
        private UiButton _removeButton;
        private UiButton _modsButton;
        private Label _messageLabel;
        private Timer _launchTimer;
        private bool _pendingLaunch;
        private bool _initializing;
        private HeadsetRuntimeInfo _runtime = new HeadsetRuntimeInfo();
        private Icon _appIcon;

        public MainForm(bool autoLaunch)
        {
            _autoLaunch = autoLaunch;
            Text = "MEA Free VR";
            try
            {
                _appIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                if (_appIcon != null)
                {
                    Icon = _appIcon;
                }
            }
            catch
            {
            }

            ClientSize = new Size(980, 680);
            MinimumSize = new Size(940, 710);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Background;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);
            DoubleBuffered = true;

            BuildUi();

            _launchTimer = new Timer();
            _launchTimer.Interval = 2800;
            _launchTimer.Tick += LaunchTimerTick;

            Load += MainFormLoad;
            Shown += MainFormShown;
            FormClosing += MainFormClosing;
        }

        // ---------------------------------------------------------------
        // Layout
        // ---------------------------------------------------------------

        private void BuildUi()
        {
            HeaderPanel header = new HeaderPanel(
                "MASS EFFECT: ANDROMEDA",
                "Free VR",
                "Free Geo-11 stereo VR mod, viewer, and launcher. No paid tools.",
                "v" + Core.AppVersion,
                25f);
            header.Dock = DockStyle.Top;
            header.Height = 104;
            Controls.Add(header);

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 30;
            footer.BackColor = Theme.Background;
            footer.Padding = new Padding(24, 0, 24, 0);
            Controls.Add(footer);

            Label copyright = new Label();
            copyright.Dock = DockStyle.Left;
            copyright.AutoSize = false;
            copyright.Width = 580;
            copyright.Height = 30;
            copyright.TextAlign = ContentAlignment.MiddleLeft;
            copyright.BackColor = Theme.Background;
            copyright.ForeColor = Theme.Faint;
            copyright.Font = new Font("Segoe UI", 8f, FontStyle.Regular);
            copyright.Text = "Not affiliated with BioWare, Electronic Arts, HelixMod, or Osiris VR Viewer.";
            copyright.UseMnemonic = false;
            footer.Controls.Add(copyright);

            FlowLayoutPanel footerLinks = new FlowLayoutPanel();
            footerLinks.Dock = DockStyle.Right;
            footerLinks.Width = 252;
            footerLinks.Height = 30;
            footerLinks.FlowDirection = FlowDirection.RightToLeft;
            footerLinks.WrapContents = false;
            footerLinks.BackColor = Theme.Background;
            footerLinks.Padding = new Padding(0, 6, 0, 0);
            footerLinks.Margin = new Padding(0);
            footer.Controls.Add(footerLinks);

            LinkLabel logLink = MakeLink("Open log");
            logLink.Click += OpenLogClick;
            footerLinks.Controls.Add(logLink);

            LinkLabel modsLink = MakeLink("First-person mods");
            modsLink.Margin = new Padding(0, 0, 16, 0);
            modsLink.Click += ModsClick;
            footerLinks.Controls.Add(modsLink);

            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Background;
            content.Padding = new Padding(24, 14, 24, 10);
            Controls.Add(content);
            content.BringToFront();

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.BackColor = Theme.Background;
            root.Margin = new Padding(0);
            root.Padding = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 98f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 172f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            content.Controls.Add(root);

            // Status cards
            TableLayoutPanel statusRow = new TableLayoutPanel();
            statusRow.Dock = DockStyle.Fill;
            statusRow.ColumnCount = 3;
            statusRow.RowCount = 1;
            statusRow.BackColor = Theme.Background;
            statusRow.Margin = new Padding(0, 0, 0, 12);
            statusRow.Padding = new Padding(0);
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.334f));
            statusRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.333f));
            statusRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.Controls.Add(statusRow, 0, 0);

            _gameCard = new StatusCard();
            _gameCard.Dock = DockStyle.Fill;
            _gameCard.Margin = new Padding(0, 0, 10, 0);
            statusRow.Controls.Add(_gameCard, 0, 0);

            _modCard = new StatusCard();
            _modCard.Dock = DockStyle.Fill;
            _modCard.Margin = new Padding(0, 0, 10, 0);
            statusRow.Controls.Add(_modCard, 1, 0);

            _viewerCard = new StatusCard();
            _viewerCard.Dock = DockStyle.Fill;
            _viewerCard.Margin = new Padding(0);
            statusRow.Controls.Add(_viewerCard, 2, 0);

            // Connections
            RoundedPanel connections = new RoundedPanel();
            connections.Dock = DockStyle.Fill;
            connections.Margin = new Padding(0, 0, 0, 12);
            root.Controls.Add(connections, 0, 1);

            TableLayoutPanel connLayout = new TableLayoutPanel();
            connLayout.Dock = DockStyle.Fill;
            connLayout.ColumnCount = 1;
            connLayout.RowCount = 5;
            connLayout.BackColor = Theme.Card;
            connLayout.Margin = new Padding(0);
            connLayout.Padding = new Padding(20, 11, 20, 11);
            connLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            connLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            connLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));
            connLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            connLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 18f));
            connLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36f));
            connections.Controls.Add(connLayout);

            Panel connTitleRow = new Panel();
            connTitleRow.Dock = DockStyle.Fill;
            connTitleRow.BackColor = Theme.Card;
            connTitleRow.Margin = new Padding(0);
            connLayout.Controls.Add(connTitleRow, 0, 0);

            Label connTitle = new Label();
            connTitle.Dock = DockStyle.Left;
            connTitle.AutoSize = true;
            connTitle.BackColor = Theme.Card;
            connTitle.ForeColor = Color.FromArgb(126, 220, 232);
            connTitle.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular);
            connTitle.Text = "CONNECTIONS";
            connTitle.TextAlign = ContentAlignment.MiddleLeft;
            connTitle.UseMnemonic = false;
            connTitleRow.Controls.Add(connTitle);

            LinkLabel rescanLink = MakeLink("Rescan");
            rescanLink.Dock = DockStyle.Right;
            rescanLink.TextAlign = ContentAlignment.MiddleRight;
            rescanLink.Click += RescanClick;
            connTitleRow.Controls.Add(rescanLink);

            Label gameLabel = new Label();
            gameLabel.Dock = DockStyle.Fill;
            gameLabel.AutoSize = false;
            gameLabel.BackColor = Theme.Card;
            gameLabel.ForeColor = Theme.Muted;
            gameLabel.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            gameLabel.Margin = new Padding(0);
            gameLabel.Text = "Game folder  -  contains MassEffectAndromeda.exe";
            gameLabel.TextAlign = ContentAlignment.MiddleLeft;
            gameLabel.UseMnemonic = false;
            connLayout.Controls.Add(gameLabel, 0, 1);

            TableLayoutPanel gameFieldRow = new TableLayoutPanel();
            gameFieldRow.Dock = DockStyle.Fill;
            gameFieldRow.ColumnCount = 2;
            gameFieldRow.RowCount = 1;
            gameFieldRow.BackColor = Theme.Card;
            gameFieldRow.Margin = new Padding(0);
            gameFieldRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            gameFieldRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88f));
            gameFieldRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            connLayout.Controls.Add(gameFieldRow, 0, 2);

            _gameInput = new InputBox();
            _gameInput.Dock = DockStyle.Fill;
            _gameInput.Margin = new Padding(0, 2, 8, 0);
            _gameInput.Box.Leave += delegate
            {
                if (!_initializing)
                {
                    RefreshStatus();
                }
            };
            gameFieldRow.Controls.Add(_gameInput, 0, 0);

            UiButton gameBrowse = new UiButton(ButtonKind.Secondary, "Browse");
            gameBrowse.Dock = DockStyle.Fill;
            gameBrowse.Margin = new Padding(0, 2, 0, 0);
            gameBrowse.Click += BrowseGameClick;
            gameFieldRow.Controls.Add(gameBrowse, 1, 0);

            Panel viewerLabelRow = new Panel();
            viewerLabelRow.Dock = DockStyle.Fill;
            viewerLabelRow.BackColor = Theme.Card;
            viewerLabelRow.Margin = new Padding(0);
            connLayout.Controls.Add(viewerLabelRow, 0, 3);

            Label viewerLabel = new Label();
            viewerLabel.Dock = DockStyle.Left;
            viewerLabel.AutoSize = true;
            viewerLabel.BackColor = Theme.Card;
            viewerLabel.ForeColor = Theme.Muted;
            viewerLabel.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            viewerLabel.Text = "Osiris viewer folder  -  contains osiris-vr-viewer.exe";
            viewerLabel.TextAlign = ContentAlignment.MiddleLeft;
            viewerLabel.UseMnemonic = false;
            viewerLabelRow.Controls.Add(viewerLabel);

            LinkLabel getOsirisLink = MakeLink("Get Osiris");
            getOsirisLink.Dock = DockStyle.Right;
            getOsirisLink.TextAlign = ContentAlignment.MiddleRight;
            getOsirisLink.Click += delegate { OpenExternal(Core.OsirisReleasesUrl); };
            viewerLabelRow.Controls.Add(getOsirisLink);

            TableLayoutPanel viewerFieldRow = new TableLayoutPanel();
            viewerFieldRow.Dock = DockStyle.Fill;
            viewerFieldRow.ColumnCount = 2;
            viewerFieldRow.RowCount = 1;
            viewerFieldRow.BackColor = Theme.Card;
            viewerFieldRow.Margin = new Padding(0);
            viewerFieldRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            viewerFieldRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 88f));
            viewerFieldRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            connLayout.Controls.Add(viewerFieldRow, 0, 4);

            _viewerInput = new InputBox();
            _viewerInput.Dock = DockStyle.Fill;
            _viewerInput.Margin = new Padding(0, 2, 8, 0);
            _viewerInput.Box.Leave += delegate
            {
                if (!_initializing)
                {
                    RefreshStatus();
                }
            };
            viewerFieldRow.Controls.Add(_viewerInput, 0, 0);

            UiButton viewerBrowse = new UiButton(ButtonKind.Secondary, "Browse");
            viewerBrowse.Dock = DockStyle.Fill;
            viewerBrowse.Margin = new Padding(0, 2, 0, 0);
            viewerBrowse.Click += BrowseViewerClick;
            viewerFieldRow.Controls.Add(viewerBrowse, 1, 0);

            // Launch card
            RoundedPanel launchCard = new RoundedPanel();
            launchCard.Dock = DockStyle.Fill;
            launchCard.Margin = new Padding(0);
            root.Controls.Add(launchCard, 0, 2);

            TableLayoutPanel launchLayout = new TableLayoutPanel();
            launchLayout.Dock = DockStyle.Fill;
            launchLayout.ColumnCount = 1;
            launchLayout.RowCount = 5;
            launchLayout.BackColor = Theme.Card;
            launchLayout.Margin = new Padding(0);
            launchLayout.Padding = new Padding(20, 10, 20, 10);
            launchLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            launchLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            launchLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48f));
            launchLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22f));
            launchLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            launchLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            launchCard.Controls.Add(launchLayout);

            Label launchTitle = new Label();
            launchTitle.Dock = DockStyle.Fill;
            launchTitle.AutoSize = false;
            launchTitle.BackColor = Theme.Card;
            launchTitle.ForeColor = Color.FromArgb(126, 220, 232);
            launchTitle.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular);
            launchTitle.Margin = new Padding(0);
            launchTitle.Text = "LAUNCH AND INSTALL";
            launchTitle.TextAlign = ContentAlignment.MiddleLeft;
            launchTitle.UseMnemonic = false;
            launchLayout.Controls.Add(launchTitle, 0, 0);

            FlowLayoutPanel buttonRow = new FlowLayoutPanel();
            buttonRow.Dock = DockStyle.Fill;
            buttonRow.BackColor = Theme.Card;
            buttonRow.WrapContents = false;
            buttonRow.AutoScroll = false;
            buttonRow.Margin = new Padding(0);
            buttonRow.Padding = new Padding(0);
            launchLayout.Controls.Add(buttonRow, 0, 1);

            _launchButton = new UiButton(ButtonKind.Accent, "Launch VR");
            _launchButton.Size = new Size(124, 38);
            _launchButton.Margin = new Padding(0, 2, 8, 0);
            _launchButton.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Regular);
            _launchButton.Click += LaunchClick;
            buttonRow.Controls.Add(_launchButton);

            _installButton = new UiButton(ButtonKind.Secondary, "Install / Repair Mod");
            _installButton.Size = new Size(164, 38);
            _installButton.Margin = new Padding(0, 2, 8, 0);
            _installButton.Click += InstallClick;
            buttonRow.Controls.Add(_installButton);

            _openOsirisButton = new UiButton(ButtonKind.Secondary, "Open Osiris");
            _openOsirisButton.Size = new Size(122, 38);
            _openOsirisButton.Margin = new Padding(0, 2, 8, 0);
            _openOsirisButton.Click += OpenOsirisClick;
            buttonRow.Controls.Add(_openOsirisButton);

            _removeButton = new UiButton(ButtonKind.Ghost, "Remove Mod");
            _removeButton.Size = new Size(114, 38);
            _removeButton.Margin = new Padding(0, 2, 8, 0);
            _removeButton.Click += RemoveModClick;
            buttonRow.Controls.Add(_removeButton);

            _modsButton = new UiButton(ButtonKind.Ghost, "First-person mods");
            _modsButton.Size = new Size(150, 38);
            _modsButton.Margin = new Padding(0, 2, 0, 0);
            _modsButton.Click += ModsClick;
            buttonRow.Controls.Add(_modsButton);

            Label guideTitle = new Label();
            guideTitle.Dock = DockStyle.Fill;
            guideTitle.AutoSize = false;
            guideTitle.BackColor = Theme.Card;
            guideTitle.ForeColor = Color.FromArgb(255, 160, 116);
            guideTitle.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular);
            guideTitle.Margin = new Padding(0);
            guideTitle.Text = "HOW TO PLAY";
            guideTitle.TextAlign = ContentAlignment.MiddleLeft;
            guideTitle.UseMnemonic = false;
            launchLayout.Controls.Add(guideTitle, 0, 2);

            Label guide = new Label();
            guide.Dock = DockStyle.Fill;
            guide.AutoSize = false;
            guide.BackColor = Theme.Card;
            guide.ForeColor = Theme.Muted;
            guide.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            guide.Margin = new Padding(0, 0, 0, 2);
            guide.AutoEllipsis = true;
            guide.UseMnemonic = false;
            guide.Text = "1. Connect your headset and start its OpenXR runtime (for example SteamVR or Meta Quest Link).\r\n"
                + "2. Click Install / Repair Mod once. It downloads the free Geo-11 mod, the Andromeda 3D fix, and Osiris VR Viewer (about 30 MB), checks them, and installs them.\r\n"
                + "3. Click Launch VR. Osiris opens first, then the game starts. Osiris picks up the geo-11 stream automatically; keep it on Full-SBS. Use Osiris head tracking for optional head-look with mouse or gamepad emulation.\r\n"
                + "Using first-person camera mods? Apply them in Frosty Mod Manager, start Osiris here, then launch from Frosty.";
            launchLayout.Controls.Add(guide, 0, 3);

            _messageLabel = new Label();
            _messageLabel.Dock = DockStyle.Fill;
            _messageLabel.AutoSize = false;
            _messageLabel.BackColor = Theme.Card;
            _messageLabel.ForeColor = Theme.Muted;
            _messageLabel.Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Regular);
            _messageLabel.Margin = new Padding(0);
            _messageLabel.TextAlign = ContentAlignment.MiddleLeft;
            _messageLabel.AutoEllipsis = true;
            _messageLabel.UseMnemonic = false;
            _messageLabel.Text = "Ready.";
            launchLayout.Controls.Add(_messageLabel, 0, 4);
        }

        private LinkLabel MakeLink(string text)
        {
            LinkLabel link = new LinkLabel();
            link.AutoSize = true;
            link.Text = text;
            link.BackColor = Theme.Background;
            link.LinkColor = Color.FromArgb(178, 198, 232);
            link.ActiveLinkColor = Theme.Cyan;
            link.VisitedLinkColor = Color.FromArgb(178, 198, 232);
            link.LinkBehavior = LinkBehavior.HoverUnderline;
            link.Font = new Font("Segoe UI", 8.25f, FontStyle.Regular);
            link.Margin = new Padding(0, 0, 0, 0);
            link.UseMnemonic = false;
            return link;
        }

        // ---------------------------------------------------------------
        // Startup and settings
        // ---------------------------------------------------------------

        private void MainFormLoad(object sender, EventArgs e)
        {
            _initializing = true;
            AppSettings settings = Core.LoadSettings(Core.SettingsPath);
            string gameDir = "";
            string savedGame = Core.CleanPath(settings.GamePath);
            GameInstall saved = Core.GameFromDirectory(savedGame);
            if (saved != null)
            {
                gameDir = saved.GameDirectory;
            }
            else
            {
                GameInstall detected = Core.DetectGame();
                if (detected != null)
                {
                    gameDir = detected.GameDirectory;
                }
            }
            _gameInput.Box.Text = gameDir;

            string savedViewer = Core.CleanPath(settings.ViewerPath);
            string viewerDir = Core.ResolveOsirisDirectory(savedViewer);
            if (viewerDir != null)
            {
                _viewerInput.Box.Text = viewerDir;
            }
            else if (savedViewer.Length > 0 && Directory.Exists(savedViewer))
            {
                _viewerInput.Box.Text = savedViewer;
            }
            else
            {
                _viewerInput.Box.Text = "";
            }
            _initializing = false;

            RefreshStatus();
            Core.AppendLog("Started MEA Free VR " + Core.AppVersion + ". Game: " + gameDir + "; Viewer: " + _viewerInput.Box.Text, Core.LogPath);
            if (gameDir.Length > 0)
            {
                SetMessage("Ready. Click Install / Repair Mod to set up the free VR stack.", Theme.Muted);
            }
            else
            {
                SetMessage("Game not detected. Click Browse to select your Mass Effect: Andromeda folder.", Theme.Warn);
            }
        }

        private void MainFormShown(object sender, EventArgs e)
        {
            if (_autoLaunch)
            {
                BeginInvoke((MethodInvoker)delegate { StartVr(); });
            }
        }

        private void MainFormClosing(object sender, FormClosingEventArgs e)
        {
            _launchTimer.Stop();
            SaveCurrentSettings();
            Core.AppendLog("Closed MEA Free VR.", Core.LogPath);
        }

        private void SaveCurrentSettings()
        {
            try
            {
                AppSettings settings = new AppSettings();
                settings.GamePath = _gameInput.Box.Text.Trim();
                settings.ViewerPath = _viewerInput.Box.Text.Trim();
                Core.SaveSettings(Core.SettingsPath, settings);
            }
            catch
            {
            }
        }

        // ---------------------------------------------------------------
        // Status
        // ---------------------------------------------------------------

        private void RefreshStatus()
        {
            _runtime = Core.DetectHeadsetRuntime();
            string gameText = _gameInput.Box.Text.Trim();
            GameInstall game = Core.GameFromDirectory(gameText);
            if (game != null)
            {
                _gameCard.Set("GAME", "Ready", game.IsSteam ? "Steam library detected." : "Direct launch (EA app / Origin).", Theme.Good);
            }
            else if (gameText.Length == 0)
            {
                _gameCard.Set("GAME", "Not detected", "Click Browse to find your game folder.", Theme.Warn);
            }
            else
            {
                _gameCard.Set("GAME", "Not found", "MassEffectAndromeda.exe is not in this folder.", Theme.Bad);
            }

            string inspectDir = game != null ? game.GameDirectory : gameText;
            ModInspection mod = Core.InspectMod(inspectDir, Core.ModStatePath, Core.BackupDirectory);
            if (mod.State == ModState.Managed)
            {
                _modCard.Set("GEO-11 MOD", "Installed", "Katanga VR is ready.", Theme.Good);
            }
            else if (mod.State == ModState.Detected)
            {
                _modCard.Set("GEO-11 MOD", "Detected", "External Geo-11 install found.", Theme.Good);
            }
            else if (mod.State == ModState.Partial)
            {
                _modCard.Set("GEO-11 MOD", "Needs repair", "Incomplete or modified install.", Theme.Bad);
            }
            else
            {
                _modCard.Set("GEO-11 MOD", "Not installed", "Click Install / Repair Mod.", Theme.Warn);
            }

            string viewerText = _viewerInput.Box.Text.Trim();
            string viewerDir = Core.FindOsirisInFolder(viewerText);
            if (viewerDir == null)
            {
                _viewerCard.Set("OSIRIS VIEWER", viewerText.Length == 0 ? "Not installed" : "Not found", "Install / Repair Mod adds the free viewer.", Theme.Warn);
            }
            else if (_runtime.Installed && _runtime.Running)
            {
                _viewerCard.Set("OSIRIS VIEWER", "Ready", "OpenXR: " + _runtime.Name + " is running.", Theme.Good);
            }
            else if (_runtime.Installed)
            {
                _viewerCard.Set("OSIRIS VIEWER", "Start runtime", "Start " + _runtime.Name + " first.", Theme.Warn);
            }
            else
            {
                _viewerCard.Set("OSIRIS VIEWER", "Runtime not ready", "No active OpenXR runtime found.", Theme.Bad);
            }

            _removeButton.Enabled = mod.State == ModState.Managed;
        }

        private void SetMessage(string text, Color color)
        {
            _messageLabel.Text = text ?? "";
            _messageLabel.ForeColor = color;
        }

        private void ShowGameMissing()
        {
            SetMessage("Game not found. Click Browse to select the folder with MassEffectAndromeda.exe.", Theme.Bad);
            MessageBox.Show(
                this,
                "Mass Effect: Andromeda was not found.\r\n\r\nClick Browse and select the folder that contains MassEffectAndromeda.exe.",
                "MEA Free VR",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            _gameInput.Box.Focus();
        }

        // ---------------------------------------------------------------
        // Launch flow
        // ---------------------------------------------------------------

        private void LaunchClick(object sender, EventArgs e)
        {
            StartVr();
        }

        private void StartVr()
        {
            if (_pendingLaunch)
            {
                return;
            }
            GameInstall game = Core.GameFromDirectory(_gameInput.Box.Text);
            if (game == null)
            {
                ShowGameMissing();
                return;
            }
            if (Core.IsGameRunning())
            {
                SetMessage("Mass Effect: Andromeda is already running. Switch to the game window.", Theme.Warn);
                MessageBox.Show(this, "Mass Effect: Andromeda is already running.", "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            ModInspection mod = Core.InspectMod(game.GameDirectory, Core.ModStatePath, Core.BackupDirectory);
            if (mod.State == ModState.NotInstalled || mod.State == ModState.Partial)
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "The free Geo-11 VR mod is not installed yet (or needs repair).\r\n\r\nInstall it now? This downloads about 30 MB from the official sources.",
                    "MEA Free VR",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
                if (!RunInstallFlow())
                {
                    return;
                }
                mod = Core.InspectMod(game.GameDirectory, Core.ModStatePath, Core.BackupDirectory);
                if (mod.State == ModState.NotInstalled || mod.State == ModState.Partial)
                {
                    SetMessage("The mod is still not ready. Click Install / Repair Mod for details.", Theme.Bad);
                    return;
                }
            }

            string viewerDir = EnsureViewerForLaunch();
            if (viewerDir == null)
            {
                return;
            }

            SaveCurrentSettings();
            _runtime = Core.DetectHeadsetRuntime();
            if (!_runtime.Installed || !_runtime.Running)
            {
                string message = "No running OpenXR runtime was detected.\r\n\r\n" + _runtime.Detail + "\r\n\r\nStart your headset and its runtime first. Launch anyway?";
                if (MessageBox.Show(this, message, "MEA Free VR", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    SetMessage("Start your OpenXR runtime, then click Launch VR again.", Theme.Warn);
                    return;
                }
            }

            if (!StartOsiris(viewerDir))
            {
                return;
            }

            _launchButton.Enabled = false;
            _pendingLaunch = true;
            _launchTimer.Stop();
            _launchTimer.Start();
            SetMessage("Osiris started. The game will launch in a moment...", Theme.Warn);
        }

        private void LaunchTimerTick(object sender, EventArgs e)
        {
            _launchTimer.Stop();
            LaunchGame();
        }

        private void LaunchGame()
        {
            _pendingLaunch = false;
            _launchButton.Enabled = true;
            GameInstall game = Core.GameFromDirectory(_gameInput.Box.Text);
            if (game == null)
            {
                ShowGameMissing();
                return;
            }
            try
            {
                if (game.IsSteam)
                {
                    Process.Start("steam://rungameid/" + Core.SteamAppId);
                }
                else
                {
                    ProcessStartInfo info = new ProcessStartInfo(game.ExecutablePath);
                    info.WorkingDirectory = game.GameDirectory;
                    info.UseShellExecute = true;
                    Process.Start(info);
                }
                Core.AppendLog("Launched game: " + game.ExecutablePath, Core.LogPath);
                SetMessage("Game launched. Put on your headset. Osiris should switch to the full-res geo-11 stream.", Theme.Good);
            }
            catch (Exception ex)
            {
                Core.AppendLog("Game launch failed: " + ex, Core.LogPath);
                SetMessage("Could not launch the game: " + Shorten(ex.Message, 80), Theme.Bad);
                MessageBox.Show(this, "Could not launch the game:\r\n\r\n" + ex.Message, "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string EnsureViewerForLaunch()
        {
            string viewerDir = Core.FindOsirisInFolder(_viewerInput.Box.Text);
            if (viewerDir != null)
            {
                return viewerDir;
            }

            DialogResult answer = MessageBox.Show(
                this,
                "Osiris VR Viewer is not installed yet.\r\n\r\nDownload and install it now? It is free and about 11 MB.",
                "Osiris VR Viewer",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return null;
            }

            string targetDir = Core.DefaultViewerDirectory;
            if (!RunViewerInstallFlow(targetDir))
            {
                return null;
            }
            _viewerInput.Box.Text = targetDir;
            SaveCurrentSettings();
            RefreshStatus();
            return Core.FindOsirisInFolder(targetDir);
        }

        private bool StartOsiris(string viewerDir)
        {
            if (Core.IsProcessRunning("osiris-vr-viewer") || Core.IsProcessRunning("osiris-gui"))
            {
                Core.AppendLog("Osiris was already running.", Core.LogPath);
                return true;
            }
            string exe = Path.Combine(viewerDir, Core.OsirisViewerExe);
            try
            {
                ProcessStartInfo info = new ProcessStartInfo(exe);
                info.WorkingDirectory = viewerDir;
                info.UseShellExecute = true;
                Process.Start(info);
                Core.AppendLog("Started Osiris: " + exe, Core.LogPath);
                return true;
            }
            catch (Exception ex)
            {
                Core.AppendLog("Could not start Osiris: " + ex, Core.LogPath);
                SetMessage("Could not start Osiris: " + Shorten(ex.Message, 80), Theme.Bad);
                MessageBox.Show(this, "Could not start Osiris VR Viewer:\r\n\r\n" + ex.Message, "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        // ---------------------------------------------------------------
        // Install, viewer, and remove flows
        // ---------------------------------------------------------------

        private void InstallClick(object sender, EventArgs e)
        {
            RunInstallFlow();
        }

        private bool RunInstallFlow()
        {
            GameInstall game = Core.GameFromDirectory(_gameInput.Box.Text);
            if (game == null)
            {
                ShowGameMissing();
                return false;
            }

            string viewerDir = Core.CleanPath(_viewerInput.Box.Text);
            if (viewerDir.Length == 0)
            {
                viewerDir = Core.DefaultViewerDirectory;
            }
            bool viewerExists = Core.FindOsirisInFolder(viewerDir) != null;
            string intro = "Downloads and installs the free Geo-11 Katanga VR files and the Andromeda 3D fix"
                + (viewerExists ? ". The Osiris viewer is already installed." : ", plus Osiris VR Viewer.")
                + " Existing Geo-11 files are backed up first.";
            string installedViewer = viewerDir;

            ProgressForm progress = new ProgressForm(
                "Install free VR mod",
                intro,
                delegate(Action<int, string> report)
                {
                    installedViewer = StackInstaller.EnsureStackInstalled(game.GameDirectory, viewerDir, Core.DataDirectory, report);
                });
            if (Icon != null)
            {
                progress.Icon = Icon;
            }
            progress.ShowDialog(this);

            if (progress.Error != null)
            {
                Core.AppendLog("Install failed: " + progress.Error, Core.LogPath);
                SetMessage("Install failed: " + Shorten(progress.Error.Message, 84), Theme.Bad);
                MessageBox.Show(this, "The install did not finish.\r\n\r\n" + progress.Error.Message, "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                RefreshStatus();
                return false;
            }

            _initializing = true;
            _viewerInput.Box.Text = installedViewer;
            _initializing = false;
            SaveCurrentSettings();
            RefreshStatus();
            Core.AppendLog("Install complete. Game: " + game.GameDirectory + "; Viewer: " + installedViewer, Core.LogPath);
            SetMessage("Free VR stack installed. Connect your headset, then click Launch VR.", Theme.Good);
            return true;
        }

        private bool RunViewerInstallFlow(string targetDir)
        {
            string installedViewer = targetDir;
            ProgressForm progress = new ProgressForm(
                "Install Osiris VR Viewer",
                "Downloads and installs the free Osiris VR Viewer (about 11 MB). You can tune its settings inside the viewer.",
                delegate(Action<int, string> report)
                {
                    installedViewer = Core.CleanPath(targetDir);
                    StackInstaller.InstallViewerOnly(installedViewer, Core.DataDirectory, report);
                });
            if (Icon != null)
            {
                progress.Icon = Icon;
            }
            progress.ShowDialog(this);

            if (progress.Error != null)
            {
                Core.AppendLog("Viewer install failed: " + progress.Error, Core.LogPath);
                SetMessage("Viewer install failed: " + Shorten(progress.Error.Message, 76), Theme.Bad);
                MessageBox.Show(this, "Osiris VR Viewer could not be installed.\r\n\r\n" + progress.Error.Message, "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                RefreshStatus();
                return false;
            }

            _initializing = true;
            _viewerInput.Box.Text = installedViewer;
            _initializing = false;
            SaveCurrentSettings();
            RefreshStatus();
            Core.AppendLog("Osiris viewer installed: " + installedViewer, Core.LogPath);
            SetMessage("Osiris VR Viewer installed.", Theme.Good);
            return true;
        }

        private void OpenOsirisClick(object sender, EventArgs e)
        {
            string viewerDir = Core.FindOsirisInFolder(_viewerInput.Box.Text);
            if (viewerDir == null)
            {
                DialogResult answer = MessageBox.Show(
                    this,
                    "Osiris VR Viewer is not installed yet.\r\n\r\nDownload and install it now? It is free and about 11 MB.",
                    "Osiris VR Viewer",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);
                if (answer != DialogResult.Yes)
                {
                    return;
                }
                if (!RunViewerInstallFlow(Core.DefaultViewerDirectory))
                {
                    return;
                }
                viewerDir = Core.FindOsirisInFolder(_viewerInput.Box.Text);
                if (viewerDir == null)
                {
                    return;
                }
            }
            _runtime = Core.DetectHeadsetRuntime();
            if (!_runtime.Installed || !_runtime.Running)
            {
                string message = "No running OpenXR runtime was detected.\r\n\r\n" + _runtime.Detail + "\r\n\r\nStart your headset runtime first. Start Osiris anyway?";
                if (MessageBox.Show(this, message, "MEA Free VR", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                {
                    SetMessage("Start your OpenXR runtime, then click Open Osiris again.", Theme.Warn);
                    return;
                }
            }
            if (StartOsiris(viewerDir))
            {
                SetMessage("Osiris viewer started. Launch VR, or start the game from Frosty Mod Manager.", Theme.Good);
            }
        }

        private void RemoveModClick(object sender, EventArgs e)
        {
            GameInstall game = Core.GameFromDirectory(_gameInput.Box.Text);
            if (game == null)
            {
                ShowGameMissing();
                return;
            }
            ModInspection mod = Core.InspectMod(game.GameDirectory, Core.ModStatePath, Core.BackupDirectory);
            if (mod.State == ModState.Detected)
            {
                MessageBox.Show(
                    this,
                    "These Geo-11 files were not installed by MEA Free VR, so they were not changed.\r\n\r\nRemove that install with the tool that installed it.",
                    "MEA Free VR",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            if (mod.State != ModState.Managed)
            {
                MessageBox.Show(this, "No managed Geo-11 mod install was found in the game folder.", "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (Core.IsGameRunning())
            {
                MessageBox.Show(this, "Close Mass Effect: Andromeda before removing the mod.", "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            DialogResult answer = MessageBox.Show(
                this,
                "Remove the Geo-11 stereo files from the game folder and restore the original files that were backed up?\r\n\r\nGame saves, Frosty mods, and the Osiris viewer are not touched.",
                "Remove Geo-11 mod",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return;
            }
            try
            {
                RemoveResult result = StackInstaller.RemoveModInstall(Core.ModStatePath, Core.BackupDirectory);
                Core.AppendLog("Removed Geo-11 mod. Deleted: " + result.DeletedFiles + "; restored: " + result.RestoredFiles + "; game: " + result.GameDirectory, Core.LogPath);
                RefreshStatus();
                SetMessage("Geo-11 mod removed. Restored " + result.RestoredFiles + " original file(s).", Theme.Good);
                MessageBox.Show(
                    this,
                    "The Geo-11 mod was removed from:\r\n" + result.GameDirectory + "\r\n\r\nDeleted " + result.DeletedFiles + " mod files and restored " + result.RestoredFiles + " original files.",
                    "MEA Free VR",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Core.AppendLog("Remove failed: " + ex, Core.LogPath);
                SetMessage("Could not remove the mod: " + Shorten(ex.Message, 80), Theme.Bad);
                MessageBox.Show(this, "Could not remove the mod:\r\n\r\n" + ex.Message, "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Error);
                RefreshStatus();
            }
        }

        // ---------------------------------------------------------------
        // Browsing, rescan, links
        // ---------------------------------------------------------------

        private void BrowseGameClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the Mass Effect: Andromeda game folder (the one with MassEffectAndromeda.exe).";
                dialog.ShowNewFolderButton = false;
                string current = Core.CleanPath(_gameInput.Box.Text);
                if (current.Length > 0 && Directory.Exists(current))
                {
                    dialog.SelectedPath = current;
                }
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                GameInstall game = Core.GameFromDirectory(dialog.SelectedPath);
                if (game == null)
                {
                    MessageBox.Show(
                        this,
                        "MassEffectAndromeda.exe was not found in that folder or its immediate subfolders.",
                        "MEA Free VR",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }
                _gameInput.Box.Text = game.GameDirectory;
                SaveCurrentSettings();
                RefreshStatus();
                SetMessage("Game folder set. Click Install / Repair Mod to install or repair the free VR stack.", Theme.Good);
            }
        }

        private void BrowseViewerClick(object sender, EventArgs e)
        {
            using (FolderBrowserDialog dialog = new FolderBrowserDialog())
            {
                dialog.Description = "Select the Osiris VR Viewer folder (the one with osiris-vr-viewer.exe).";
                dialog.ShowNewFolderButton = false;
                string current = Core.CleanPath(_viewerInput.Box.Text);
                if (current.Length > 0 && Directory.Exists(current))
                {
                    dialog.SelectedPath = current;
                }
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }
                string viewerDir = Core.FindOsirisInFolder(dialog.SelectedPath);
                if (viewerDir == null)
                {
                    MessageBox.Show(
                        this,
                        "osiris-gui.exe and osiris-vr-viewer.exe were not found in that folder or its immediate subfolders.",
                        "MEA Free VR",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }
                _viewerInput.Box.Text = viewerDir;
                SaveCurrentSettings();
                RefreshStatus();
                SetMessage("Osiris viewer folder set.", Theme.Good);
            }
        }

        private void RescanClick(object sender, EventArgs e)
        {
            bool changed = false;
            GameInstall detected = Core.DetectGame();
            if (detected != null && !Core.PathsEqual(_gameInput.Box.Text, detected.GameDirectory))
            {
                _gameInput.Box.Text = detected.GameDirectory;
                changed = true;
            }
            if (Core.FindOsirisInFolder(_viewerInput.Box.Text) == null)
            {
                string resolved = Core.ResolveOsirisDirectory("");
                if (resolved != null)
                {
                    _viewerInput.Box.Text = resolved;
                    changed = true;
                }
            }
            SaveCurrentSettings();
            RefreshStatus();
            SetMessage(changed ? "Rescan complete. Paths updated." : "Rescan complete. No new installs found.", changed ? Theme.Good : Theme.Muted);
        }

        private void OpenLogClick(object sender, EventArgs e)
        {
            Core.AppendLog("Log opened by user.", Core.LogPath);
            try
            {
                Process.Start("notepad.exe", "\"" + Core.LogPath + "\"");
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Could not open the log file:\r\n" + Core.LogPath + "\r\n\r\n" + ex.Message, "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void ModsClick(object sender, EventArgs e)
        {
            using (FirstPersonForm form = new FirstPersonForm(Icon))
            {
                form.ShowDialog(this);
            }
        }

        private void OpenExternal(string url)
        {
            if (!Core.OpenUrl(url))
            {
                MessageBox.Show(this, "Could not open the link:\r\n" + url, "MEA Free VR", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static string Shorten(string text, int maxLength)
        {
            if (string.IsNullOrEmpty(text))
            {
                return "";
            }
            string single = text.Replace("\r", " ").Replace("\n", " ").Trim();
            if (single.Length <= maxLength)
            {
                return single;
            }
            return single.Substring(0, Math.Max(0, maxLength - 3)) + "...";
        }
    }
}
