using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Data.OleDb;
using System.Drawing.Printing;
using System.Drawing.Drawing2D;

namespace CLINIC_Reservation
{
    public partial class Report : Form
    {
        OleDbConnection conn = new OleDbConnection(
           @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=clinic.accdb");

        PrintDocument printDoc = new PrintDocument();
        PrintPreviewDialog preview = new PrintPreviewDialog();

        int currentRow = 0;
        int[] columnWidths;
        int tableWidth;

        Font headerFont = new Font("Arial", 12, FontStyle.Bold);
        Font cellFont = new Font("Arial", 10);

        public Report()
        {
            InitializeComponent();

            printDoc.BeginPrint += PrintDoc_BeginPrint;
            printDoc.PrintPage += PrintDoc_PrintPage;
        }

        private void Report_Load(object sender, EventArgs e)
        {
            comboFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            comboFilter.Items.AddRange(new string[] { "All", "Completed", "Cancelled" });
            comboFilter.SelectedIndex = 0;

            LoadStatusTable("All", "");

            preview.Document = printDoc;
            preview.Width = 1000;
            preview.Height = 800;

            dataGridReport.EnableHeadersVisualStyles = false;
            dataGridReport.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
            dataGridReport.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
            dataGridReport.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
            dataGridReport.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

            // ✅ Remove gray highlight on the row headers (left boxes)
            dataGridReport.RowHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
            dataGridReport.RowHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

            dataGridReport.DataBindingComplete += (s, ev) =>
            {
                dataGridReport.ClearSelection();
                dataGridReport.CurrentCell = null;
            };

            dataGridReport.ClearSelection();
            dataGridReport.CurrentCell = null;

            MakeRounded(button4, 30);
        }

        private void LoadStatusTable(string filter, string search)
        {
            try
            {
                conn.Open();

                string query = "SELECT * FROM Status WHERE 1=1";

                if (filter == "Completed")
                    query += " AND [Status] = 'Completed'";
                else if (filter == "Cancelled")
                    query += " AND [Status] = 'Cancelled'";

                if (!string.IsNullOrEmpty(search))
                {
                    query += " AND (FullName LIKE @search OR PhoneNumber LIKE @search OR Age LIKE @search OR " +
                             "Gender LIKE @search OR FullAddress LIKE @search OR AppointmentDate LIKE @search OR " +
                             "Reason LIKE @search OR ReservationFee LIKE @search OR Doctor LIKE @search OR Status LIKE @search)";
                }

                OleDbCommand cmd = new OleDbCommand(query, conn);

                if (!string.IsNullOrEmpty(search))
                    cmd.Parameters.AddWithValue("@search", "%" + search + "%");

                OleDbDataAdapter da = new OleDbDataAdapter(cmd);
                DataTable dt = new DataTable();
                da.Fill(dt);

                dataGridReport.DataSource = dt;

                dataGridReport.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                dataGridReport.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

                if (dataGridReport.Columns.Contains("ID"))
                    dataGridReport.Columns["ID"].Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading report: " + ex.Message);
            }
            finally
            {
                conn.Close();
            }
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            LoadStatusTable(comboFilter.SelectedItem.ToString(), textBox1.Text.Trim());
        }

        private void comboFilter_SelectedIndexChanged(object sender, EventArgs e)
        {
            LoadStatusTable(comboFilter.SelectedItem.ToString(), textBox1.Text.Trim());
        }

        private void button4_Click(object sender, EventArgs e)
        {
            if (dataGridReport.Rows.Count == 0)
            {
                MessageBox.Show("No data to print.");
                return;
            }

            DialogResult dr = MessageBox.Show("Do you want to print this report?",
                                              "Print Confirmation",
                                              MessageBoxButtons.YesNo,
                                              MessageBoxIcon.Question);

            if (dr != DialogResult.Yes)
                return;

            PreparePrintData();

            // Print Preview
            printDoc.DefaultPageSettings.Landscape = true;
            preview.Document = printDoc;
            preview.ShowDialog();
        }

        private void PreparePrintData()
        {
            currentRow = 0;
            tableWidth = 0;

            columnWidths = new int[dataGridReport.Columns.Count];

            // Compute total table width
            foreach (DataGridViewColumn col in dataGridReport.Columns)
            {
                if (col.Visible)
                    tableWidth += col.Width;
            }

            int printableWidth = printDoc.DefaultPageSettings.Bounds.Width - 100;

            int index = 0;

            foreach (DataGridViewColumn col in dataGridReport.Columns)
            {
                if (!col.Visible) continue;

                float percent = (float)col.Width / tableWidth;
                columnWidths[index] = (int)(percent * printableWidth);

                index++;
            }
        }

        private void PrintDoc_BeginPrint(object sender, PrintEventArgs e)
        {
            currentRow = 0;
            printDoc.DefaultPageSettings.Landscape = true;

            printDoc.DefaultPageSettings.Margins = new Margins(30, 30, 30, 30);
        }

        private void PrintDoc_PrintPage(object sender, PrintPageEventArgs e)
        {
            e.PageSettings.Landscape = true;  // ✔ siguradong landscape

            int left = e.MarginBounds.Left;
            int top = e.MarginBounds.Top;

            Font headerF = new Font("Arial", 11, FontStyle.Bold);
            Font cellF = new Font("Arial", 9);

            List<DataGridViewColumn> cols = dataGridReport.Columns
                .Cast<DataGridViewColumn>()
                .Where(c => c.Visible)
                .ToList();

            int colCount = cols.Count;

            // === AUTO-FIT COLUMN WIDTHS BASED ON PAPER WIDTH ===
            columnWidths = new int[colCount];
            int pageWidth = e.MarginBounds.Width;
            int equalWidth = pageWidth / colCount;

            for (int i = 0; i < colCount; i++)
                columnWidths[i] = equalWidth;

            // === DRAW TITLE ===
            e.Graphics.DrawString("Clinic Appointment Report",
                new Font("Arial", 17, FontStyle.Bold),
                Brushes.Black, left, top);

            top += 45;

            // === DRAW HEADER ===
            int colX = left;

            for (int i = 0; i < colCount; i++)
            {
                Rectangle rect = new Rectangle(colX, top, columnWidths[i], 40);
                e.Graphics.FillRectangle(Brushes.LightGray, rect);
                e.Graphics.DrawRectangle(Pens.Black, rect);

                e.Graphics.DrawString(cols[i].HeaderText, headerF, Brushes.Black, rect);

                colX += columnWidths[i];
            }

            top += 40;

            // === PRINT ROWS ===
            while (currentRow < dataGridReport.Rows.Count)
            {
                DataGridViewRow row = dataGridReport.Rows[currentRow];

                int rowHeight = CalculateRowHeight(row, cellF, columnWidths);

                // New page check
                if (top + rowHeight > e.MarginBounds.Bottom)
                {
                    e.HasMorePages = true;
                    return;
                }

                colX = left;

                for (int i = 0; i < colCount; i++)
                {
                    string text = row.Cells[cols[i].Index].Value?.ToString() ?? "";

                    Rectangle rect = new Rectangle(colX, top, columnWidths[i], rowHeight);
                    e.Graphics.DrawRectangle(Pens.Black, rect);

                    // AUTO WRAP TEXT
                    e.Graphics.DrawString(text, cellF, Brushes.Black, rect);

                    colX += columnWidths[i];
                }

                top += rowHeight;
                currentRow++;
            }

            e.HasMorePages = false;
        }

        private int CalculateRowHeight(DataGridViewRow row, Font f, int[] colWidths)
        {
            int maxHeight = 22;

            for (int i = 0; i < colWidths.Length; i++)
            {
                string text = row.Cells[i].Value?.ToString() ?? "";
                SizeF size = TextRenderer.MeasureText(text, f,
                            new Size(colWidths[i], int.MaxValue),
                            TextFormatFlags.WordBreak);

                int h = (int)size.Height + 10;
                if (h > maxHeight) maxHeight = h;
            }

            return maxHeight;
        }

        private void MakeRounded(Control control, int radius)
        {
            GraphicsPath path = new GraphicsPath();
            path.StartFigure();
            path.AddArc(new Rectangle(0, 0, radius, radius), 180, 90);
            path.AddArc(new Rectangle(control.Width - radius, 0, radius, radius), 270, 90);
            path.AddArc(new Rectangle(control.Width - radius, control.Height - radius, radius, radius), 0, 90);
            path.AddArc(new Rectangle(0, control.Height - radius, radius, radius), 90, 90);
            path.CloseFigure();
            control.Region = new Region(path);
        }

        private void dataGridReport_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}