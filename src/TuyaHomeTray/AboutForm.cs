using System.Diagnostics;

namespace TuyaHomeTray;

/// <summary>Help > About window: logo, version, links and disclaimer.</summary>
internal sealed class AboutForm : Form
{
    public AboutForm(Icon appIcon)
    {
        Text = "About Tuya Home Tray";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        BackColor = Theme.Background;
        Padding = new Padding(16);
        Icon = appIcon;

        var layout = new TableLayoutPanel
        {
            AutoSize = true,
            ColumnCount = 2,
            RowCount = 1,
            Dock = DockStyle.Fill,
        };

        var logo = new PictureBox
        {
            Image = new Icon(appIcon, 64, 64).ToBitmap(),
            Size = new Size(64, 64),
            SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 0, 16, 0),
        };

        var text = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
        };

        text.Controls.Add(new Label
        {
            Text = "Tuya Home Tray",
            AutoSize = true,
            Font = new Font(Font.FontFamily, 14f, FontStyle.Bold),
            ForeColor = Theme.AccentDark,
        });
        text.Controls.Add(new Label { Text = $"Version {UpdateChecker.CurrentVersion}", AutoSize = true, ForeColor = Theme.Text });
        text.Controls.Add(new Label
        {
            Text = "Control your Tuya Smart / Smart Life devices\nfrom the Windows tray.",
            AutoSize = true,
            ForeColor = Theme.Text,
            Margin = new Padding(3, 10, 3, 3),
        });

        var link = new LinkLabel { Text = UpdateChecker.RepositoryUrl, AutoSize = true, LinkColor = Theme.AccentDark };
        link.LinkClicked += (_, _) => Process.Start(new ProcessStartInfo(UpdateChecker.RepositoryUrl) { UseShellExecute = true });
        text.Controls.Add(link);

        text.Controls.Add(new Label
        {
            Text = "MIT License. Not affiliated with or endorsed by Tuya.\nInspired by mgkha/Win-TuyaSmart.",
            AutoSize = true,
            ForeColor = Theme.MutedText,
            Margin = new Padding(3, 10, 3, 3),
        });

        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Size = new Size(90, 30), Margin = new Padding(3, 14, 3, 3) };
        Theme.StylePrimary(ok);
        text.Controls.Add(ok);
        AcceptButton = ok;

        layout.Controls.Add(logo, 0, 0);
        layout.Controls.Add(text, 1, 0);
        Controls.Add(layout);
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        Theme.ApplyTitleBar(Handle);
    }
}
