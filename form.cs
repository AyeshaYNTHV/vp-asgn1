using System;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;

namespace StockROIAnalyzer
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    public class MainForm : Form
    {
        private TextBox txtInvestor, txtBuy, txtSell;
        private ComboBox cmbCompany;
        private RadioButton rbFiler, rbNonFiler;
        private Button btnAddRecord, btnCompute, btnClear, btnExit;
        private DataGridView dgv;

        // company tax rates as decimal (5% => 0.05m)
        private readonly decimal[] companyRates = new decimal[] { 0.05m, 0.055m, 0.075m, 0.063m, 0.099m };

        public MainForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.Text = "Stock ROI Analyzer";
            this.ClientSize = new Size(1000, 720);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Font = new Font("Segoe UI", 9F, FontStyle.Regular);

            // Investor
            Label lblInvestor = new Label { Text = "Investor Name:", Left = 20, Top = 18, Width = 110 };
            txtInvestor = new TextBox { Left = 140, Top = 14, Width = 260 };

            // Tax status
            Label lblTax = new Label { Text = "Tax Status:", Left = 420, Top = 18, Width = 70 };
            rbFiler = new RadioButton { Text = "Filer (2%)", Left = 500, Top = 16, AutoSize = true, Checked = true };
            rbNonFiler = new RadioButton { Text = "Non-Filer (4%)", Left = 600, Top = 16, AutoSize = true };

            // Company
            Label lblCompany = new Label { Text = "Company:", Left = 20, Top = 60, Width = 110 };
            cmbCompany = new ComboBox { Left = 140, Top = 56, Width = 320, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbCompany.Items.AddRange(new string[]
            {
                "Company A (5%)",
                "Company B (5.5%)",
                "Company C (7.5%)",
                "Company D (6.3%)",
                "Company E (9.9%)"
            });
            cmbCompany.SelectedIndex = 0;

            // Buy / Sell
            Label lblBuy = new Label { Text = "Buy Amount:", Left = 20, Top = 100, Width = 110 };
            txtBuy = new TextBox { Left = 140, Top = 96, Width = 220 };   // wider to prevent clipping
            Label lblSell = new Label { Text = "Sell Amount:", Left = 380, Top = 100, Width = 90 };
            txtSell = new TextBox { Left = 475, Top = 96, Width = 220 };  // wider

            // Add record button
            btnAddRecord = new Button { Text = "Add Record", Left = 720, Top = 94, Width = 140, Height = 34 };
            btnAddRecord.Click += BtnAddRecord_Click;

            // Data grid
            dgv = new DataGridView
            {
                Left = 20,
                Top = 150,
                Width = 940,
                Height = 420,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize
            };

            dgv.Columns.Add("Company", "Company");
            dgv.Columns.Add("Buy", "Buy");
            dgv.Columns.Add("Sell", "Sell");
            dgv.Columns.Add("Profit", "Profit");
            dgv.Columns.Add("CoTax%", "CoTax%");
            dgv.Columns.Add("GovTax%", "GovTax%");
            dgv.Columns.Add("Taxes", "Taxes");
            dgv.Columns.Add("NetProfit", "NetProfit");
            dgv.Columns.Add("ROI%", "ROI%");

            // Make numeric columns right-aligned and set reasonable min widths
            dgv.Columns["Company"].Width = 200;
            dgv.Columns["Buy"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns["Sell"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns["Profit"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns["Taxes"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns["NetProfit"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgv.Columns["ROI%"].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;

            dgv.Columns["Buy"].Width = 110;
            dgv.Columns["Sell"].Width = 110;
            dgv.Columns["Profit"].Width = 110;
            dgv.Columns["CoTax%"].Width = 70;
            dgv.Columns["GovTax%"].Width = 70;
            dgv.Columns["Taxes"].Width = 110;
            dgv.Columns["NetProfit"].Width = 110;
            dgv.Columns["ROI%"].Width = 80;

            // Auto-resize so headers/values show nicely if window is resized
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgv.Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom;

            // Buttons bottom
            btnCompute = new Button { Text = "Compute Best ROI", Left = 140, Top = 590, Width = 180, Height = 42 };
            btnCompute.Click += BtnCompute_Click;

            btnClear = new Button { Text = "Clear All", Left = 360, Top = 590, Width = 140, Height = 42 };
            btnClear.Click += BtnClear_Click;

            btnExit = new Button { Text = "Close App", Left = 520, Top = 590, Width = 140, Height = 42 };
            btnExit.Click += (s, e) => this.Close();

            // Small help label
            Label lblHint = new Label
            {
                Text = "Add one or more records then press 'Compute Best ROI' to find the top investment.",
                Left = 20,
                Top = 640,
                Width = 940,
                ForeColor = Color.DarkBlue
            };

            // Add all controls
            this.Controls.AddRange(new Control[]
            {
                lblInvestor, txtInvestor, lblTax, rbFiler, rbNonFiler,
                lblCompany, cmbCompany,
                lblBuy, txtBuy, lblSell, txtSell,
                btnAddRecord,
                dgv,
                btnCompute, btnClear, btnExit,
                lblHint
            });

            // Make sure text boxes accept numbers comfortably (set large fonts optional)
            txtBuy.Font = new Font(this.Font.FontFamily, 10);
            txtSell.Font = new Font(this.Font.FontFamily, 10);
            txtInvestor.Font = new Font(this.Font.FontFamily, 10);
        }

        private void BtnAddRecord_Click(object sender, EventArgs e)
        {
            // Validate investor name
            if (string.IsNullOrWhiteSpace(txtInvestor.Text))
            {
                MessageBox.Show("Please enter Investor Name.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtInvestor.Focus();
                return;
            }

            // Validate company selected
            if (cmbCompany.SelectedIndex < 0)
            {
                MessageBox.Show("Please choose a company.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                cmbCompany.Focus();
                return;
            }

            // Parse amounts
            if (!decimal.TryParse(txtBuy.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal buy))
            {
                // Try current culture as fallback
                if (!decimal.TryParse(txtBuy.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out buy))
                {
                    MessageBox.Show("Enter a valid Buy amount (numbers only).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtBuy.Focus();
                    return;
                }
            }

            if (!decimal.TryParse(txtSell.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal sell))
            {
                if (!decimal.TryParse(txtSell.Text.Trim(), NumberStyles.Number, CultureInfo.CurrentCulture, out sell))
                {
                    MessageBox.Show("Enter a valid Sell amount (numbers only).", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    txtSell.Focus();
                    return;
                }
            }

            if (buy < 0 || sell < 0)
            {
                MessageBox.Show("Buy and Sell amounts must be non-negative.", "Validation", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Calculate profit and taxes
            decimal profit = sell - buy;
            decimal companyTaxRate = companyRates[cmbCompany.SelectedIndex];
            decimal govTaxRate = rbFiler.Checked ? 0.02m : 0.04m;

            decimal companyTaxAmount = 0m;
            decimal govTaxAmount = 0m;
            decimal totalTax = 0m;
            decimal netProfit = profit;
            decimal roiPercent = 0m;

            if (profit > 0)
            {
                companyTaxAmount = Math.Round(profit * companyTaxRate, 2);
                govTaxAmount = Math.Round(profit * govTaxRate, 2);
                totalTax = companyTaxAmount + govTaxAmount;
                netProfit = profit - totalTax;
                if (buy != 0)
                    roiPercent = Math.Round((netProfit / buy) * 100m, 2);
            }

            // Format strings using invariant so they look consistent on screenshots
            string buyStr = buy.ToString("N2", CultureInfo.InvariantCulture);
            string sellStr = sell.ToString("N2", CultureInfo.InvariantCulture);
            string profitStr = profit.ToString("N2", CultureInfo.InvariantCulture);
            string companyTaxPctStr = (companyTaxRate * 100m).ToString("0.##", CultureInfo.InvariantCulture);
            string govTaxPctStr = (govTaxRate * 100m).ToString("0.##", CultureInfo.InvariantCulture);
            string taxesStr = totalTax.ToString("N2", CultureInfo.InvariantCulture);
            string netStr = netProfit.ToString("N2", CultureInfo.InvariantCulture);
            string roiStr = roiPercent.ToString("F2", CultureInfo.InvariantCulture);

            dgv.Rows.Add(new object[]
            {
                cmbCompany.SelectedItem.ToString(),
                buyStr,
                sellStr,
                profitStr,
                companyTaxPctStr,
                govTaxPctStr,
                taxesStr,
                netStr,
                roiStr
            });

            // After adding, auto-adjust columns so values are visible
            AutoAdjustGridColumns();

            // Clear buy/sell boxes for next entry
            txtBuy.Clear();
            txtSell.Clear();
            txtBuy.Focus();
        }

        private void BtnCompute_Click(object sender, EventArgs e)
        {
            if (dgv.Rows.Count == 0)
            {
                MessageBox.Show("No records found. Add records first.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            decimal bestRoi = decimal.MinValue;
            int bestRow = -1;

            for (int i = 0; i < dgv.Rows.Count; i++)
            {
                var cell = dgv.Rows[i].Cells["ROI%"].Value;
                if (cell == null) continue;

                // Parse ROI value stored as string
                if (decimal.TryParse(cell.ToString(), NumberStyles.Number, CultureInfo.InvariantCulture, out decimal roi))
                {
                    if (roi > bestRoi)
                    {
                        bestRoi = roi;
                        bestRow = i;
                    }
                }
            }

            // Clear previous highlights
            foreach (DataGridViewRow row in dgv.Rows)
                row.DefaultCellStyle.BackColor = Color.White;

            if (bestRow >= 0)
            {
                dgv.Rows[bestRow].DefaultCellStyle.BackColor = Color.LightGreen;
                string company = dgv.Rows[bestRow].Cells["Company"].Value.ToString();
                string roiText = dgv.Rows[bestRow].Cells["ROI%"].Value.ToString();
                string netText = dgv.Rows[bestRow].Cells["NetProfit"].Value.ToString();

                MessageBox.Show($"Top investment: {company}\nROI: {roiText}%\nNet Profit: {netText}", "Best ROI", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            else
            {
                MessageBox.Show("Could not determine best ROI (check values).", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
        }

        private void BtnClear_Click(object sender, EventArgs e)
        {
            dgv.Rows.Clear();
            txtInvestor.Clear();
            txtBuy.Clear();
            txtSell.Clear();
            cmbCompany.SelectedIndex = 0;
            rbFiler.Checked = true;
            txtInvestor.Focus();
        }

        private void AutoAdjustGridColumns()
        {
            // Use AutoSizeColumnsMode to fit content then revert to None to keep widths stable
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.AllCells;
            // Ensure minimum width for some columns
            foreach (DataGridViewColumn c in dgv.Columns)
            {
                if (c.Width < 60) c.Width = 60;
            }
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
        }
    }
}
