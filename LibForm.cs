using LibrarySystem.Business;
using LibrarySystem.Models;

namespace LibrarySystem
{
    // The UI layer. It never touches JSON or the lists directly; it only calls LibraryService.
    // Controls are created in code, so there is no Designer file to maintain.
    public class LibForm : Form
    {
        // green is lifer :: on top :3
        private static readonly Color Bg = ColorTranslator.FromHtml("#F4FAF6");      // window background
        private static readonly Color Surface = Color.White;                         // header, inputs, grids
        private static readonly Color Accent = ColorTranslator.FromHtml("#9ED8B4");  // light green
        private static readonly Color AccentHover = ColorTranslator.FromHtml("#8CCDA6");
        private static readonly Color Soft = ColorTranslator.FromHtml("#E4F4EA");    // very light green
        private static readonly Color Line = ColorTranslator.FromHtml("#D6E8DC");    // borders
        private static readonly Color Ink = ColorTranslator.FromHtml("#2B4A3A");     // main text
        private static readonly Color Muted = ColorTranslator.FromHtml("#7A9486");   // secondary text
        private static readonly Color Danger = ColorTranslator.FromHtml("#C0504D");  // overdue

        private readonly LibraryService _service;

        // Pages and navigation
        private readonly Panel pnlBooks = new() { Dock = DockStyle.Fill, Visible = false };
        private readonly Panel pnlMembers = new() { Dock = DockStyle.Fill, Visible = false };
        private readonly Panel pnlLoans = new() { Dock = DockStyle.Fill, Visible = false };
        private readonly List<(Button Button, Panel Page)> _navItems = new();

        // Books page
        private readonly DataGridView dgvBooks = CreateGrid();
        private readonly TextBox txtSearch = new() { PlaceholderText = "Search title, author, category, ID...", Width = 260 };
        private readonly TextBox txtTitle = new() { PlaceholderText = "Title", Width = 180 };
        private readonly TextBox txtAuthor = new() { PlaceholderText = "Author", Width = 140 };
        private readonly TextBox txtCategory = new() { PlaceholderText = "Category", Width = 110 };
        private readonly NumericUpDown nudCopies = new() { Minimum = 1, Maximum = 100, Value = 1, Width = 55 };

        // Members page
        private readonly DataGridView dgvMembers = CreateGrid();
        private readonly TextBox txtMemberName = new() { PlaceholderText = "Full name", Width = 220 };
        private readonly TextBox txtMemberEmail = new() { PlaceholderText = "Email", Width = 240 };

