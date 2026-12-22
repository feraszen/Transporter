using System.Globalization;
using System.Diagnostics;

namespace Transporter;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        var english = CultureInfo.GetCultureInfo("en-US");
        CultureInfo.DefaultThreadCurrentCulture = english;
        CultureInfo.DefaultThreadCurrentUICulture = english;
        ApplicationConfiguration.Initialize();
        Application.ThreadException += (_, e) => MessageBox.Show(
            "The operation could not be completed. Check the connection and try again.\n\n" + e.Exception.Message,
            "Transporter", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        Application.Run(new MainForm());
    }
}

internal sealed record ShellEntry(string Name, object Item, bool IsFolder)
{
    public override string ToString() => Name;
}

internal sealed class MainForm : Form
{
    private readonly ComboBox devices = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 255 };
    private readonly ComboBox mode = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 235 };
    private readonly Button refresh = MakeButton("Refresh devices");
    private readonly Button back = MakeButton("Back");
    private readonly Button download = MakeButton("Copy to PC");
    private readonly Button upload = MakeButton("Send to this folder");
    private readonly Button explorer = MakeButton("Open in Explorer");
    private readonly Button selectAll = MakeButton("Select all");
    private readonly Button clearSelection = MakeButton("Clear selection");
    private readonly Button updates = MakeButton("Check for updates");
    private readonly CancellationTokenSource lifetime = new();
    private readonly Label selectionCount = new() { AutoSize = true, Margin = new Padding(12) };
    private readonly ListView files = new()
    {
        View = View.Details, FullRowSelect = true, MultiSelect = true, CheckBoxes = true,
        HideSelection = false, Dock = DockStyle.Fill, RightToLeftLayout = false,
        BackColor = Color.White, BorderStyle = BorderStyle.None
    };
    private readonly Label breadcrumb = new() { AutoSize = true, MaximumSize = new Size(1000, 0) };
    private readonly Label notice = new() { AutoSize = true, MaximumSize = new Size(1000, 0), ForeColor = Color.FromArgb(70, 80, 100) };
    private readonly Label status = new() { AutoSize = true, MaximumSize = new Size(1000, 0) };
    private readonly Stack<(object Folder, string Path)> parents = new();
    private object? shell;
    private object? currentFolder;
    private string currentPath = "";
    private bool scanning;
    private bool transferring;
    private bool updatingSelection;
    private bool appleDevice;
    private bool checkingUpdates;

    public MainForm()
    {
        Text = "Transporter";
        Size = new Size(1050, 750);
        MinimumSize = new Size(820, 620);
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10);
        RightToLeft = RightToLeft.No;
        RightToLeftLayout = false;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        BackColor = Color.FromArgb(243, 246, 250);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7, Padding = new Padding(22) };
        for (int i = 0; i < 7; i++) layout.RowStyles.Add(new RowStyle(i == 4 ? SizeType.Percent : SizeType.AutoSize, i == 4 ? 100 : 0));
        var header = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        using (var imageStream = typeof(MainForm).Assembly.GetManifestResourceStream("Transporter.Icon.png"))
        {
            if (imageStream is not null)
            {
                using var source = new Bitmap(imageStream);
                header.Controls.Add(new PictureBox { Size = new Size(72, 72), SizeMode = PictureBoxSizeMode.Zoom,
                    Image = new Bitmap(source), Margin = new Padding(0, 0, 12, 4) });
            }
        }
        header.Controls.Add(new Label { Text = "Transporter", AutoSize = true, Margin = new Padding(0, 10, 0, 0),
            Font = new Font("Segoe UI", 25, FontStyle.Bold), ForeColor = Color.FromArgb(19, 65, 125) });
        updates.Margin = new Padding(24, 18, 0, 0);
        header.Controls.Add(updates);
        layout.Controls.Add(header, 0, 0);
        var top = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 8, 0, 8) };
        mode.Items.AddRange(new object[] { "Read only / iPhone", "Android - two-way transfer" });
        mode.SelectedIndex = 0;
        top.Controls.AddRange(new Control[] { devices, refresh, mode });
        layout.Controls.Add(top, 0, 1);
        notice.Text = "Unlock your phone and connect a data cable. Android: select File transfer. iPhone: allow access or trust this computer.";
        notice.Margin = new Padding(3, 5, 3, 14);
        layout.Controls.Add(notice, 0, 2);
        var nav = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight };
        nav.Controls.AddRange(new Control[] { back, explorer, breadcrumb });
        layout.Controls.Add(nav, 0, 3);
        files.Columns.Add("Name", 620);
        files.Columns.Add("Type", 120);
        layout.Controls.Add(files, 0, 4);
        var actions = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, Padding = new Padding(0, 12, 0, 6) };
        actions.Controls.AddRange(new Control[] { download, upload, selectAll, clearSelection, selectionCount });
        layout.Controls.Add(actions, 0, 5);
        status.Text = "No account or internet connection required. Files are copied; originals are kept.";
        layout.Controls.Add(status, 0, 6);
        Controls.Add(layout);

        refresh.Click += (_, _) => Safe(ScanDevices);
        devices.SelectedIndexChanged += (_, _) => { if (!scanning) Safe(OpenDevice); };
        mode.SelectedIndexChanged += (_, _) => UpdateActions();
        files.SelectedIndexChanged += (_, _) => { if (!updatingSelection) UpdateActions(); };
        files.ItemChecked += (_, _) => { if (!updatingSelection) UpdateActions(); };
        files.DoubleClick += (_, _) => Safe(OpenSelectedFolder);
        files.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) Safe(OpenSelectedFolder); };
        back.Click += (_, _) => Safe(GoBack);
        explorer.Click += (_, _) => Safe(OpenExplorer);
        download.Click += (_, _) => Safe(Download);
        upload.Click += (_, _) => Safe(Upload);
        updates.Click += async (_, _) => await CheckForUpdatesAsync();
        selectAll.Click += (_, _) => SetAllChecked(true);
        clearSelection.Click += (_, _) => SetAllChecked(false);
        files.KeyDown += (_, e) =>
        {
            if (e.Control && e.KeyCode == Keys.A) { SetAllChecked(true); e.SuppressKeyPress = true; }
        };
        FormClosing += (_, e) => { if (transferring) e.Cancel = true; };
        FormClosed += (_, _) => { lifetime.Cancel(); lifetime.Dispose(); };
        Shown += (_, _) => Safe(ScanDevices);
        UpdateActions();
    }

    private static Button MakeButton(string text) => new()
    {
        Text = text, AutoSize = true, MinimumSize = new Size(100, 38),
        BackColor = Color.White, FlatStyle = FlatStyle.Flat, Margin = new Padding(4)
    };

    private void Safe(Action action)
    {
        if (transferring) return;
        try { UseWaitCursor = true; action(); }
        catch (Exception ex)
        {
            status.Text = "The operation could not be completed. See the error details. Keep your originals until you verify the copies.";
            MessageBox.Show(this, status.Text + "\n\n" + ex.Message, "Transporter", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        finally { UseWaitCursor = false; UpdateActions(); }
    }

    private void ScanDevices()
    {
        scanning = true;
        try
        {
            devices.Items.Clear();
            files.Items.Clear();
            currentFolder = null;
            parents.Clear();
            breadcrumb.Text = "";
            shell ??= Activator.CreateInstance(Type.GetTypeFromProgID("Shell.Application")
                ?? throw new InvalidOperationException("Windows Shell is not available."))!;
            dynamic computer = ((dynamic)shell).NameSpace(17); // ssfDRIVES / This PC
            foreach (dynamic item in computer.Items())
            {
                // Portable devices are virtual folders; ordinary local/network drives are excluded.
                if ((bool)item.IsFolder && !(bool)item.IsFileSystem)
                    devices.Items.Add(new ShellEntry((string)item.Name, (object)item, true));
            }
            if (devices.Items.Count > 0) devices.SelectedIndex = 0;
            status.Text = devices.Items.Count == 0
                ? "No phone found. Unlock it and try a data cable. The device must appear under This PC in Windows Explorer."
                : "Open a phone folder, check the items you want or choose Select all, then copy them together.";
        }
        finally { scanning = false; }
        if (devices.SelectedItem != null) OpenDevice();
    }

    private void OpenDevice()
    {
        currentFolder = null;
        files.Items.Clear();
        parents.Clear();
        currentPath = "";
        appleDevice = false;
        breadcrumb.Text = "";
        // Every newly selected device starts read-only; writing needs an explicit Android choice.
        mode.SelectedIndex = 0;
        if (devices.SelectedItem is not ShellEntry device) return;
        appleDevice = new[] { "Apple", "iPhone", "iPad", "iPod" }
            .Any(name => device.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        currentFolder = (object)((dynamic)device.Item).GetFolder;
        currentPath = device.Name;
        RenderFolder();
    }

    private void RenderFolder()
    {
        files.BeginUpdate();
        try
        {
            files.Items.Clear();
            breadcrumb.Text = currentPath;
            if (currentFolder is null) return;
            foreach (dynamic item in ((dynamic)currentFolder).Items())
            {
                var entry = new ShellEntry((string)item.Name, (object)item, (bool)item.IsFolder);
                var row = new ListViewItem(entry.Name) { Tag = entry };
                row.SubItems.Add(entry.IsFolder ? "Folder" : "File");
                files.Items.Add(row);
            }
            status.Text = files.Items.Count == 0
                ? "This folder is empty or unavailable. Unlock the phone, then refresh devices."
                : $"{files.Items.Count} items - check files or folders to copy them in one batch.";
        }
        finally { files.EndUpdate(); }
    }

    private ShellEntry? Selected => files.SelectedItems.Count == 1 ? files.SelectedItems[0].Tag as ShellEntry : null;

    private ShellEntry[] TransferSelection => (files.CheckedItems.Count > 0
        ? files.CheckedItems.Cast<ListViewItem>() : files.SelectedItems.Cast<ListViewItem>())
        .Select(row => (ShellEntry)row.Tag!).ToArray();

    private void SetAllChecked(bool value)
    {
        if (transferring) return;
        updatingSelection = true;
        files.BeginUpdate();
        try
        {
            foreach (ListViewItem row in files.Items) { row.Checked = value; row.Selected = false; }
        }
        finally { updatingSelection = false; files.EndUpdate(); UpdateActions(); }
    }

    private void OpenSelectedFolder()
    {
        if (Selected is not { IsFolder: true } entry || currentFolder is null) return;
        object next = (object)((dynamic)entry.Item).GetFolder;
        parents.Push((currentFolder, currentPath));
        currentFolder = next;
        currentPath += " / " + entry.Name;
        RenderFolder();
    }

    private void GoBack()
    {
        if (!parents.TryPop(out var parent)) return;
        currentFolder = parent.Folder;
        currentPath = parent.Path;
        RenderFolder();
    }

    private void OpenExplorer()
    {
        if (currentFolder is not null)
            ((dynamic)currentFolder).Self.InvokeVerb("open");
    }

    private void Download()
    {
        ShellEntry[] entries = TransferSelection;
        if (entries.Length == 0) return;
        using var picker = new FolderBrowserDialog { Description = $"Choose where to save the selected items ({entries.Length})", UseDescriptionForTitle = true };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        string parent = LocalPathSafety.Validate(picker.SelectedPath);
        string batchName = "Transporter_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_" + Guid.NewGuid().ToString("N")[..8];
        string destination = Path.Combine(parent, batchName);
        if (MessageBox.Show(this, $"Copy {entries.Length} items from the phone into a new folder:\n{destination}\n\nOriginals will stay on the phone. Existing files will be kept.\n\nContinue?",
            "Confirm copy", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes) return;
        if (Directory.Exists(destination) || File.Exists(destination))
            throw new IOException("The batch folder already exists. Try again to create a new folder.");
        Directory.CreateDirectory(destination);
        CopyLocation[] sources = entries.Select(entry => CopyLocation.FromShell(entry.Item, entry.Name)).ToArray();
        RunTransfer(sources, CopyLocation.Local(destination));
    }

    private void Upload()
    {
        if (mode.SelectedIndex != 1 || currentFolder is null || appleDevice) return;
        if (parents.Count == 0)
            throw new InvalidOperationException("Open the phone storage and a folder such as Download before sending files.");
        using var picker = new OpenFileDialog
        {
            Title = "Select files to send together to Android", Multiselect = true,
            Filter = "All files|*.*", CheckFileExists = true
        };
        if (picker.ShowDialog(this) != DialogResult.OK) return;
        foreach (string path in picker.FileNames) LocalPathSafety.Validate(path);
        if (MessageBox.Show(this, $"Copy {picker.FileNames.Length} files to:\n{currentPath}\n\nMake sure this is an Android device and the folder is writable.",
            "Confirm destination", MessageBoxButtons.OKCancel, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.OK) return;
        CopyLocation[] sources = picker.FileNames.Select(CopyLocation.Local).ToArray();
        RunTransfer(sources, CopyLocation.FromShell((object)((dynamic)currentFolder).Self, currentPath));
    }

    private void RunTransfer(CopyLocation[] sources, CopyLocation destination)
    {
        transferring = true;
        try
        {
            status.Text = $"Copying {sources.Length} items. Follow the Windows progress dialog or cancel there. Keep the cable connected.";
            UpdateActions();
            status.Refresh();
            bool completed = BatchCopy.Copy(sources, destination, Handle);
            status.Text = completed
                ? "Copy processing finished. Verify the destination before disconnecting. Duplicate names may be renamed. Originals were kept."
                : "The transfer was incomplete or canceled. Some files may have been copied. Check the destination before trying again.";
        }
        finally { transferring = false; UpdateActions(); }
    }

    private async Task CheckForUpdatesAsync()
    {
        if (transferring || checkingUpdates) return;
        checkingUpdates = true;
        UpdateActions();
        try
        {
            using var client = UpdateService.CreateClient();
            status.Text = "Checking GitHub Releases for updates...";
            ReleaseInfo? release = await UpdateService.FetchLatestAsync(client, lifetime.Token);
            if (IsDisposed) return;
            Version installed = typeof(MainForm).Assembly.GetName().Version!;
            if (release is null)
            {
                status.Text = "No published release is available on GitHub yet.";
                MessageBox.Show(this, status.Text, "Transporter updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (!UpdateService.IsNewer(release.Version, installed))
            {
                status.Text = $"Transporter {installed.ToString(3)} is up to date.";
                MessageBox.Show(this, status.Text, "Transporter updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            status.Text = $"GitHub release {release.Tag} is available. Nothing has been downloaded or installed.";
            if (MessageBox.Show(this, $"Transporter {release.Tag} is available. You have {installed.ToString(3)}.\n\nOpen the official GitHub release page to download Setup?\n\nDownload and installation are your choice. Close Transporter before running Setup.",
                "Update available", MessageBoxButtons.YesNo, MessageBoxIcon.Information, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                Process.Start(new ProcessStartInfo(UpdateService.ReleasePage) { UseShellExecute = true });
        }
        catch (OperationCanceledException) when (lifetime.IsCancellationRequested) { }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                status.Text = "Could not check GitHub for updates. File transfer still works offline.";
                MessageBox.Show(this, status.Text + "\n\n" + ex.Message, "Transporter updates", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }
        finally
        {
            checkingUpdates = false;
            if (!IsDisposed) UpdateActions();
        }
    }

    private void UpdateActions()
    {
        back.Enabled = !transferring && parents.Count > 0;
        explorer.Enabled = !transferring && currentFolder is not null;
        download.Enabled = !transferring && !checkingUpdates && TransferSelection.Length > 0;
        upload.Enabled = !transferring && !checkingUpdates && !appleDevice && currentFolder is not null && parents.Count > 0 && mode.SelectedIndex == 1;
        updates.Enabled = !transferring && !checkingUpdates;
        selectAll.Enabled = clearSelection.Enabled = !transferring && files.Items.Count > 0;
        devices.Enabled = refresh.Enabled = files.Enabled = !transferring;
        mode.Enabled = !transferring && !appleDevice;
        selectionCount.Text = $"Selected: {TransferSelection.Length}";
        if (mode.SelectedIndex == 0)
            notice.Text = "Read only: iPhone usually exposes locally available DCIM photos and videos. Sending files to iPhone and browsing documents are not supported.";
        else
            notice.Text = "Android: select File transfer / MTP on your phone, then open Download, Pictures or DCIM. No USB debugging or account needed.";
    }
}
