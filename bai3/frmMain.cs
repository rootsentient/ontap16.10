using System.ComponentModel;
using System.Drawing;

namespace SupermarketManagement;

public sealed class frmMain : Form
{
    private readonly BindingList<Product> products = new();
    private readonly BindingList<StockMovement> movements = new();
    private readonly CancellationTokenSource shutdown = new();
    private readonly ToolStripStatusLabel userLabel = new();
    private readonly ToolStripStatusLabel syncLabel = new() { Spring = true, TextAlign = ContentAlignment.MiddleLeft };
    private readonly ToolStripProgressBar progress = new() { Visible = false, Style = ProgressBarStyle.Marquee, MarqueeAnimationSpeed = 30 };
    private readonly ToolStripMenuItem catalogMenu = new("Quản lý Sản phẩm");
    private readonly ToolStripMenuItem stockMenu = new("Quản lý Nhập xuất");
    private readonly ToolStripMenuItem reportMenu = new("Thống kê Doanh thu");
    private readonly ToolStripMenuItem sessionMenu = new("Đăng xuất");
    private bool loggedIn = true;
    private int activeJobs;

    public frmMain()
    {
        Text = "Bài 3 - Hệ thống MDI quản lý siêu thị";
        IsMdiContainer = true;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(850, 600);
        var menu = new MenuStrip();
        var system = new ToolStripMenuItem("Hệ thống");
        sessionMenu.Click += (_, _) => ToggleSession();
        system.DropDownItems.Add(sessionMenu);
        system.DropDownItems.Add("Thoát", null, (_, _) => Close());
        var catalog = new ToolStripMenuItem("Danh mục");
        catalogMenu.Click += (_, _) => OpenChild(() => new frmProductCatalog(products));
        stockMenu.Click += (_, _) => OpenChild(() => new frmStockMovement(products, movements));
        catalog.DropDownItems.AddRange(new ToolStripItem[] { catalogMenu, stockMenu });
        var report = new ToolStripMenuItem("Báo cáo");
        reportMenu.Click += (_, _) => OpenChild(() => new frmAsyncReport(this, products, movements));
        report.DropDownItems.Add(reportMenu);
        var windows = new ToolStripMenuItem("Cửa sổ");
        windows.DropDownItems.Add("Cascade", null, (_, _) => LayoutMdi(MdiLayout.Cascade));
        windows.DropDownItems.Add("Tile Horizontal", null, (_, _) => LayoutMdi(MdiLayout.TileHorizontal));
        windows.DropDownItems.Add("Tile Vertical", null, (_, _) => LayoutMdi(MdiLayout.TileVertical));
        menu.Items.AddRange(new ToolStripItem[] { system, catalog, report, windows });
        menu.MdiWindowListItem = windows;
        MainMenuStrip = menu;
        var status = new StatusStrip();
        userLabel.Text = "Người dùng: demo";
        syncLabel.Text = "Đang chờ đồng bộ...";
        status.Items.AddRange(new ToolStripItem[] { userLabel, syncLabel, progress });
        Controls.Add(status); Controls.Add(menu);
        Shown += (_, _) => { OpenChild(() => new frmProductCatalog(products)); _ = SyncLoopAsync(shutdown.Token); };
        FormClosing += ConfirmExit;
        FormClosed += (_, _) => { shutdown.Cancel(); shutdown.Dispose(); };
    }
    // Chỉ tạo một instance cho mỗi loại cửa sổ con.
    private void OpenChild<T>(Func<T> create) where T : Form
    {
        if (!loggedIn) return;
        var existing = MdiChildren.OfType<T>().FirstOrDefault(f => !f.IsDisposed);
        if (existing != null) { if (existing.WindowState == FormWindowState.Minimized) existing.WindowState = FormWindowState.Normal; existing.Activate(); return; }
        var child = create();
        child.MdiParent = this;
        child.Show();
    }
    internal void BeginJob()
    {
        if (IsDisposed || Disposing) return;
        activeJobs++;
        progress.Visible = true;
    }
    internal void EndJob()
    {
        if (IsDisposed || Disposing) return;
        activeJobs = Math.Max(0, activeJobs - 1);
        progress.Visible = activeJobs > 0;
    }
    private async Task SyncLoopAsync(CancellationToken token)
    {
        try
        {
            await Task.Run(async () =>
            {
                int orders = 0;
                while (!token.IsCancellationRequested)
                {
                    await Task.Delay(2000, token).ConfigureAwait(false);
                    orders += Random.Shared.Next(0, 4);
                    string message = $"Đồng bộ giả lập: {orders} đơn mới | {DateTime.Now:HH:mm:ss}";
                    PublishSync(message, token);
                }
            }, token);
        }
        catch (OperationCanceledException) { }
    }
    private void PublishSync(string message, CancellationToken token)
    {
        if (token.IsCancellationRequested || IsDisposed || Disposing || !IsHandleCreated) return;
        try
        {
            // Tuyệt đối không gán Text từ thread nền; Invoke chuyển về UI thread.
            if (InvokeRequired) Invoke(new Action(() => { if (!IsDisposed && !Disposing && loggedIn) syncLabel.Text = message; }));
            else if (loggedIn) syncLabel.Text = message;
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) when (token.IsCancellationRequested || IsDisposed || Disposing || !IsHandleCreated) { }
    }
    private void ToggleSession()
    {
        if (loggedIn)
        {
            if (MessageBox.Show(this, "Đăng xuất phiên demo?", "Xác nhận", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (var child in MdiChildren) child.Close();
            loggedIn = false;
            sessionMenu.Text = "Đăng nhập demo";
            userLabel.Text = "Chưa đăng nhập";
            syncLabel.Text = "Đã đăng xuất";
        }
        else
        {
            loggedIn = true;
            sessionMenu.Text = "Đăng xuất";
            userLabel.Text = "Người dùng: demo";
            syncLabel.Text = "Đang chờ đồng bộ...";
        }
        catalogMenu.Enabled = stockMenu.Enabled = reportMenu.Enabled = loggedIn;
    }
    private void ConfirmExit(object? sender, FormClosingEventArgs e)
    {
        if (e.CloseReason != CloseReason.UserClosing) return;
        if (MessageBox.Show(this, "Bạn có chắc chắn muốn thoát hệ thống?", "Thoát", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) e.Cancel = true;
    }
}
