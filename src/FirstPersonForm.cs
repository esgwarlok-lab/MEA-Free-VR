using System;
using System.Drawing;
using System.Windows.Forms;

namespace MeaFreeVr
{
    public sealed class FirstPersonForm : Form
    {
        public FirstPersonForm(Icon icon)
        {
            Text = "First-person mods (optional)";
            if (icon != null)
            {
                Icon = icon;
            }
            ClientSize = new Size(700, 620);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Theme.Background;
            Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96f, 96f);

            HeaderPanel header = new HeaderPanel(
                "OPTIONAL COMMUNITY MODS",
                "First-person mods",
                "Add a first-person camera. Not included and not required for stereo VR.",
                "",
                21f);
            header.Dock = DockStyle.Top;
            header.Height = 96;
            Controls.Add(header);

            Panel content = new Panel();
            content.Dock = DockStyle.Fill;
            content.BackColor = Theme.Background;
            content.Padding = new Padding(22, 12, 22, 14);
            Controls.Add(content);
            content.BringToFront();

            TableLayoutPanel layout = new TableLayoutPanel();
            layout.Dock = DockStyle.Fill;
            layout.ColumnCount = 1;
            layout.RowCount = 4;
            layout.BackColor = Theme.Background;
            layout.Margin = new Padding(0);
            layout.Padding = new Padding(0);
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 214f));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42f));
            content.Controls.Add(layout);

            Label intro = new Label();
            intro.Dock = DockStyle.Fill;
            intro.AutoSize = false;
            intro.BackColor = Theme.Background;
            intro.ForeColor = Theme.Muted;
            intro.Font = new Font("Segoe UI", 9f, FontStyle.Regular);
            intro.Margin = new Padding(0, 0, 0, 6);
            intro.Text = "These free camera mods make Andromeda feel closer to a VR game. They are installed with Frosty Mod Manager.";
            intro.UseMnemonic = false;
            layout.Controls.Add(intro, 0, 0);

            RoundedPanel linksCard = new RoundedPanel();
            linksCard.Dock = DockStyle.Fill;
            linksCard.Margin = new Padding(0, 2, 0, 8);
            linksCard.Padding = new Padding(16, 10, 16, 10);
            layout.Controls.Add(linksCard, 0, 1);

            TableLayoutPanel linkLayout = new TableLayoutPanel();
            linkLayout.Dock = DockStyle.Fill;
            linkLayout.ColumnCount = 1;
            linkLayout.RowCount = 5;
            linkLayout.BackColor = Theme.Card;
            linkLayout.Margin = new Padding(0);
            linkLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            linkLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            linkLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            linkLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            linkLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            linkLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38f));
            linksCard.Controls.Add(linkLayout);

            Label linksTitle = new Label();
            linksTitle.Dock = DockStyle.Fill;
            linksTitle.AutoSize = false;
            linksTitle.BackColor = Theme.Card;
            linksTitle.ForeColor = Color.FromArgb(255, 160, 116);
            linksTitle.Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Regular);
            linksTitle.Margin = new Padding(0);
            linksTitle.Text = "GET THE MODS AND FROSTY MOD MANAGER";
            linksTitle.TextAlign = ContentAlignment.MiddleLeft;
            linksTitle.UseMnemonic = false;
            linkLayout.Controls.Add(linksTitle, 0, 0);

            AddLinkButton(linkLayout, 1, "First Person Toggle  -  Nexus Mods 771  >", Core.FirstPersonToggleUrl);
            AddLinkButton(linkLayout, 2, "First Person Exploration  -  Nexus Mods 848  >", Core.FirstPersonExplorationUrl);
            AddLinkButton(linkLayout, 3, "First Person Conversations  -  Nexus Mods 845  >", Core.FirstPersonConversationUrl);
            AddLinkButton(linkLayout, 4, "Frosty Mod Manager  -  GitHub releases  >", Core.FrostyReleasesUrl);

            Label note = new Label();
            note.Dock = DockStyle.Fill;
            note.AutoSize = false;
            note.BackColor = Theme.Background;
            note.ForeColor = Theme.Muted;
            note.Font = new Font("Segoe UI", 8.75f, FontStyle.Regular);
            note.Margin = new Padding(0, 0, 0, 4);
            note.Text = "How to apply\r\n"
                + "1. Download a mod from Nexus Mods (free account) and Frosty Mod Manager from GitHub.\r\n"
                + "2. Unpack Frosty Mod Manager, run FrostyModManager.exe as administrator, and select Mass Effect: Andromeda.\r\n"
                + "3. Drag the mod file into Frosty, then click Apply Mod(s).\r\n"
                + "4. Start Osiris with Open Osiris Viewer in MEA Free VR. Then launch the game from Frosty Mod Manager. Frosty's launch is required for camera mods to load; Geo-11 still loads when Frosty starts the game.\r\n\r\n"
                + "Frosty works best with the Steam version. The EA app version may need extra FrostyFix steps. If you run the game as administrator, run Osiris as administrator too, so head tracking can reach the game.\r\n\r\n"
                + "These mods are not included and are not needed for stereo VR. All credits go to their authors.";
            note.UseMnemonic = false;
            layout.Controls.Add(note, 0, 2);

            TableLayoutPanel closeRow = new TableLayoutPanel();
            closeRow.Dock = DockStyle.Fill;
            closeRow.ColumnCount = 2;
            closeRow.RowCount = 1;
            closeRow.BackColor = Theme.Background;
            closeRow.Margin = new Padding(0);
            closeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            closeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 112f));
            closeRow.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            layout.Controls.Add(closeRow, 0, 3);

            UiButton closeButton = new UiButton(ButtonKind.Secondary, "Close");
            closeButton.Dock = DockStyle.Fill;
            closeButton.Margin = new Padding(0, 6, 0, 0);
            closeButton.Click += delegate { Close(); };
            closeRow.Controls.Add(closeButton, 1, 0);
            CancelButton = closeButton;
        }

        private void AddLinkButton(TableLayoutPanel layout, int row, string text, string url)
        {
            UiButton button = new UiButton(ButtonKind.Secondary, text);
            button.Dock = DockStyle.Fill;
            button.Margin = new Padding(0, 0, 0, 4);
            button.Click += delegate
            {
                if (!Core.OpenUrl(url))
                {
                    MessageBox.Show(this, "Could not open the link:\r\n" + url, "First-person mods", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            };
            layout.Controls.Add(button, 0, row);
        }
    }
}