        // Loans page
        private readonly DataGridView dgvLoans = CreateGrid();
        private readonly ComboBox cboMember = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
        private readonly ComboBox cboBook = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 280 };
        private readonly ComboBox cboView = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 190 };
        private readonly Label lblFineTotal = new() { AutoSize = true, Margin = new Padding(20, 8, 0, 0) };

        // Status bar
        private readonly ToolStripStatusLabel lblStatus = new() { Text = "Ready" };
        private readonly ToolStripStatusLabel lblStats = new() { Spring = true, TextAlign = ContentAlignment.MiddleRight };

        public LibForm(LibraryService service)
        {
            _service = service;
            BuildUi();
            RefreshAll();
        }

        // UI design
        private void BuildUi()
        {
            Text = "PUP Library System";
            Font = new Font("Segoe UI", 10f);
            BackColor = Bg;
            ForeColor = Ink;
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(980, 600);
            MinimumSize = new Size(820, 460);

            // Header: title on the left, navigation next to it
            var header = new Panel { Dock = DockStyle.Top, Height = 60, BackColor = Surface, Padding = new Padding(20, 0, 20, 0) };
            var title = new Label
            {
                Text = "PUP Library System",
                Dock = DockStyle.Left,
                AutoSize = false,
                Width = 250,                       // was 130
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font("Segoe UI Semibold", 15f),
                ForeColor = Ink
            };
            var nav = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                Padding = new Padding(0, 12, 0, 0),
                BackColor = Surface
            };
            AddNav(nav, "Books", pnlBooks);
            AddNav(nav, "Members", pnlMembers);
            AddNav(nav, "Overdue", pnlLoans);
            header.Controls.Add(nav);     // Fill first, then the docked-left title
            header.Controls.Add(title);

            // thin green line under the header
            var divider = new Panel { Dock = DockStyle.Top, Height = 2, BackColor = Accent };

            BuildBooksPage();
            BuildMembersPage();
            BuildLoansPage();

            var content = new Panel { Dock = DockStyle.Fill, Padding = new Padding(20, 16, 20, 12), BackColor = Bg };
            content.Controls.Add(pnlBooks);
            content.Controls.Add(pnlMembers);
            content.Controls.Add(pnlLoans);

            var status = new StatusStrip { BackColor = Surface, SizingGrip = false };
            lblStatus.ForeColor = Muted;
            lblStats.ForeColor = Muted;
            status.Items.Add(lblStatus);
            status.Items.Add(lblStats);

            // Fill control first, then the docked edges (last added is docked first)
            Controls.Add(content);
            Controls.Add(divider);
            Controls.Add(header);
            Controls.Add(status);

            ShowPage(pnlBooks);
        }

        private void AddNav(FlowLayoutPanel host, string text, Panel page)
        {
            var btn = new Button
            {
                Text = text,
                Width = 100,
                Height = 34,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(0, 0, 6, 0),
                Font = new Font("Segoe UI", 10f)
            };
            btn.FlatAppearance.BorderSize = 0;
            btn.Click += (s, e) => ShowPage(page);
            _navItems.Add((btn, page));
            host.Controls.Add(btn);
        }

        private void ShowPage(Panel target)
        {
            foreach (var (button, page) in _navItems)
            {
                bool active = page == target;
                page.Visible = active;
                button.BackColor = active ? Accent : Surface;
                button.ForeColor = active ? Ink : Muted;
                button.FlatAppearance.MouseOverBackColor = active ? Accent : Soft;
                button.FlatAppearance.MouseDownBackColor = Accent;
            }
        }

        private void BuildBooksPage()
        {
            var searchRow = NewRow();
            StyleInput(txtSearch);
            searchRow.Controls.Add(txtSearch);
            txtSearch.TextChanged += (s, e) => RefreshBooks();

            var addRow = NewRow();
            foreach (var t in new[] { txtTitle, txtAuthor, txtCategory }) StyleInput(t);
            StyleNumeric(nudCopies);
            var btnAdd = MakeButton("Add book", primary: true);
            var btnDelete = MakeButton("Delete", primary: false);
            btnAdd.Click += btnAddBook_Click;
            btnDelete.Click += btnDeleteBook_Click;
            addRow.Controls.AddRange(new Control[] { txtTitle, txtAuthor, txtCategory,
                MakeCaption("Copies"), nudCopies, btnAdd, btnDelete });

            // Fill control first, then docked rows (search ends up on top)
            pnlBooks.Controls.Add(dgvBooks);
            pnlBooks.Controls.Add(addRow);
            pnlBooks.Controls.Add(searchRow);
        }

        private void BuildMembersPage()
        {
            var row = NewRow();
            StyleInput(txtMemberName);
            StyleInput(txtMemberEmail);
            var btnAdd = MakeButton("Add member", primary: true);
            var btnDelete = MakeButton("Delete", primary: false);
            btnAdd.Click += btnAddMember_Click;
            btnDelete.Click += btnDeleteMember_Click;
            row.Controls.AddRange(new Control[] { txtMemberName, txtMemberEmail, btnAdd, btnDelete });

            pnlMembers.Controls.Add(dgvMembers);
            pnlMembers.Controls.Add(row);
        }

        private void BuildLoansPage()
        {
            var row = NewRow();
            StyleCombo(cboMember);
            StyleCombo(cboBook);
            StyleCombo(cboView);
            cboView.Items.AddRange(new object[] { "Overdue with fine", "Active loans", "All history" });
            cboView.SelectedIndex = 0;                       // default: overdue with fine
            cboView.SelectedIndexChanged += (s, e) => RefreshLoans();
            lblFineTotal.Font = new Font("Segoe UI Semibold", 10f);
            var btnBorrow = MakeButton("Borrow", primary: true);
            var btnReturn = MakeButton("Return selected", primary: false, width: 130);
            btnBorrow.Click += btnBorrow_Click;
            btnReturn.Click += btnReturn_Click;
            row.Controls.AddRange(new Control[] {
                MakeCaption("Member"), cboMember, MakeCaption("Book"), cboBook,
                btnBorrow });

            var viewRow = NewRow();
            btnReturn.Text = "Return && pay fine";
            btnReturn.Width = 150;
            viewRow.Controls.AddRange(new Control[] {
                MakeCaption("Show"), cboView, btnReturn, lblFineTotal });

            dgvLoans.CellFormatting += dgvLoans_CellFormatting;

            pnlLoans.Controls.Add(dgvLoans);
            pnlLoans.Controls.Add(viewRow);
            pnlLoans.Controls.Add(row);
        }

        // ================= STYLE HELPERS =================
        private static FlowLayoutPanel NewRow() => new()
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Padding = new Padding(0, 0, 0, 10),
            WrapContents = true,
            BackColor = Color.Transparent
        };

        private static Label MakeCaption(string text) => new()
        {
            Text = text,
            AutoSize = true,
            ForeColor = Muted,
            Margin = new Padding(10, 8, 4, 0)
        };

        private static Button MakeButton(string text, bool primary, int width = 110)
        {
            var btn = new Button
            {
                Text = text,
                Width = width,
                Height = 30,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand,
                Margin = new Padding(6, 2, 0, 2),
                UseVisualStyleBackColor = false,
                ForeColor = Ink
            };
            btn.FlatAppearance.BorderSize = 1;
            if (primary)
            {
                btn.BackColor = Accent;
                btn.FlatAppearance.BorderColor = Accent;
                btn.FlatAppearance.MouseOverBackColor = AccentHover;
            }
            else
            {
                btn.BackColor = Surface;
                btn.FlatAppearance.BorderColor = Line;
                btn.FlatAppearance.MouseOverBackColor = Soft;
            }
            return btn;
        }

        private static void StyleInput(TextBox box)
        {
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Surface;
            box.ForeColor = Ink;
            box.Margin = new Padding(0, 4, 8, 4);
        }

        private static void StyleNumeric(NumericUpDown nud)
        {
            nud.BorderStyle = BorderStyle.FixedSingle;
            nud.BackColor = Surface;
            nud.ForeColor = Ink;
            nud.Margin = new Padding(0, 4, 8, 4);
        }

        private static void StyleCombo(ComboBox cbo)
        {
            cbo.FlatStyle = FlatStyle.Flat;
            cbo.BackColor = Surface;
            cbo.ForeColor = Ink;
            cbo.Margin = new Padding(0, 4, 8, 4);
        }

        private static DataGridView CreateGrid()
        {
            var grid = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                RowHeadersVisible = false,

                // look
                BackgroundColor = Surface,
                BorderStyle = BorderStyle.None,
                GridColor = Line,
                CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
                ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
                EnableHeadersVisualStyles = false,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                ColumnHeadersHeight = 36
            };
            grid.RowTemplate.Height = 32;

            grid.ColumnHeadersDefaultCellStyle.BackColor = Soft;
            grid.ColumnHeadersDefaultCellStyle.ForeColor = Ink;
            grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Soft;
            grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Ink;
            grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI Semibold", 10f);
            grid.ColumnHeadersDefaultCellStyle.Padding = new Padding(8, 0, 0, 0);

            grid.DefaultCellStyle.BackColor = Surface;
            grid.DefaultCellStyle.ForeColor = Ink;
            grid.DefaultCellStyle.SelectionBackColor = Accent;
            grid.DefaultCellStyle.SelectionForeColor = Ink;
            grid.DefaultCellStyle.Padding = new Padding(8, 0, 0, 0);

            grid.AlternatingRowsDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#F8FCF9");
            return grid;
        }

        // ================= REFRESH =================
        private void RefreshAll()
        {
            RefreshBooks();
            RefreshMembers();
            RefreshLoans();
            RefreshCombos();

            var s = _service.GetStats();
            lblStats.Text = $"{s.Titles} titles ({s.Copies} copies)   {s.Members} members   " +
                            $"{s.OnLoan} on loan   {s.Overdue} overdue   " +
                            $"fines PHP {_service.GetOutstandingFines():N2}";
        }

        private void RefreshBooks()
        {
            dgvBooks.DataSource = _service.GetBooks(txtSearch.Text).ToList();
            if (dgvBooks.Columns["Id"] != null)          // show the auto ID as "Book ID"
            {
                dgvBooks.Columns["Id"]!.HeaderText = "Book ID";
                dgvBooks.Columns["Id"]!.FillWeight = 40;
            }
        }

        private void RefreshMembers()
        {
            dgvMembers.DataSource = _service.GetMembers().ToList();
            HideColumn(dgvMembers, "Id");
            if (dgvMembers.Columns["JoinedOn"] != null)
                dgvMembers.Columns["JoinedOn"]!.DefaultCellStyle.Format = "yyyy-MM-dd";
        }

        private void RefreshLoans()
        {
            LoanFilter filter = cboView.SelectedIndex switch
            {
                0 => LoanFilter.Overdue,
                1 => LoanFilter.Active,
                _ => LoanFilter.All
            };
            dgvLoans.DataSource = _service.GetLoans(filter).ToList();
            HideColumn(dgvLoans, "Id");

            if (dgvLoans.Columns["DaysLate"] != null)
            {
                dgvLoans.Columns["DaysLate"]!.HeaderText = "Days Late";
                dgvLoans.Columns["DaysLate"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }
            if (dgvLoans.Columns["Fine"] != null)
            {
                dgvLoans.Columns["Fine"]!.HeaderText = "Fine (PHP)";
                dgvLoans.Columns["Fine"]!.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            }

            decimal outstanding = _service.GetOutstandingFines();
            lblFineTotal.Text = $"Outstanding fines: PHP {outstanding:N2}";
            lblFineTotal.ForeColor = outstanding > 0 ? Danger : Muted;
        }

        private void RefreshCombos()
        {
            cboMember.DataSource = _service.GetMembers().ToList();   // shows Member.ToString()
            cboBook.DataSource = _service.GetAvailableBooks().ToList();
        }

        private static void HideColumn(DataGridView grid, string name)
        {
            if (grid.Columns[name] != null) grid.Columns[name]!.Visible = false;
        }

        // ================= BOOK EVENTS =================
        private void btnAddBook_Click(object? sender, EventArgs e)
        {
            Run(() =>
            {
                _service.AddBook(txtTitle.Text, txtAuthor.Text,
                                 txtCategory.Text, (int)nudCopies.Value);
                txtTitle.Clear(); txtAuthor.Clear(); txtCategory.Clear();
                nudCopies.Value = 1;
                txtTitle.Focus();
                lblStatus.Text = "Book added.";
            });
        }

        private void btnDeleteBook_Click(object? sender, EventArgs e)
        {
            if (dgvBooks.CurrentRow?.DataBoundItem is not Book book)
            {
                MessageBox.Show("Select a book first.");
                return;
            }
            if (!Confirm($"Delete \"{book.Title}\"?")) return;

            Run(() =>
            {
                _service.RemoveBook(book.Id);
                lblStatus.Text = "Book deleted.";
            });
        }

        // ================= MEMBER EVENTS =================
        private void btnAddMember_Click(object? sender, EventArgs e)
        {
            Run(() =>
            {
                _service.AddMember(txtMemberName.Text, txtMemberEmail.Text);
                txtMemberName.Clear(); txtMemberEmail.Clear();
                txtMemberName.Focus();
                lblStatus.Text = "Member added.";
            });
        }

        private void btnDeleteMember_Click(object? sender, EventArgs e)
        {
            if (dgvMembers.CurrentRow?.DataBoundItem is not Member member)
            {
                MessageBox.Show("Select a member first.");
                return;
            }
            if (!Confirm($"Delete member {member.FullName}?")) return;

            Run(() =>
            {
                _service.RemoveMember(member.Id);
                lblStatus.Text = "Member deleted.";
            });
        }

        // ================= LOAN EVENTS =================
        private void btnBorrow_Click(object? sender, EventArgs e)
        {
            if (cboMember.SelectedItem is not Member member || cboBook.SelectedItem is not Book book)
            {
                MessageBox.Show("Choose a member and an available book.");
                return;
            }

            Run(() =>
            {
                _service.BorrowBook(book.Id, member.Id);
                lblStatus.Text = $"{member.FullName} borrowed \"{book.Title}\". " +
                                 $"Due in {LibraryService.LoanDays} days.";
            });
        }

        private void btnReturn_Click(object? sender, EventArgs e)
        {
            if (dgvLoans.CurrentRow?.DataBoundItem is not LoanView loan)
            {
                MessageBox.Show("Select a loan first.");
                return;
            }

            Run(() =>
            {
                decimal fine = _service.ReturnBook(loan.Id);
                lblStatus.Text = "Book returned.";
                if (fine > 0)
                    MessageBox.Show($"Returned late. Fine: PHP {fine:N2}", "Fine",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
        }

        // Overdue rows are shown in a soft red
        private void dgvLoans_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            if (e.RowIndex < 0) return;
            if (dgvLoans.Rows[e.RowIndex].DataBoundItem is LoanView { Status: "OVERDUE" } && e.CellStyle != null)
            {
                e.CellStyle.ForeColor = Danger;
                e.CellStyle.SelectionForeColor = Danger;
            }
        }

        // ================= HELPERS =================
        // One place for error handling: business-rule errors are warnings, anything else is an error.
        private void Run(Action action)
        {
            try
            {
                action();
                RefreshAll();
            }
            catch (LibraryException ex)
            {
                MessageBox.Show(ex.Message, "Cannot Continue",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (Exception ex)
            {
                MessageBox.Show("Unexpected error: " + ex.Message, "Error",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static bool Confirm(string message) =>
            MessageBox.Show(message, "Confirm", MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) == DialogResult.Yes;
    }
}
