using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Drawing.Drawing2D;

namespace CLINIC_Reservation
{
    public partial class StaffAcc : Form
    {
        private string connectionString = @"Provider = Microsoft.ACE.OLEDB.12.0; Data Source = Clinic.accdb";
        private int selectedID = 0;

        // ✅ MAIN DATATABLE FOR SEARCHING
        private DataTable signupTable = new DataTable();

        public StaffAcc()
        {
            InitializeComponent();
        }

        private void StaffAcc_Load(object sender, EventArgs e)
        {
            LoadSignupData();

            dataGridView1.Columns["ID"].Visible = false;

            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;

            dataGridView1.EnableHeadersVisualStyles = false;
            dataGridView1.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
            dataGridView1.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
            dataGridView1.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

            dataGridView1.RowHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
            dataGridView1.RowHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

            dataGridView1.DataBindingComplete += (s, ev) =>
            {
                dataGridView1.ClearSelection();
                dataGridView1.CurrentCell = null;
            };

            dataGridView1.ClearSelection();
            dataGridView1.CurrentCell = null;

            dataGridView1.CellClick += dataGridView1_CellClick;

            MakeRounded(btnActive, 30);
            MakeRounded(btnInactive, 30);
        }

        // ✅ LOAD DATA INTO signupTable FOR SEARCHING
        private void LoadSignupData()
        {
            try
            {
                using (OleDbConnection connection = new OleDbConnection(connectionString))
                {
                    connection.Open();

                    string query = "SELECT ID, [First Name], [Last Name], [Phone Number], [Gender], [Email], [Account Status] FROM SignUp";

                    OleDbDataAdapter adapter = new OleDbDataAdapter(query, connection);

                    signupTable = new DataTable();
                    adapter.Fill(signupTable);

                    dataGridView1.DataSource = signupTable;

                    dataGridView1.ClearSelection();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("⚠️ Error loading data: " + ex.Message,
                                "Load Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // ✅ SEARCH FILTER FUNCTION
        private void FilterData(string search)
        {
            if (signupTable == null || signupTable.Rows.Count == 0)
                return;

            DataView dv = signupTable.DefaultView;

            dv.RowFilter =
                $"[First Name] LIKE '%{search.Replace("'", "''")}%' OR " +
                $"[Last Name] LIKE '%{search.Replace("'", "''")}%' OR " +
                $"[Email] LIKE '%{search.Replace("'", "''")}%' OR " +
                $"[Phone Number] LIKE '%{search.Replace("'", "''")}%' OR " +
                $"[Gender] LIKE '%{search.Replace("'", "''")}%' OR " +
                $"[Account Status] LIKE '%{search.Replace("'", "''")}%'";

            dataGridView1.ClearSelection();
            selectedID = 0;
        }

        // ✅ SEARCH LIVE FILTER
        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            FilterData(textBox1.Text.Trim());
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            TrySelectIDFromRow(e.RowIndex);
        }

        private void dataGridView1_RowHeaderMouseClick(object sender, DataGridViewCellMouseEventArgs e)
        {
            if (e.RowIndex < 0) return;

            TrySelectIDFromRow(e.RowIndex);
        }

        private void TrySelectIDFromRow(int rowIndex)
        {
            try
            {
                var cellValue = dataGridView1.Rows[rowIndex].Cells["ID"].Value;

                if (cellValue != null && int.TryParse(cellValue.ToString(), out int idValue))
                {
                    selectedID = idValue;
                }
                else
                {
                    selectedID = 0;
                }
            }
            catch
            {
                selectedID = 0;
            }
        }

        private void btnActive_Click(object sender, EventArgs e)
        {
            if (selectedID == 0)
            {
                MessageBox.Show("⚠️ Please select an account first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string currentStatus = GetCurrentAccountStatus(selectedID);

                if (currentStatus == "Active")
                {
                    MessageBox.Show("✅ This account is already Active.", "Already Active", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DialogResult result = MessageBox.Show($"Are you sure you want to set this account to ACTIVE?\n\n",
                    "Confirm Activation", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (result == DialogResult.Yes)
                {
                    UpdateAccountStatus(selectedID, "Active");
                    MessageBox.Show("✅ Account successfully activated!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadSignupData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnInactive_Click(object sender, EventArgs e)
        {
            if (selectedID == 0)
            {
                MessageBox.Show("⚠️ Please select an account first.", "No Selection", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                string currentStatus = GetCurrentAccountStatus(selectedID);

                if (currentStatus == "Inactive")
                {
                    MessageBox.Show("✅ This account is already Inactive.", "Already Inactive", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DialogResult result = MessageBox.Show($"Are you sure you want to set this account to INACTIVE?\n\nNote: This account will not be able to login.",
                    "Confirm Deactivation", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (result == DialogResult.Yes)
                {
                    UpdateAccountStatus(selectedID, "Inactive");
                    MessageBox.Show("✅ Account successfully deactivated!", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    LoadSignupData();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ Error: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private string GetCurrentAccountStatus(int accountID)
        {
            using (OleDbConnection connection = new OleDbConnection(connectionString))
            {
                connection.Open();
                string query = "SELECT [Account Status] FROM SignUp WHERE ID = ?";
                OleDbCommand cmd = new OleDbCommand(query, connection);
                cmd.Parameters.AddWithValue("?", accountID);

                object result = cmd.ExecuteScalar();
                return result?.ToString() ?? "";
            }
        }

        private void UpdateAccountStatus(int accountID, string status)
        {
            using (OleDbConnection connection = new OleDbConnection(connectionString))
            {
                connection.Open();
                string query = "UPDATE SignUp SET [Account Status] = ? WHERE ID = ?";
                OleDbCommand cmd = new OleDbCommand(query, connection);
                cmd.Parameters.AddWithValue("?", status);
                cmd.Parameters.AddWithValue("?", accountID);
                cmd.ExecuteNonQuery();
            }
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
    }
}