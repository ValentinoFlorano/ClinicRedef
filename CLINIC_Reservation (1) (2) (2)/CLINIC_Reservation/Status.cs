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
using System.Data.OleDb;
using System.Drawing.Drawing2D;

namespace CLINIC_Reservation
{
    public partial class Status : Form
    {
        OleDbConnection conn = new OleDbConnection(
           @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=clinic.accdb");

        DataTable originalTable = new DataTable();

        public Status()
        {
            InitializeComponent();
            
        }

        private void Status_Load(object sender, EventArgs e)
        {
            LoadAppointmentStatus();

            dataGridStatus.EnableHeadersVisualStyles = false;
            dataGridStatus.ColumnHeadersDefaultCellStyle.BackColor = SystemColors.Control;
            dataGridStatus.ColumnHeadersDefaultCellStyle.ForeColor = SystemColors.ControlText;
            dataGridStatus.ColumnHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
            dataGridStatus.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

            // ✅ Remove gray highlight on the row headers (left boxes)
            dataGridStatus.RowHeadersDefaultCellStyle.SelectionBackColor = SystemColors.Control;
            dataGridStatus.RowHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;

            dataGridStatus.DataBindingComplete += (s, ev) =>
            {
                dataGridStatus.ClearSelection();
                dataGridStatus.CurrentCell = null;
            };

            dataGridStatus.ClearSelection();
            dataGridStatus  .CurrentCell = null;

            MakeRounded(btnComplete, 30);
            MakeRounded(btnCancel, 30);

        }

        private void LoadAppointmentStatus()
        {
            try
            {
                conn.Open();
                OleDbDataAdapter da = new OleDbDataAdapter(
                    "SELECT * FROM Appointment", conn);

                DataTable dt = new DataTable();
                da.Fill(dt);
                dataGridStatus.DataSource = dt;
                conn.Close();

                originalTable = dt.Copy();

                if (dataGridStatus.Columns.Contains("ID"))
                    dataGridStatus.Columns["ID"].Visible = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading appointments: " + ex.Message);
            }


        }

        

        private void ProcessStatus(string newStatus)
        {
            if (dataGridStatus.SelectedRows.Count == 0)
            {
                MessageBox.Show("Please select an appointment.");
                return;
            }

            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to mark this as {newStatus}?",
                "Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.No)
                return;

            DataGridViewRow row = dataGridStatus.SelectedRows[0];
            int id = Convert.ToInt32(row.Cells["ID"].Value);

            try
            {
                conn.Open();

                
                OleDbCommand update = new OleDbCommand(
                    "UPDATE Appointment SET Status=@stat WHERE ID=@id", conn);
                update.Parameters.AddWithValue("@stat", newStatus);
                update.Parameters.AddWithValue("@id", id);
                update.ExecuteNonQuery();

                
                OleDbCommand insert = new OleDbCommand(
                    "INSERT INTO Status (FullName, PhoneNumber, Age, Gender, FullAddress, AppointmentDate, Reason, ConsultationFee, Doctor, Status) " +
                    "VALUES (@FullName, @PhoneNumber, @Age, @Gender, @FullAddress, @AppointmentDate, @Reason, @ConsultationFee, @Doctor, @Status)", conn);

                insert.Parameters.AddWithValue("@FullName", row.Cells["FullName"].Value.ToString());
                insert.Parameters.AddWithValue("@PhoneNumber", row.Cells["PhoneNumber"].Value.ToString());
                insert.Parameters.AddWithValue("@Age", row.Cells["Age"].Value.ToString());
                insert.Parameters.AddWithValue("@Gender", row.Cells["Gender"].Value.ToString());
                insert.Parameters.AddWithValue("@FullAddress", row.Cells["FullAddress"].Value.ToString());
                insert.Parameters.AddWithValue("@AppointmentDate", row.Cells["AppointmentDate"].Value.ToString());
                insert.Parameters.AddWithValue("@Reason", row.Cells["Reason"].Value.ToString());
                insert.Parameters.AddWithValue("@ConsultationFee", row.Cells["ConsultationFee"].Value.ToString());
                insert.Parameters.AddWithValue("@Doctor", row.Cells["Doctor"].Value.ToString());
                insert.Parameters.AddWithValue("@Status", newStatus);

                insert.ExecuteNonQuery();


                OleDbCommand delete = new OleDbCommand(
                    "DELETE FROM Appointment WHERE ID=@id", conn);
                delete.Parameters.AddWithValue("@id", id);
                delete.ExecuteNonQuery();

                conn.Close();

                MessageBox.Show("✅ Moved to Report as " + newStatus);

                LoadAppointmentStatus();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message);
            }
            finally
            {
                conn.Close();
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {
            ProcessStatus("Completed");
        }

        private void btnCancel_Click_1(object sender, EventArgs e)
        {
            ProcessStatus("Cancelled");
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            if (originalTable.Rows.Count == 0) return;

            string value = textBox1.Text.Trim().Replace("'", "''");

            if (value == "")
            {
                dataGridStatus.DataSource = originalTable.Copy();
                return;
            }

            List<string> filterList = new List<string>();

            foreach (DataColumn col in originalTable.Columns)
            {
                string colName = col.ColumnName;

                // If column is STRING → direct LIKE
                if (col.DataType == typeof(string))
                {
                    filterList.Add($"[{colName}] LIKE '%{value}%'");
                }
                else
                {
                    // If NOT string (int, date, decimal) → convert to string before LIKE
                    filterList.Add($"Convert([{colName}], 'System.String') LIKE '%{value}%'");
                }
            }

            string finalFilter = string.Join(" OR ", filterList);

            DataView dv = originalTable.DefaultView;
            dv.RowFilter = finalFilter;

            dataGridStatus.DataSource = dv.ToTable();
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

        private void dataGridStatus_CellContentClick(object sender, DataGridViewCellEventArgs e)
        {

        }
    }
}

