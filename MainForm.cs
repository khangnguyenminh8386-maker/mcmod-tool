using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace MCModTool
{
    public class MainForm : Form
    {
        private const string DiscordUrl = "https://discord.gg/kynex";
        private const string DiscordIconBase64 = "iVBORw0KGgoAAAANSUhEUgAAACAAAAAgCAYAAABzenr0AAAF60lEQVR4nLVXW2wVVRRd58yZmftob8GCQktBMUIQJJHwEMND8AGCYgxgefwIQhUSv/TDhEjhS4mJHxpNaOSDKCKpIagEA5JgEzR8GBUoDwkGCSEEw6u39zmPc8w+M3O5vR0Ei+xkek/PnL332nuvvWeGoUqWLlVGZyfzad3WplJ+GoliqUe5DhjuQlKektu3D74R/KdCW0zpvzeP0Q2mlq3pnWuIxAolnTlSqXrAh1IDA8AYFMDBmOExzo5IqXZ/1ZH6otofo2V7u+KbN0G1tuXaTZFs58KA5zqAkvi/xBAJcANwy8VOpa6v37m16SqFxWbPPiS6uuZ4ra/1bErXZ9oL+V6PQiadu0t8P6Fo/GQqYxXz+YNjm9PzTp7sZNrFK23ZWZaR7PL8kgslhU7ePRKllJNIZaxSIf/Ors/qtnDa5AqrDCGgpGT30jkJA4TnugpMrpr/5hmbLVqt6lM8e4ILu0X6ZXWvAWhRUMwQUkp3luBu1kIC6bDu/RGHOfnPsBQgFaU8/iZjwmDMyQjToiNB79cK54DrAqWyCgyRwTvwHYG1LQbbBmRsM5Fb+EIvY/qcnOfzCkMaOebONPWv1rlNJjRABRSKCr8d93DuvI9kkmm92myQXw0gznm2V2HBMxZWLLHRUD8wWqxYbGP/IQfbdpR0NuJAiDjnuXzgfN2qhN7zwwJFNeUxnCC7lGoW2qCFYQALn7WQsBk+2VZEMqFHY19/qBJSppoPbeR4dbmtnZFRMkRGTQFYJiBEsFd9CSO4Z5rhXmjZ84GnZ5mYNFEgX1QBuFsC4ECxrDBtktBoKWJS0DRlwInTPnbuLuPy3wGraD9KKdX8m+8ddP3sVvZ194TnnpphVTJUzThRWwIa/5SBiEykRCC6T/nYuCWPQhH48ScX729MY1CGVbL0UUcJhw67Oohr1xVeXhg6DMvVeB/TmanlAK8FEKUtAhkpUPTFAtA8nOPCRR8XL0ltmMBRm3af9jC0kSFpA78e827WNJSIR7XC4zarCaZLAGDmdIGRLRyXLktMn2zikdG8En0qyfD8XAs9vQqmybDwOStEH2+zWsTtAOjWAdA0jOODzWmcv+Bj/FhR4UZEqpVLbUyZJJBOMzQP45V71UMoDoSo3SBFN8xgRTHcz9QxPDZOxBqk+2MeNirrWmcExPMAluibGV57KJkExo814jMRsvsWjw2tHxGvNoMtTRxND3CUnT7UQAUApatQUHhysokJ44xKC/bJBGmGrI6cVTul83E60gcGNTC8tMDWhKVO6QeAMcCXwEOjjCDKqtpFEfdkFda9ncO+g07FWXT9ec7H62/l0H06oHtc7R8cyfUQq86giEtjbf10FApIpxgmPirw4adF/HHWx4xpph5Y1HZff1fG6FEGRgwPCBhHOArwjkgYJ5QqLoD1qxMY1cKxZ5+Dw0dcfY9ALJpvYeUSO5j3MQD0Xox9UX2AZvnREx6WLLL0aUJcbYfO0Iyf8rjAsPs5zl+Q8HyF5uFB5Hp8h1FWOyI79Bz5/ZinB1IETkkwYVpQ0qPXQSCRYDh+0sPeAw5eiIZJjZw64+Pd9wqQSmmHJNRe2V6J9auTeHFefz3iCOnt/cHRZZRS6Vd0eiGhJmHL1vZ+a1r1C1wnS4kyyo7S9Z35RFDjgKAKR7t9TUACS2SiXwqUHs8kxPDb6RmGUoxZ8KV7yRByglZdtubG8kSq4ctiIeswxixSpJak/EfGyRGlj8ZuNAVr5U70fF+6yXSDWSrltu7qqH+D0fcgHTQacruS6brFhXzWIW4YRtCtEXkCD7d6v+ub7ornPnpKQcG17IzleoVzUP7UMcPrr/HOTki6fHW9rVQqHkgkM5YwU1wPGF9pkdHlk5F/v+gMOavo0CWV4txmdipj+b5z1peF1p0dmSshNg1XfyjSavna3AZuWK1SlidwbjGC3bcXBiA6jfIvgO8v5K9s2PP5iKv6e3Qzoy+hyqnKZzOVRQwuTjVYss7zclAGkXWgIsC44Rlm/pcdHw/J0k7knNb/APY18CUmqVnNAAAAAElFTkSuQmCC";
        private ModProject project;
        private string currentPath;
        private readonly string startupPath;
        private List<ModItem> items = new List<ModItem>();

        private ImageList imageList;
        private ListView listView;
        private PictureBox preview;
        private TextBox txtItemName;
        private TextBox txtModName;
        private TextBox txtModDesc;
        private TextBox txtModId;
        private Label lblId;
        private Label lblInfo;
        private Label lblStatus;
        private Label lblIconFile;
        private Button btnOpen;
        private Button btnSave;
        private Button btnSaveAs;
        private Button btnPickIcon;
        private Button btnModIcon;
        private Button btnModrinth;
        private PictureBox picModIcon;
        private PictureBox picDiscord;
        private LinkLabel lnkDiscord;
        private Label lblModrinthStatus;
        private Label itemHintLabel;
        private Label emptyLabel;
        private Panel emptyPanel;
        private Panel bodyPanel;
        private TableLayoutPanel rootLayout;
        private TableLayoutPanel middleLayout;

        private ModItem selected;
        private readonly Dictionary<ModItem, string> pendingNames = new Dictionary<ModItem, string>();
        private readonly Dictionary<ModItem, byte[]> pendingIcons = new Dictionary<ModItem, byte[]>();
        private readonly Dictionary<ModItem, string> pendingIconNames = new Dictionary<ModItem, string>();
        private byte[] pendingModIcon;
        private string pendingModIconName;
        private readonly Dictionary<string, Image> iconCache = new Dictionary<string, Image>(StringComparer.Ordinal);
        private readonly Dictionary<ModItem, ListViewItem> rowMap = new Dictionary<ModItem, ListViewItem>();
        private bool updating;

        public MainForm(string startup)
        {
            startupPath = startup;
            Text = "MC Mod Tool - Đổi tên & icon (Fabric) • KhangRelaX";
            Width = 1060;
            Height = 680;
            MinimumSize = new Size(860, 540);
            StartPosition = FormStartPosition.CenterScreen;
            AllowDrop = true;
            Font = new Font("Segoe UI", 9F);
            DoubleBuffered = true;
            BackColor = Color.FromArgb(250, 251, 254);

            BuildUi();
            SetItemArea(false, false);
            DragEnter += Form_DragEnter;
            DragDrop += Form_DragDrop;
            Shown += delegate
            {
                if (Program.WriteRestricted)
                    MessageBox.Show(this, "Cảnh báo: tool đang chạy ở QUYỀN THẤP — Windows sẽ chặn lưu file vào Desktop/Documents/thư mục mod.\n\n"
                        + LowIntegrityHelp(), "MC Mod Tool", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                if (!string.IsNullOrEmpty(startupPath) && File.Exists(startupPath)) OpenJar(startupPath);
            };
        }

        // ---------- Giao dien ----------

        private void BuildUi()
        {
            rootLayout = new TableLayoutPanel();
            rootLayout.Dock = DockStyle.Fill;
            rootLayout.ColumnCount = 1;
            rootLayout.RowCount = 3;
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 232F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 94F));
            Controls.Add(rootLayout);

            // --- Thanh tren ---
            Panel top = new Panel();
            top.Dock = DockStyle.Fill;
            rootLayout.Controls.Add(top, 0, 0);

            btnOpen = new Button();
            btnOpen.Text = "Mở file .jar…";
            btnOpen.Location = new Point(12, 12);
            btnOpen.Size = new Size(140, 32);
            btnOpen.Click += delegate { ChooseJar(); };
            top.Controls.Add(btnOpen);

            lblInfo = new Label();
            lblInfo.AutoSize = false;
            lblInfo.Location = new Point(164, 19);
            lblInfo.Size = new Size(850, 20);
            lblInfo.AutoEllipsis = true;
            lblInfo.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblInfo.Text = "Kéo thả file mod .jar (Fabric) vào cửa sổ này để bắt đầu.";
            top.Controls.Add(lblInfo);

            Label lblModName = new Label();
            lblModName.AutoSize = true;
            lblModName.Location = new Point(12, 56);
            lblModName.Text = "Tên mod hiển thị:";
            top.Controls.Add(lblModName);

            txtModName = new TextBox();
            txtModName.Location = new Point(126, 52);
            txtModName.Size = new Size(520, 24);
            txtModName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtModName.Enabled = false;
            txtModName.TextChanged += delegate
            {
                if (!updating && project != null) UpdateStatus();
            };
            top.Controls.Add(txtModName);

            Label lblModIcon = new Label();
            lblModIcon.AutoSize = true;
            lblModIcon.Location = new Point(12, 100);
            lblModIcon.Text = "Icon mod:";
            top.Controls.Add(lblModIcon);

            picModIcon = new PictureBox();
            picModIcon.Location = new Point(126, 86);
            picModIcon.Size = new Size(48, 48);
            picModIcon.SizeMode = PictureBoxSizeMode.Zoom;
            picModIcon.BorderStyle = BorderStyle.FixedSingle;
            picModIcon.BackColor = SystemColors.ControlLight;
            picModIcon.AllowDrop = true;
            picModIcon.DragEnter += PicModIcon_DragEnter;
            picModIcon.DragDrop += PicModIcon_DragDrop;
            top.Controls.Add(picModIcon);

            btnModIcon = new Button();
            btnModIcon.Text = "Đổi icon mod (PNG)…";
            btnModIcon.Location = new Point(186, 92);
            btnModIcon.Size = new Size(165, 32);
            btnModIcon.Enabled = false;
            btnModIcon.Click += delegate
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Ảnh PNG (*.png)|*.png";
                    ofd.Title = "Chọn ảnh icon cho mod";
                    if (ofd.ShowDialog(this) == DialogResult.OK) ApplyModIconFile(ofd.FileName);
                }
            };
            top.Controls.Add(btnModIcon);

            btnModrinth = new Button();
            btnModrinth.Text = "Lấy tên + icon từ Modrinth…";
            btnModrinth.Location = new Point(360, 92);
            btnModrinth.Size = new Size(200, 32);
            btnModrinth.Enabled = false;
            btnModrinth.Click += BtnModrinth_Click;
            top.Controls.Add(btnModrinth);

            lblModrinthStatus = new Label();
            lblModrinthStatus.AutoSize = false;
            lblModrinthStatus.Location = new Point(570, 99);
            lblModrinthStatus.Size = new Size(450, 20);
            lblModrinthStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblModrinthStatus.AutoEllipsis = true;
            lblModrinthStatus.ForeColor = SystemColors.GrayText;
            lblModrinthStatus.Text = "";
            top.Controls.Add(lblModrinthStatus);

            Label lblModDescTitle = new Label();
            lblModDescTitle.AutoSize = true;
            lblModDescTitle.Location = new Point(12, 144);
            lblModDescTitle.Text = "Mô tả mod:";
            top.Controls.Add(lblModDescTitle);

            txtModDesc = new TextBox();
            txtModDesc.Location = new Point(126, 140);
            txtModDesc.Size = new Size(620, 24);
            txtModDesc.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtModDesc.Enabled = false;
            txtModDesc.TextChanged += delegate
            {
                if (!updating && project != null) UpdateStatus();
            };
            top.Controls.Add(txtModDesc);

            Label lblModDescHint = new Label();
            lblModDescHint.AutoSize = true;
            lblModDescHint.Location = new Point(756, 144);
            lblModDescHint.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblModDescHint.ForeColor = SystemColors.GrayText;
            lblModDescHint.Text = "Mô tả hiển thị trong danh sách mod";
            top.Controls.Add(lblModDescHint);

            Label lblModIdTitle = new Label();
            lblModIdTitle.AutoSize = true;
            lblModIdTitle.Location = new Point(12, 180);
            lblModIdTitle.Text = "ID mod (modid):";
            top.Controls.Add(lblModIdTitle);

            txtModId = new TextBox();
            txtModId.Location = new Point(126, 176);
            txtModId.Size = new Size(300, 24);
            txtModId.Enabled = false;
            txtModId.TextChanged += delegate
            {
                if (!updating && project != null) UpdateStatus();
            };
            top.Controls.Add(txtModId);

            Label lblModIdHint = new Label();
            lblModIdHint.AutoSize = true;
            lblModIdHint.Location = new Point(436, 180);
            lblModIdHint.ForeColor = SystemColors.GrayText;
            lblModIdHint.Text = "a-z, 0-9, _ , -  • đổi ID sẽ sửa chuỗi trong .class (giữ tên class/package)";
            top.Controls.Add(lblModIdHint);

            // --- Giua: danh sach + bang sua (TableLayoutPanel de tranh loi SplitContainer khi chua co kich thuoc) ---
            bodyPanel = new Panel();
            bodyPanel.Dock = DockStyle.Fill;
            rootLayout.Controls.Add(bodyPanel, 0, 1);

            middleLayout = new TableLayoutPanel();
            middleLayout.Dock = DockStyle.Fill;
            middleLayout.ColumnCount = 2;
            middleLayout.RowCount = 1;
            middleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 500F));
            middleLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            middleLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            bodyPanel.Controls.Add(middleLayout);

            emptyPanel = new Panel();
            emptyPanel.Dock = DockStyle.Fill;
            emptyPanel.BackColor = Color.White;
            emptyPanel.Visible = false;
            bodyPanel.Controls.Add(emptyPanel);

            emptyLabel = new Label();
            emptyLabel.Dock = DockStyle.Fill;
            emptyLabel.TextAlign = ContentAlignment.MiddleCenter;
            emptyLabel.Font = new Font("Segoe UI", 10.5F);
            emptyLabel.ForeColor = Color.FromArgb(70, 76, 96);
            emptyLabel.Text = "";
            emptyPanel.Controls.Add(emptyLabel);

            imageList = new ImageList();
            imageList.ImageSize = new Size(32, 32);
            imageList.ColorDepth = ColorDepth.Depth32Bit;

            listView = new ListView();
            listView.Dock = DockStyle.Fill;
            listView.View = View.Details;
            listView.FullRowSelect = true;
            listView.HideSelection = false;
            listView.MultiSelect = false;
            listView.SmallImageList = imageList;
            listView.Columns.Add("ID", 215);
            listView.Columns.Add("Tên hiển thị", 245);
            listView.SelectedIndexChanged += ListView_SelectedIndexChanged;
            listView.Margin = new Padding(0);
            middleLayout.Controls.Add(listView, 0, 0);

            Panel right = new Panel();
            right.Dock = DockStyle.Fill;
            right.Padding = new Padding(12);
            right.AutoScroll = true;
            right.Margin = new Padding(0);
            middleLayout.Controls.Add(right, 1, 0);

            preview = new PictureBox();
            preview.Location = new Point(12, 10);
            preview.Size = new Size(80, 80);
            preview.SizeMode = PictureBoxSizeMode.Zoom;
            preview.BorderStyle = BorderStyle.FixedSingle;
            preview.BackColor = SystemColors.ControlLight;
            preview.AllowDrop = true;
            preview.DragEnter += Preview_DragEnter;
            preview.DragDrop += Preview_DragDrop;
            right.Controls.Add(preview);

            lblId = new Label();
            lblId.AutoSize = false;
            lblId.Location = new Point(104, 14);
            lblId.Size = new Size(360, 44);
            lblId.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblId.AutoEllipsis = true;
            lblId.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblId.Text = "";
            right.Controls.Add(lblId);

            itemHintLabel = new Label();
            itemHintLabel.AutoSize = true;
            itemHintLabel.Location = new Point(104, 60);
            itemHintLabel.ForeColor = SystemColors.GrayText;
            itemHintLabel.Text = "Chọn item ở danh sách bên trái để sửa.";
            right.Controls.Add(itemHintLabel);

            Label lblName = new Label();
            lblName.AutoSize = true;
            lblName.Location = new Point(12, 104);
            lblName.Text = "Tên hiển thị mới:";
            right.Controls.Add(lblName);

            txtItemName = new TextBox();
            txtItemName.Location = new Point(12, 124);
            txtItemName.Size = new Size(460, 24);
            txtItemName.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            txtItemName.Enabled = false;
            txtItemName.TextChanged += TxtItemName_TextChanged;
            right.Controls.Add(txtItemName);

            btnPickIcon = new Button();
            btnPickIcon.Text = "Chọn ảnh icon (PNG)…";
            btnPickIcon.Location = new Point(12, 162);
            btnPickIcon.Size = new Size(180, 32);
            btnPickIcon.Enabled = false;
            btnPickIcon.Click += delegate
            {
                using (OpenFileDialog ofd = new OpenFileDialog())
                {
                    ofd.Filter = "Ảnh PNG (*.png)|*.png";
                    ofd.Title = "Chọn ảnh icon mới";
                    if (ofd.ShowDialog(this) == DialogResult.OK) ApplyIconFile(ofd.FileName);
                }
            };
            right.Controls.Add(btnPickIcon);

            lblIconFile = new Label();
            lblIconFile.AutoSize = false;
            lblIconFile.Location = new Point(12, 202);
            lblIconFile.Size = new Size(460, 32);
            lblIconFile.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblIconFile.AutoEllipsis = true;
            lblIconFile.ForeColor = SystemColors.GrayText;
            lblIconFile.Text = "";
            right.Controls.Add(lblIconFile);

            Label lblNote = new Label();
            lblNote.AutoSize = false;
            lblNote.Location = new Point(12, 238);
            lblNote.Size = new Size(460, 70);
            lblNote.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblNote.ForeColor = SystemColors.GrayText;
            lblNote.Text = "Mẹo: ảnh PNG 16×16 (32×32, 64×64… cũng được), kéo thả PNG vào khung ảnh. "
                + "Đổi được tên/icon item và tên/icon/mô tả/ID mod. Không đổi ID thì file .class giữ nguyên.";
            right.Controls.Add(lblNote);

            // --- Thanh duoi ---
            Panel bottom = new Panel();
            bottom.Dock = DockStyle.Fill;
            rootLayout.Controls.Add(bottom, 0, 2);

            Panel brand = new Panel();
            brand.Dock = DockStyle.Bottom;
            brand.Height = 44;
            brand.BackColor = Color.FromArgb(245, 246, 251);
            bottom.Controls.Add(brand);

            Panel divider = new Panel();
            divider.Dock = DockStyle.Top;
            divider.Height = 1;
            divider.BackColor = Color.FromArgb(224, 227, 237);
            brand.Controls.Add(divider);

            Label lblBrandRight = new Label();
            lblBrandRight.Dock = DockStyle.Right;
            lblBrandRight.Width = 190;
            lblBrandRight.TextAlign = ContentAlignment.MiddleRight;
            lblBrandRight.Padding = new Padding(0, 0, 16, 0);
            lblBrandRight.Font = new Font("Segoe UI", 8.5F);
            lblBrandRight.ForeColor = Color.FromArgb(130, 136, 158);
            lblBrandRight.Text = "MC Mod Tool • Fabric";
            brand.Controls.Add(lblBrandRight);

            picDiscord = new PictureBox();
            picDiscord.Location = new Point(14, 11);
            picDiscord.Size = new Size(22, 22);
            picDiscord.SizeMode = PictureBoxSizeMode.Zoom;
            picDiscord.Cursor = Cursors.Hand;
            picDiscord.Click += OpenDiscord;
            LoadDiscordIcon();
            brand.Controls.Add(picDiscord);

            lnkDiscord = new LinkLabel();
            lnkDiscord.AutoSize = true;
            lnkDiscord.Location = new Point(42, 14);
            lnkDiscord.Text = "discord.gg/kynex";
            lnkDiscord.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            lnkDiscord.LinkColor = Color.FromArgb(88, 101, 242);
            lnkDiscord.ActiveLinkColor = Color.FromArgb(64, 74, 190);
            lnkDiscord.VisitedLinkColor = Color.FromArgb(88, 101, 242);
            lnkDiscord.LinkBehavior = LinkBehavior.HoverUnderline;
            lnkDiscord.LinkClicked += delegate { OpenDiscord(null, EventArgs.Empty); };
            brand.Controls.Add(lnkDiscord);

            Label lblAuthor = new Label();
            lblAuthor.AutoSize = true;
            lblAuthor.Location = new Point(192, 14);
            lblAuthor.Font = new Font("Segoe UI", 9F);
            lblAuthor.ForeColor = Color.FromArgb(70, 76, 96);
            lblAuthor.Text = "Tác giả: KhangRelaX   •   Discord: 30th6_";
            brand.Controls.Add(lblAuthor);

            btnSave = new Button();
            btnSave.Text = "Lưu mod";
            btnSave.Location = new Point(12, 10);
            btnSave.Size = new Size(170, 34);
            btnSave.Enabled = false;
            btnSave.Click += BtnSave_Click;
            bottom.Controls.Add(btnSave);

            btnSaveAs = new Button();
            btnSaveAs.Text = "Lưu vào chỗ khác…";
            btnSaveAs.Location = new Point(192, 10);
            btnSaveAs.Size = new Size(155, 34);
            btnSaveAs.Enabled = false;
            btnSaveAs.Click += BtnSaveAs_Click;
            bottom.Controls.Add(btnSaveAs);

            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.Location = new Point(360, 18);
            lblStatus.Size = new Size(676, 20);
            lblStatus.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            lblStatus.AutoEllipsis = true;
            lblStatus.Text = "Sẵn sàng.";
            bottom.Controls.Add(lblStatus);

            StyleAccentButton(btnSave);
            StyleSoftButton(btnSaveAs);
            StyleSoftButton(btnOpen);
            StyleSoftButton(btnPickIcon);
            StyleSoftButton(btnModIcon);
            StyleSoftButton(btnModrinth);
        }

        private static void StyleAccentButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Color.FromArgb(88, 101, 242);
            b.ForeColor = Color.White;
            b.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            b.FlatAppearance.BorderSize = 0;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(74, 86, 214);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(62, 73, 190);
            b.Cursor = Cursors.Hand;
        }

        private static void StyleSoftButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Color.White;
            b.ForeColor = Color.FromArgb(55, 62, 100);
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.BorderColor = Color.FromArgb(203, 208, 240);
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(238, 240, 255);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(224, 228, 250);
            b.Cursor = Cursors.Hand;
        }

        // ---------- Keo tha file vao cua so ----------

        private void Form_DragEnter(object sender, DragEventArgs e)
        {
            string[] files = GetDroppedFiles(e);
            if (files != null && files.Length > 0 && files[0].EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void Form_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = GetDroppedFiles(e);
            if (files == null || files.Length == 0) return;
            if (!files[0].EndsWith(".jar", StringComparison.OrdinalIgnoreCase))
            {
                MessageBox.Show(this, "Hãy kéo thả file mod .jar (Fabric).", "Không đúng định dạng", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            OpenJar(files[0]);
        }

        private void Preview_DragEnter(object sender, DragEventArgs e)
        {
            string[] files = GetDroppedFiles(e);
            if (selected != null && files != null && files.Length > 0 && files[0].EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void Preview_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = GetDroppedFiles(e);
            if (files == null || files.Length == 0) return;
            ApplyIconFile(files[0]);
        }

        private static string[] GetDroppedFiles(DragEventArgs e)
        {
            if (!e.Data.GetDataPresent(DataFormats.FileDrop)) return null;
            return e.Data.GetData(DataFormats.FileDrop) as string[];
        }

        private void ChooseJar()
        {
            using (OpenFileDialog ofd = new OpenFileDialog())
            {
                ofd.Filter = "Fabric mod (*.jar)|*.jar|Tất cả file (*.*)|*.*";
                ofd.Title = "Chọn file mod Fabric (.jar)";
                if (ofd.ShowDialog(this) == DialogResult.OK) OpenJar(ofd.FileName);
            }
        }

        // ---------- Mo mod ----------

        private void OpenJar(string path)
        {
            try
            {
                ModProject p = ModProject.Load(path);
                project = p;
                currentPath = path;

                pendingNames.Clear();
                pendingIcons.Clear();
                pendingIconNames.Clear();
                pendingModIcon = null;
                pendingModIconName = null;
                iconCache.Clear();
                rowMap.Clear();
                selected = null;

                updating = true;
                txtModName.Text = p.ModName;
                txtModName.Enabled = true;
                txtModDesc.Text = p.ModDescription;
                txtModDesc.Enabled = true;
                txtModId.Text = p.ModId;
                txtModId.Enabled = true;
                btnSave.Enabled = true;
                btnSaveAs.Enabled = true;
                btnModIcon.Enabled = true;
                btnModrinth.Enabled = true;
                lblModrinthStatus.Text = "";
                SetPicture(picModIcon, string.IsNullOrEmpty(p.ModIconEntry) ? null : p.GetBytes(p.ModIconEntry));

                items = new List<ModItem>(p.Items);
                listView.BeginUpdate();
                listView.Items.Clear();
                imageList.Images.Clear();
                foreach (ModItem item in items)
                {
                    ListViewItem lvi = new ListViewItem(item.Id);
                    lvi.SubItems.Add(item.Name);
                    lvi.Tag = item;
                    if (item.Textures.Count > 0)
                    {
                        string key = item.Textures[0];
                        Image img = GetImage(key);
                        if (img != null)
                        {
                            imageList.Images.Add(key, img);
                            lvi.ImageKey = key;
                        }
                    }
                    listView.Items.Add(lvi);
                    rowMap[item] = lvi;
                }
                listView.EndUpdate();

                lblInfo.Text = Path.GetFileName(path) + "   •   id: " + p.ModId + "   •   phiên bản: " + p.ModVersion
                    + "   •   " + items.Count + " item/block";
                updating = false;
                SetItemArea(items.Count > 0, true);

                if (items.Count > 0)
                {
                    listView.Items[0].Selected = true;
                    listView.Items[0].Focused = true;
                }
                else
                {
                    ClearEditor();
                    lblStatus.Text = "Mod không có item/block — chỉnh tên, icon, mô tả, ID mod ở trên rồi lưu.";
                }
            }
            catch (Exception ex)
            {
                updating = false;
                MessageBox.Show(this, "Không mở được mod:\n\n" + ex.Message, "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Image GetImage(string entryName)
        {
            Image cached;
            if (iconCache.TryGetValue(entryName, out cached)) return cached;
            if (project == null) return null;
            byte[] bytes = project.GetBytes(entryName);
            if (bytes == null) return null;
            try
            {
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image src = Image.FromStream(ms))
                {
                    Bitmap bmp = new Bitmap(src);
                    iconCache[entryName] = bmp;
                    return bmp;
                }
            }
            catch
            {
                return null;
            }
        }

        // ---------- Icon cua mod & Modrinth ----------

        private void PicModIcon_DragEnter(object sender, DragEventArgs e)
        {
            string[] files = GetDroppedFiles(e);
            if (project != null && files != null && files.Length > 0 && files[0].EndsWith(".png", StringComparison.OrdinalIgnoreCase))
                e.Effect = DragDropEffects.Copy;
            else
                e.Effect = DragDropEffects.None;
        }

        private void PicModIcon_DragDrop(object sender, DragEventArgs e)
        {
            string[] files = GetDroppedFiles(e);
            if (files == null || files.Length == 0) return;
            ApplyModIconFile(files[0]);
        }

        private void ApplyModIconFile(string path)
        {
            if (project == null) return;
            try
            {
                byte[] data = File.ReadAllBytes(path);
                int[] size = ModProject.GetPngSize(data);
                pendingModIcon = data;
                pendingModIconName = Path.GetFileName(path);
                SetPicture(picModIcon, data);
                lblModrinthStatus.Text = "Icon mod mới: " + pendingModIconName + "  (" + size[0] + "×" + size[1] + ")";
                UpdateStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không dùng được ảnh này:\n\n" + ex.Message, "Ảnh không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void SetPicture(PictureBox box, byte[] bytes)
        {
            if (box.Image != null)
            {
                Image old = box.Image;
                box.Image = null;
                old.Dispose();
            }
            if (bytes == null) return;
            try
            {
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image src = Image.FromStream(ms))
                {
                    box.Image = new Bitmap(src);
                }
            }
            catch
            {
                box.Image = null;
            }
        }

        private void BtnModrinth_Click(object sender, EventArgs e)
        {
            if (project == null) return;
            string query = project.ModName;
            if (string.IsNullOrEmpty(query)) query = project.ModId;
            using (ModrinthPicker picker = new ModrinthPicker(query, project.ModId))
            {
                if (picker.ShowDialog(this) != DialogResult.OK) return;
                ModrinthInfo info = picker.SelectedInfo;
                if (info == null) return;
                if (!string.IsNullOrEmpty(info.Title)) txtModName.Text = info.Title;
                if (!string.IsNullOrEmpty(info.Description)) txtModDesc.Text = info.Description;
                bool idTaken = false;
                if (picker.ChangeId && !string.IsNullOrEmpty(info.Slug))
                {
                    // Khong dung nguyen slug: khach cai them mod that thi Fabric bao trung ID va hai mod de assets
                    // cua nhau (shader, texture...). Them duoi ngau nhien: "fancymenu" -> "fancymenu-k7q".
                    string slugId = ModProject.UniqueModIdFrom(info.Slug);
                    if (ModProject.IsValidModId(slugId) && NormalizeKey(slugId) != NormalizeKey(project.ModId))
                    {
                        txtModId.Text = slugId;
                        idTaken = true;
                    }
                }
                if (info.IconPng != null)
                {
                    pendingModIcon = info.IconPng;
                    pendingModIconName = "Modrinth: " + info.Slug;
                    SetPicture(picModIcon, info.IconPng);
                }
                lblModrinthStatus.Text = "Đã lấy: " + info.Title + (info.IconPng != null ? " + icon" : " (không có icon)")
                    + (!string.IsNullOrEmpty(info.Description) ? " + mô tả" : "")
                    + (idTaken ? " + ID " + txtModId.Text : "");
                UpdateStatus();
            }
        }

        // ---------- Chon item ----------

        private void ListView_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (updating) return;
            if (listView.SelectedItems.Count == 0)
            {
                ClearEditor();
                return;
            }
            selected = listView.SelectedItems[0].Tag as ModItem;
            if (selected == null) { ClearEditor(); return; }

            updating = true;
            lblId.Text = selected.Id;
            txtItemName.Enabled = true;
            btnPickIcon.Enabled = true;
            itemHintLabel.Text = "Sửa tên hiển thị hoặc đổi icon cho item này.";
            string name;
            if (!pendingNames.TryGetValue(selected, out name)) name = selected.Name;
            txtItemName.Text = name;

            string iconName;
            byte[] iconBytes;
            if (pendingIcons.TryGetValue(selected, out iconBytes))
            {
                ShowPreviewBytes(iconBytes);
                pendingIconNames.TryGetValue(selected, out iconName);
                lblIconFile.Text = "Icon mới: " + iconName;
            }
            else
            {
                if (selected.Textures.Count > 0)
                {
                    ShowPreviewBytes(project.GetBytes(selected.Textures[0]));
                    lblIconFile.Text = "Texture: " + string.Join(", ", selected.Textures.ToArray());
                }
                else
                {
                    preview.Image = null;
                    lblIconFile.Text = "(Không tìm thấy texture của item này)";
                }
            }
            updating = false;
            UpdateStatus();
        }

        private void ClearEditor()
        {
            selected = null;
            updating = true;
            lblId.Text = "";
            txtItemName.Text = "";
            txtItemName.Enabled = false;
            btnPickIcon.Enabled = false;
            preview.Image = null;
            lblIconFile.Text = "";
            itemHintLabel.Text = "Chọn item ở danh sách bên trái để sửa.";
            updating = false;
            UpdateStatus();
        }

        private void TxtItemName_TextChanged(object sender, EventArgs e)
        {
            if (updating || selected == null) return;
            string newName = txtItemName.Text;
            if (newName == selected.Name) pendingNames.Remove(selected);
            else pendingNames[selected] = newName;

            ListViewItem row;
            if (rowMap.TryGetValue(selected, out row) && row.SubItems.Count > 1)
                row.SubItems[1].Text = newName;
            UpdateStatus();
        }

        private void ApplyIconFile(string path)
        {
            if (selected == null)
            {
                MessageBox.Show(this, "Hãy chọn một item trong danh sách trước.", "Chưa chọn item", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                byte[] data = File.ReadAllBytes(path);
                int[] size = ModProject.GetPngSize(data);
                pendingIcons[selected] = data;
                pendingIconNames[selected] = Path.GetFileName(path);
                lblIconFile.Text = "Icon mới: " + Path.GetFileName(path) + "  (" + size[0] + "×" + size[1] + ")";
                ShowPreviewBytes(data);
                UpdateRowImage(selected, data);
                UpdateStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Không dùng được ảnh này:\n\n" + ex.Message, "Ảnh không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
        }

        private void ShowPreviewBytes(byte[] bytes)
        {
            if (bytes == null) { preview.Image = null; return; }
            try
            {
                using (MemoryStream ms = new MemoryStream(bytes))
                {
                    Image img = Image.FromStream(ms);
                    Bitmap clone = new Bitmap(img);
                    if (preview.Image != null) preview.Image.Dispose();
                    preview.Image = clone;
                    img.Dispose();
                }
            }
            catch
            {
                preview.Image = null;
            }
        }

        private void UpdateRowImage(ModItem item, byte[] pngBytes)
        {
            ListViewItem row;
            if (!rowMap.TryGetValue(item, out row)) return;
            try
            {
                using (MemoryStream ms = new MemoryStream(pngBytes))
                using (Image src = Image.FromStream(ms))
                {
                    Bitmap bmp = new Bitmap(src);
                    string key = "new:" + item.Id;
                    if (imageList.Images.ContainsKey(key)) imageList.Images.RemoveByKey(key);
                    imageList.Images.Add(key, bmp);
                    row.ImageKey = key;
                }
            }
            catch
            {
                // bo qua loi hien thi thumbnail
            }
        }

        // ---------- Luu ----------

        private void SetItemArea(bool showItems, bool modLoaded)
        {
            if (showItems)
            {
                middleLayout.Visible = true;
                emptyPanel.Visible = false;
                rootLayout.RowStyles[1].SizeType = SizeType.Percent;
                rootLayout.RowStyles[1].Height = 100F;
                MinimumSize = new Size(900, 560);
                if (Height < 700) Height = 700;
            }
            else
            {
                middleLayout.Visible = false;
                emptyPanel.Visible = true;
                rootLayout.RowStyles[1].SizeType = SizeType.Absolute;
                rootLayout.RowStyles[1].Height = 70F;
                emptyLabel.Text = modLoaded
                    ? "Mod này không có item/block nào để sửa.\r\nBạn vẫn có thể đổi tên, icon, mô tả, ID mod ở phía trên rồi bấm Lưu mod."
                    : "Kéo thả file mod .jar (Fabric) vào cửa sổ để bắt đầu.\r\nKhu vực item sẽ tự ẩn nếu mod không có item/block.";
                MinimumSize = new Size(880, 435);
                Height = 435;
            }
        }

        private void UpdateStatus()
        {
            if (project == null)
            {
                lblStatus.Text = "Sẵn sàng.";
                return;
            }
            int changes = pendingNames.Count + pendingIcons.Count + (pendingModIcon != null ? 1 : 0);
            bool nameChanged = txtModName.Text != project.ModName;
            if (nameChanged) changes++;
            bool descChanged = (txtModDesc.Text ?? "") != (project.ModDescription ?? "");
            if (descChanged) changes++;
            bool idChanged = (txtModId.Text ?? "").Trim() != project.ModId;
            if (idChanged) changes++;
            lblStatus.Text = changes == 0 ? "Chưa có thay đổi." : ("Có " + changes + " thay đổi chưa lưu.");
        }

        private bool ValidateSaveInputs(out bool modNameChanged, out bool modDescChanged, out string newModId, out bool modIdChanged)
        {
            modNameChanged = txtModName.Text != project.ModName;
            modDescChanged = (txtModDesc.Text ?? "") != (project.ModDescription ?? "");
            newModId = (txtModId.Text ?? "").Trim();
            modIdChanged = newModId != project.ModId;

            if (pendingNames.Count == 0 && pendingIcons.Count == 0 && pendingModIcon == null
                && !modNameChanged && !modDescChanged && !modIdChanged)
            {
                MessageBox.Show(this, "Chưa có thay đổi nào để lưu.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }
            if (modNameChanged && txtModName.Text.Trim().Length == 0)
            {
                MessageBox.Show(this, "Tên mod không được để trống.", "Thiếu tên", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (modIdChanged && !ModProject.IsValidModId(newModId))
            {
                MessageBox.Show(this, "ID mod không hợp lệ.\nChỉ dùng chữ thường a-z, số 0-9, dấu _ và -, bắt đầu bằng chữ cái, dài 2–64 ký tự.",
                    "ID không hợp lệ", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            if (modIdChanged)
            {
                bool? taken = ModrinthClient.IdTakenOnModrinth(newModId, 5000);
                if (taken == true)
                {
                    string suggested = ModProject.UniqueModIdFrom(newModId);
                    DialogResult clash = MessageBox.Show(this,
                        "ID \"" + newModId + "\" đang là ID của một mod thật trên Modrinth.\n\n"
                        + "Nếu khách cài thêm mod đó, game sẽ không mở được (Fabric báo trùng ID) hoặc hai mod "
                        + "đè assets của nhau (màn hình đen, mất shader/texture).\n\n"
                        + "Yes: dùng ID an toàn \"" + suggested + "\" (khuyên dùng)\n"
                        + "No: vẫn giữ \"" + newModId + "\"\nCancel: không lưu",
                        "ID trùng mod khác", MessageBoxButtons.YesNoCancel, MessageBoxIcon.Warning);
                    if (clash == DialogResult.Cancel) return false;
                    if (clash == DialogResult.Yes)
                    {
                        newModId = suggested;
                        txtModId.Text = suggested;
                    }
                }
                string how = project.KeepsNamespace
                    ? "Đây là jar Kynex: tool CHỈ sửa \"id\" trong fabric.mod.json, giữ nguyên class và thư mục assets "
                      + "(tài nguyên Kynex nằm trong file đóng gói, đổi namespace sẽ làm game tắt khi khởi động)."
                    : "Thao tác này sẽ sửa chuỗi modid trong file .class, đổi tên thư mục assets/data và key ngôn ngữ "
                      + "(tên class/package giữ nguyên). Nếu mod có code tham chiếu ID đặc biệt, mod có thể không chạy.";
                DialogResult confirm = MessageBox.Show(this,
                    "Bạn đang đổi ID mod từ \"" + project.ModId + "\" sang \"" + newModId + "\".\n\n"
                    + how + "\n\nTiếp tục?",
                    "Xác nhận đổi ID mod", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (confirm != DialogResult.Yes) return false;
            }
            foreach (KeyValuePair<ModItem, string> kv in pendingNames)
            {
                if (string.IsNullOrEmpty(kv.Value.Trim()))
                {
                    MessageBox.Show(this, "Tên của \"" + kv.Key.Id + "\" không được để trống.", "Thiếu tên", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return false;
                }
            }
            return true;
        }

        private string BuildOutputBaseName(bool modNameChanged)
        {
            string newDisplayName = (txtModName.Text ?? "").Trim();
            if (modNameChanged && newDisplayName.Length > 0)
                return SanitizeFileName(newDisplayName);
            return Path.GetFileNameWithoutExtension(currentPath) + "_edited";
        }

        private static string MakeUniquePath(string dir, string fileName)
        {
            string path = Path.Combine(dir, fileName);
            if (!File.Exists(path)) return path;
            string name = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);
            for (int i = 2; ; i++)
            {
                string p = Path.Combine(dir, name + "_" + i + ext);
                if (!File.Exists(p)) return p;
            }
        }

        private void BtnSave_Click(object sender, EventArgs e)
        {
            if (project == null) return;
            bool modNameChanged, modDescChanged, modIdChanged;
            string newModId;
            if (!ValidateSaveInputs(out modNameChanged, out modDescChanged, out newModId, out modIdChanged)) return;

            string baseName = BuildOutputBaseName(modNameChanged);
            string sourceDir = Path.GetDirectoryName(currentPath);
            string saveDir = sourceDir;
            if (string.IsNullOrEmpty(saveDir) || !IsDirectoryWritable(saveDir))
                saveDir = GetSafeSaveDirectory();
            string outPath = MakeUniquePath(saveDir, baseName + ".jar");
            DoSave(outPath, modNameChanged, modDescChanged, modIdChanged, newModId);
        }

        private void BtnSaveAs_Click(object sender, EventArgs e)
        {
            if (project == null) return;
            bool modNameChanged, modDescChanged, modIdChanged;
            string newModId;
            if (!ValidateSaveInputs(out modNameChanged, out modDescChanged, out newModId, out modIdChanged)) return;

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Filter = "Fabric mod (*.jar)|*.jar";
                sfd.Title = "Lưu mod đã sửa";
                string sourceDir = Path.GetDirectoryName(currentPath);
                string initialDir = (!string.IsNullOrEmpty(sourceDir) && IsDirectoryWritable(sourceDir))
                    ? sourceDir : GetSafeSaveDirectory();
                sfd.InitialDirectory = initialDir;
                sfd.FileName = BuildOutputBaseName(modNameChanged) + ".jar";
                if (sfd.ShowDialog(this) != DialogResult.OK) return;
                DoSave(sfd.FileName, modNameChanged, modDescChanged, modIdChanged, newModId);
            }
        }

        private bool DoSave(string outPath, bool modNameChanged, bool modDescChanged, bool modIdChanged, string newModId)
        {
            try
            {
                string oldModId = project.ModId;
                ModRenameIdStats idStats = null;
                int renamed = 0;
                foreach (KeyValuePair<ModItem, string> kv in pendingNames)
                {
                    project.RenameItem(kv.Key, kv.Value);
                    renamed++;
                }
                int iconCount = 0;
                foreach (KeyValuePair<ModItem, byte[]> kv in pendingIcons)
                {
                    project.ReplaceIcon(kv.Key, kv.Value);
                    iconCount++;
                }
                bool modIconChanged = pendingModIcon != null;
                if (modIconChanged) project.SetModIcon(pendingModIcon);
                if (modNameChanged) project.SetModName(txtModName.Text);
                if (modDescChanged) project.SetModDescription(txtModDesc.Text);
                if (modIdChanged) idStats = project.RenameModId(newModId);
                project.Save(outPath);

                bool idChanged = idStats != null;
                OpenJar(outPath);
                lblStatus.Text = "Đã lưu: " + outPath + (idChanged ? (idStats.MetadataOnly ? "   (đã đổi ID, chỉ sửa fabric.mod.json)" : "   (đã đổi ID — nên test mod trong game)") : "");
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = "explorer.exe";
                    psi.Arguments = "/select,\"" + outPath + "\"";
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                }
                catch { }
                return true;
            }
            catch (Exception ex)
            {
                if ((ex is UnauthorizedAccessException || ex is IOException) && !Program.CanWriteSomewhere())
                {
                    MessageBox.Show(this, "Lưu thất bại: Windows đang chạy tool ở QUYỀN THẤP nên chặn ghi file.\n\n"
                        + LowIntegrityHelp(), "Không có quyền ghi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
                MessageBox.Show(this, "Lưu thất bại:\n\n" + ex.Message
                    + "\n\nThử bấm \"Lưu vào chỗ khác…\" và chọn thư mục khác (ví dụ C:\\Users\\<tên>\\MCModTool).",
                    "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private static string SanitizeFileName(string name)
        {
            if (string.IsNullOrEmpty(name)) return "mod";
            char[] invalid = Path.GetInvalidFileNameChars();
            StringBuilder sb = new StringBuilder(name.Length);
            foreach (char c in name.Trim())
            {
                if (Array.IndexOf(invalid, c) >= 0 || c == '\\' || c == '/') sb.Append('_');
                else sb.Append(c);
            }
            string result = sb.ToString().Trim(' ', '.');
            if (result.Length == 0) result = "mod";
            return result;
        }

        private static bool IsDirectoryWritable(string dir)
        {
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return false;
            string probe = Path.Combine(dir, ".mcmodtool_write_test_" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (FileStream fs = File.Create(probe)) { fs.WriteByte(1); }
                try { File.Delete(probe); } catch { }
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static string GetSafeSaveDirectory()
        {
            string publicDir = Environment.GetEnvironmentVariable("PUBLIC");
            string[] candidates = new string[]
            {
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "MCModTool"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MCModTool"),
                string.IsNullOrEmpty(publicDir) ? "" : Path.Combine(publicDir, "MCModTool"),
                Path.Combine(Path.GetTempPath(), "MCModTool"),
                Program.LowSaveDirectory,
                Path.Combine(Path.GetTempPath(), "Low", "MCModTool")
            };
            foreach (string d in candidates)
            {
                if (string.IsNullOrEmpty(d) || d.Trim().Length == 0) continue;
                try
                {
                    Directory.CreateDirectory(d);
                    if (IsDirectoryWritable(d)) return d;
                }
                catch { }
            }
            return Program.LowSaveDirectory;
        }

        private static string LowIntegrityHelp()
        {
            return "Nguyên nhân: thư mục chứa MCModTool.exe bị gắn nhãn bảo mật \"Low Integrity\" "
                + "(thường do một công cụ sandbox tạo ra), nên exe chạy ở quyền thấp.\n\n"
                + "Cách sửa: chép MCModTool.exe ra thư mục khác (ví dụ Desktop hoặc C:\\Users\\<tên>\\MCModTool) rồi mở từ đó.\n\n"
                + "Trong lúc này tool sẽ lưu mod vào:\n" + Program.LowSaveDirectory;
        }

        private static string NormalizeKey(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length);
            foreach (char c in s.ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
            }
            return sb.ToString();
        }

        private void LoadDiscordIcon()
        {
            try
            {
                byte[] bytes = Convert.FromBase64String(DiscordIconBase64);
                using (MemoryStream ms = new MemoryStream(bytes))
                using (Image img = Image.FromStream(ms))
                {
                    picDiscord.Image = new Bitmap(img);
                }
            }
            catch
            {
                picDiscord.Image = null;
            }
        }

        private void OpenDiscord(object sender, EventArgs e)
        {
            bool copied = TryCopyToClipboard(DiscordUrl);
            string openedWith;
            bool opened = TryOpenWeb(DiscordUrl, out openedWith);
            if (lblStatus != null)
            {
                if (opened)
                    lblStatus.Text = "Đã mở Discord bằng " + openedWith + "." + (copied ? " Link cũng đã được copy." : "");
                else
                    lblStatus.Text = copied ? "Không tự mở được trình duyệt. Link đã copy: " + DiscordUrl : "Link Discord: " + DiscordUrl;
            }
            if (!opened)
            {
                MessageBox.Show(this, "Không tự mở được trình duyệt.\n\nLink Discord (đã copy vào clipboard):\n" + DiscordUrl,
                    "Discord", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private static bool TryCopyToClipboard(string text)
        {
            try
            {
                Clipboard.SetText(text);
                return true;
            }
            catch
            {
                try
                {
                    Clipboard.SetDataObject(text, true, 3, 100);
                    return true;
                }
                catch { return false; }
            }
        }

        private static string GetDefaultHttpProgId()
        {
            try
            {
                object v = Registry.GetValue(
                    @"HKEY_CURRENT_USER\Software\Microsoft\Windows\Shell\Associations\UrlAssociations\https\UserChoice",
                    "ProgId", null);
                return v as string;
            }
            catch { return null; }
        }

        private static bool TryStartBrowser(string exePath, string arguments, out string label, string labelText)
        {
            label = labelText;
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = exePath;
                psi.Arguments = arguments;
                psi.UseShellExecute = false;
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static bool TryOpenWeb(string url, out string openedWith)
        {
            openedWith = null;

            string progId = GetDefaultHttpProgId();
            bool defaultIsEdge = string.IsNullOrEmpty(progId) ||
                progId.IndexOf("Edge", StringComparison.OrdinalIgnoreCase) >= 0;
            if (!defaultIsEdge)
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = url;
                    psi.UseShellExecute = true;
                    Process.Start(psi);
                    openedWith = "trình duyệt mặc định";
                    return true;
                }
                catch { }
            }

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            List<string> candidates = new List<string>();
            AddIfExists(candidates, Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"));
            AddIfExists(candidates, Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"));
            AddIfExists(candidates, Path.Combine(local, @"Google\Chrome\Application\chrome.exe"));
            AddIfExists(candidates, Path.Combine(pf, @"CocCoc\Browser\Application\browser.exe"));
            AddIfExists(candidates, Path.Combine(pf86, @"CocCoc\Browser\Application\browser.exe"));
            AddIfExists(candidates, Path.Combine(local, @"CocCoc\Browser\Application\browser.exe"));
            AddIfExists(candidates, Path.Combine(pf, @"Mozilla Firefox\firefox.exe"));
            AddIfExists(candidates, Path.Combine(pf86, @"Mozilla Firefox\firefox.exe"));
            AddIfExists(candidates, Path.Combine(pf, @"BraveSoftware\Brave-Browser\Application\brave.exe"));
            AddIfExists(candidates, Path.Combine(pf86, @"BraveSoftware\Brave-Browser\Application\brave.exe"));
            AddIfExists(candidates, Path.Combine(local, @"BraveSoftware\Brave-Browser\Application\brave.exe"));
            AddIfExists(candidates, Path.Combine(local, @"Vivaldi\Application\vivaldi.exe"));

            foreach (string exe in candidates)
            {
                string label;
                if (TryStartBrowser(exe, "\"" + url + "\"", out label, Path.GetFileNameWithoutExtension(exe)))
                {
                    openedWith = label;
                    return true;
                }
            }

            string edge = null;
            string[] edgePaths =
            {
                Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(local, @"Microsoft\Edge\Application\msedge.exe")
            };
            foreach (string p in edgePaths)
            {
                if (File.Exists(p)) { edge = p; break; }
            }
            if (edge != null)
            {
                try
                {
                    string profileDir = Path.Combine(Path.GetTempPath(), "MCModToolEdgeProfile");
                    Directory.CreateDirectory(profileDir);
                    string args = "--user-data-dir=\"" + profileDir + "\" --no-first-run --no-default-browser-check --new-window \"" + url + "\"";
                    string label;
                    if (TryStartBrowser(edge, args, out label, "Edge (profile riêng)"))
                    {
                        openedWith = label;
                        return true;
                    }
                }
                catch { }
            }

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo();
                psi.FileName = url;
                psi.UseShellExecute = true;
                Process.Start(psi);
                openedWith = "trình duyệt mặc định";
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static void AddIfExists(List<string> list, string path)
        {
            if (!string.IsNullOrEmpty(path) && File.Exists(path) && !list.Contains(path))
                list.Add(path);
        }
    }
}
