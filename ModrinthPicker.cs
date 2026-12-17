using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MCModTool
{
    /// <summary>
    /// Hộp thoại tìm kiếm Modrinth: cho phép chọn bất kỳ mod nào để lấy tên + icon.
    /// </summary>
    public class ModrinthPicker : Form
    {
        private static readonly SemaphoreSlim IconLimiter = new SemaphoreSlim(6);
        private readonly string fallbackModId;

        private TextBox txtQuery;
        private Button btnSearch;
        private ListView lv;
        private PictureBox pic;
        private Label lblTitle;
        private Label lblInfo;
        private Label lblDesc;
        private Label lblStatus;
        private Button btnUse;
        private Button btnClose;
        private CheckBox chkChangeId;
        private ImageList rowImages;
        private int listGeneration;
        private int thumbCounter;

        private ModrinthInfo selected;
        private int iconRequest;
        private bool busy;
        private readonly Dictionary<ModrinthInfo, ListViewItem> rowMap = new Dictionary<ModrinthInfo, ListViewItem>();

        public ModrinthInfo SelectedInfo { get { return selected; } }
        public bool ChangeId { get { return chkChangeId != null && chkChangeId.Checked; } }

        public ModrinthPicker(string initialQuery, string fallbackModId)
        {
            this.fallbackModId = fallbackModId ?? "";

            Text = "Chọn mod trên Modrinth — lấy tên + icon";
            Width = 900;
            Height = 600;
            MinimumSize = new Size(780, 500);
            StartPosition = FormStartPosition.CenterParent;
            Font = new Font("Segoe UI", 9F);
            DoubleBuffered = true;

            BuildUi();
            Shown += Picker_Shown;
        }

        private void BuildUi()
        {
            Label lblQuery = new Label();
            lblQuery.AutoSize = true;
            lblQuery.Location = new Point(12, 16);
            lblQuery.Text = "Tìm mod (để trống = mod phổ biến):";
            Controls.Add(lblQuery);

            txtQuery = new TextBox();
            txtQuery.Location = new Point(152, 12);
            txtQuery.Size = new Size(610, 24);
            txtQuery.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right;
            Controls.Add(txtQuery);

            btnSearch = new Button();
            btnSearch.Text = "Tìm";
            btnSearch.Location = new Point(772, 10);
            btnSearch.Size = new Size(100, 28);
            btnSearch.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnSearch.Click += BtnSearch_Click;
            Controls.Add(btnSearch);
            AcceptButton = btnSearch;

            lv = new ListView();
            lv.Location = new Point(12, 48);
            lv.Size = new Size(610, 444);
            lv.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left;
            lv.View = View.Details;
            lv.FullRowSelect = true;
            lv.HideSelection = false;
            lv.MultiSelect = false;
            rowImages = new ImageList();
            rowImages.ImageSize = new Size(24, 24);
            rowImages.ColorDepth = ColorDepth.Depth32Bit;
            lv.SmallImageList = rowImages;
            lv.Columns.Add("Tên mod", 220);
            lv.Columns.Add("Slug", 150);
            lv.Columns.Add("Lượt tải", 90);
            lv.Columns.Add("Mô tả", 130);
            lv.SelectedIndexChanged += Lv_SelectedIndexChanged;
            lv.DoubleClick += delegate
            {
                if (selected != null) BtnUse_Click(null, EventArgs.Empty);
            };
            Controls.Add(lv);

            pic = new PictureBox();
            pic.Location = new Point(636, 48);
            pic.Size = new Size(96, 96);
            pic.SizeMode = PictureBoxSizeMode.Zoom;
            pic.BorderStyle = BorderStyle.FixedSingle;
            pic.BackColor = SystemColors.ControlLight;
            pic.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            Controls.Add(pic);

            lblTitle = new Label();
            lblTitle.AutoSize = false;
            lblTitle.Location = new Point(636, 154);
            lblTitle.Size = new Size(238, 42);
            lblTitle.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblTitle.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
            lblTitle.AutoEllipsis = true;
            Controls.Add(lblTitle);

            lblInfo = new Label();
            lblInfo.AutoSize = false;
            lblInfo.Location = new Point(636, 200);
            lblInfo.Size = new Size(238, 36);
            lblInfo.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblInfo.ForeColor = SystemColors.GrayText;
            lblInfo.AutoEllipsis = true;
            Controls.Add(lblInfo);

            lblDesc = new Label();
            lblDesc.AutoSize = false;
            lblDesc.Location = new Point(636, 242);
            lblDesc.Size = new Size(238, 150);
            lblDesc.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            lblDesc.ForeColor = SystemColors.GrayText;
            Controls.Add(lblDesc);

            lblStatus = new Label();
            lblStatus.AutoSize = false;
            lblStatus.Location = new Point(12, 514);
            lblStatus.Size = new Size(420, 20);
            lblStatus.Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
            lblStatus.AutoEllipsis = true;
            lblStatus.Text = "Nhập tên mod (tiếng Anh) rồi bấm Tìm.";
            Controls.Add(lblStatus);

            btnUse = new Button();
            btnUse.Text = "Dùng tên + icon này";
            btnUse.Location = new Point(656, 508);
            btnUse.Size = new Size(150, 32);
            btnUse.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnUse.Enabled = false;
            btnUse.Click += BtnUse_Click;
            Controls.Add(btnUse);

            btnClose = new Button();
            btnClose.Text = "Đóng";
            btnClose.Location = new Point(814, 508);
            btnClose.Size = new Size(70, 32);
            btnClose.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnClose.DialogResult = DialogResult.Cancel;
            Controls.Add(btnClose);

            chkChangeId = new CheckBox();
            chkChangeId.Text = "Đổi luôn ID mod (slug + đuôi riêng)";
            chkChangeId.Location = new Point(398, 512);
            chkChangeId.Size = new Size(250, 24);
            chkChangeId.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            chkChangeId.Checked = true;
            Controls.Add(chkChangeId);

            CancelButton = btnClose;
        }

        private async void Picker_Shown(object sender, EventArgs e)
        {
            txtQuery.Text = "";
            await LoadInitialList();
        }

        private async void BtnSearch_Click(object sender, EventArgs e)
        {
            string q = (txtQuery.Text ?? "").Trim();
            if (q.Length == 0) await LoadInitialList();
            else await DoSearch(q, false);
        }

        private async Task LoadInitialList()
        {
            if (busy) return;
            busy = true;
            btnSearch.Enabled = false;
            btnUse.Enabled = false;
            lblStatus.Text = "Đang tải danh sách mod phổ biến trên Modrinth…";
            try
            {
                List<ModrinthInfo> list = await ModrinthClient.PopularAsync(100);
                if (fallbackModId.Length > 0)
                {
                    try
                    {
                        ModrinthInfo auto = await ModrinthClient.FetchAsync(fallbackModId);
                        if (auto != null)
                        {
                            bool exists = false;
                            foreach (ModrinthInfo m in list)
                            {
                                if ((!string.IsNullOrEmpty(m.ProjectId) && m.ProjectId == auto.ProjectId) ||
                                    (!string.IsNullOrEmpty(m.Slug) && m.Slug == auto.Slug))
                                {
                                    exists = true;
                                    break;
                                }
                            }
                            if (!exists) list.Insert(0, auto);
                        }
                    }
                    catch
                    {
                        // không tự nhận diện được mod hiện tại thì vẫn dùng danh sách phổ biến
                    }
                }
                SetResults(list, list.Count == 0
                    ? "Không tải được danh sách mod. Hãy gõ tên mod rồi bấm Tìm."
                    : "Danh sách mod Fabric phổ biến. Gõ tên để tìm thêm, hoặc chọn một mod rồi bấm \"Dùng tên + icon này\".");
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Lỗi: " + ex.Message;
            }
            finally
            {
                busy = false;
                btnSearch.Enabled = true;
            }
        }

        private async Task DoSearch(string query, bool allowFallback)
        {
            if (busy) return;
            query = (query ?? "").Trim();
            if (query.Length == 0)
            {
                lblStatus.Text = "Nhập tên mod cần tìm.";
                return;
            }

            busy = true;
            btnSearch.Enabled = false;
            btnUse.Enabled = false;
            lblStatus.Text = "Đang tìm \"" + query + "\" trên Modrinth…";
            lv.Items.Clear();
            selected = null;
            lblTitle.Text = "";
            lblInfo.Text = "";
            lblDesc.Text = "";
            if (pic.Image != null)
            {
                Image old = pic.Image;
                pic.Image = null;
                old.Dispose();
            }

            try
            {
                List<ModrinthInfo> list = await ModrinthClient.SearchAsync(query, 100);
                if (list.Count == 0 && allowFallback && fallbackModId.Length > 0)
                {
                    ModrinthInfo auto = await ModrinthClient.FetchAsync(fallbackModId);
                    if (auto != null) list.Add(auto);
                }

                SetResults(list, list.Count == 0
                    ? "Không tìm thấy mod nào với \"" + query + "\". Thử từ khoá khác."
                    : ("Có " + list.Count + " kết quả. Chọn một mod rồi bấm \"Dùng tên + icon này\" (hoặc nháy đúp)."));
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Lỗi: " + ex.Message;
            }
            finally
            {
                busy = false;
                btnSearch.Enabled = true;
            }
        }

        private void SetResults(List<ModrinthInfo> list, string statusText)
        {
            listGeneration++;
            int generation = listGeneration;
            rowMap.Clear();
            rowImages.Images.Clear();
            lblStatus.Text = statusText;
            lv.BeginUpdate();
            lv.Items.Clear();
            foreach (ModrinthInfo info in list)
            {
                ListViewItem row = new ListViewItem(string.IsNullOrEmpty(info.Title) ? info.Slug : info.Title);
                row.SubItems.Add(info.Slug ?? "");
                row.SubItems.Add(((long)Math.Round(info.Downloads)).ToString("N0"));
                row.SubItems.Add(Shorten(info.Description, 70));
                row.Tag = info;
                lv.Items.Add(row);
                rowMap[info] = row;
            }
            lv.EndUpdate();
            selected = null;
            lblTitle.Text = "";
            lblInfo.Text = "";
            lblDesc.Text = "";
            btnUse.Enabled = false;
            if (pic.Image != null)
            {
                Image old = pic.Image;
                pic.Image = null;
                old.Dispose();
            }
            if (lv.Items.Count > 0)
            {
                lv.Items[0].Selected = true;
                lv.Items[0].Focused = true;
            }
            if (list.Count > 0) LoadRowIconsAsync(list, generation);
        }

        private async void LoadRowIconsAsync(List<ModrinthInfo> list, int generation)
        {
            List<Task> tasks = new List<Task>();
            foreach (ModrinthInfo info in list)
                tasks.Add(LoadOneRowIconAsync(info, generation));
            try { await Task.WhenAll(tasks.ToArray()); }
            catch
            {
                // lỗi từng icon đã được xử lý riêng
            }
        }

        private async Task LoadOneRowIconAsync(ModrinthInfo info, int generation)
        {
            if (info == null) return;
            await IconLimiter.WaitAsync();
            try
            {
                if (info.IconPng == null)
                {
                    try { info.IconPng = await ModrinthClient.GetBestIconAsync(info); }
                    catch { info.IconPng = null; }
                }
            }
            finally
            {
                IconLimiter.Release();
            }
            if (generation != listGeneration) return;
            if (info.IconPng != null) AssignRowIcon(info, info.IconPng);
        }

        private void AssignRowIcon(ModrinthInfo info, byte[] bytes)
        {
            ListViewItem row;
            if (!rowMap.TryGetValue(info, out row)) return;
            try
            {
                using (System.IO.MemoryStream ms = new System.IO.MemoryStream(bytes))
                using (Image src = Image.FromStream(ms))
                {
                    Bitmap bmp = new Bitmap(src);
                    string key = "m" + (++thumbCounter);
                    rowImages.Images.Add(key, bmp);
                    row.ImageKey = key;
                }
            }
            catch
            {
                // bỏ qua
            }
        }

        private async void Lv_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (lv.SelectedItems.Count == 0) return;
            ModrinthInfo info = lv.SelectedItems[0].Tag as ModrinthInfo;
            selected = info;
            if (info == null) return;

            btnUse.Enabled = true;
            lblTitle.Text = info.Title;
            lblInfo.Text = (info.Slug ?? "") + "\n" + ((long)Math.Round(info.Downloads)).ToString("N0") + " lượt tải";
            lblDesc.Text = info.Description ?? "";

            int request = ++iconRequest;
            if (pic.Image != null)
            {
                Image old = pic.Image;
                pic.Image = null;
                old.Dispose();
            }
            if (info.IconPng != null)
            {
                SetIcon(info.IconPng);
                return;
            }
            try
            {
                byte[] icon = await ModrinthClient.GetBestIconAsync(info);
                if (request != iconRequest || selected != info) return;
                info.IconPng = icon;
                if (icon != null) SetIcon(icon);
            }
            catch
            {
                // không tải được icon thì thôi
            }
        }

        private void SetIcon(byte[] bytes)
        {
            if (bytes == null) return;
            try
            {
                using (System.IO.MemoryStream ms = new System.IO.MemoryStream(bytes))
                using (Image src = Image.FromStream(ms))
                {
                    Image old = pic.Image;
                    pic.Image = new Bitmap(src);
                    if (old != null) old.Dispose();
                }
            }
            catch
            {
                // bỏ qua
            }
        }

        private async void BtnUse_Click(object sender, EventArgs e)
        {
            ModrinthInfo info = selected;
            if (info == null) return;
            btnUse.Enabled = false;
            try
            {
                if (info.IconPng == null)
                    info.IconPng = await ModrinthClient.GetBestIconAsync(info);
                selected = info;
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Lỗi khi tải icon: " + ex.Message;
                btnUse.Enabled = true;
            }
        }

        private static string Shorten(string s, int max)
        {
            if (string.IsNullOrEmpty(s)) return "";
            s = s.Replace("\r", " ").Replace("\n", " ");
            if (s.Length <= max) return s;
            return s.Substring(0, max - 1) + "…";
        }
    }
}
