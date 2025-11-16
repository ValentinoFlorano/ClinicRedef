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
using System.Drawing.Drawing2D;
using System.Globalization;

namespace CLINIC_Reservation
{
    public partial class Appointment : Form
    {
        OleDbConnection conn;
        DataTable dt;
        int selectedID = -1;

        string oldFirstName, oldMiddleName, oldLastName;
        string oldPhone, oldAge, oldGender;
        string oldHouse, oldStreet, oldBarangay, oldMunicipality, oldProvince;
        string oldReason, oldFee, oldDoctor, oldDate;

        DataTable originalTable = new DataTable();

        private void btnCancel_Click(object sender, EventArgs e)
        {
            if (isEditing)
            {
                MessageBox.Show("⚠️ You are currently in Update mode. Please complete the update first or cancel the update before processing appointment status.");
                return;
            }
            ProcessStatus("Cancelled");
        }

        private void btnComplete_Click(object sender, EventArgs e)
        {
            if (isEditing)
            {
                MessageBox.Show("⚠️ You are currently in Update mode. Please complete the update first or cancel the update before processing appointment status.");
                return;
            }
            ProcessStatus("Completed");
        }

        private void textBox1_TextChanged(object sender, EventArgs e)
        {
            if (originalTable.Rows.Count == 0) return;

            string value = textBox1.Text.Trim().Replace("'", "''");

            if (value == "")
            {
                dataGridView1.DataSource = originalTable.Copy();
                return;
            }

            List<string> filterList = new List<string>();

            foreach (DataColumn col in originalTable.Columns)
            {
                string colName = col.ColumnName;

                if (col.DataType == typeof(string))
                {
                    filterList.Add($"[{colName}] LIKE '%{value}%'");
                }
                else
                {
                    filterList.Add($"Convert([{colName}], 'System.String') LIKE '%{value}%'");
                }
            }

            string finalFilter = string.Join(" OR ", filterList);

            DataView dv = originalTable.DefaultView;
            dv.RowFilter = finalFilter;

            dataGridView1.DataSource = dv.ToTable();
        }

        bool isEditing = false;

        Dictionary<string, int> existingFullNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public Appointment()
        {
            InitializeComponent();
            conn = new OleDbConnection(@"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=Clinic.accdb;");
        }

        private void Appointment_Load(object sender, EventArgs e)
        {
            dataGridView1.ClearSelection();

            DisplayData();
            LoadDoctors();
            LoadExistingFullNames();

            cmbDoctor.DropDownStyle = ComboBoxStyle.DropDownList;

            dataGridView1.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dataGridView1.MultiSelect = false;

            dataGridView1.ClearSelection();

            dataGridView1.CellClick += dataGridView1_CellClick;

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

            MakeRounded(button1, 30);
            MakeRounded(button2, 30);
            MakeRounded(btnCancel, 30);
            MakeRounded(btnComplete, 30);

            SetupDatePicker();
            SetupValidationEvents();
        }

        private void LoadExistingFullNames()
        {
            try
            {
                conn.Open();
                OleDbCommand cmd = new OleDbCommand("SELECT ID, FullName FROM Appointment", conn);
                OleDbDataReader dr = cmd.ExecuteReader();

                existingFullNames.Clear();
                while (dr.Read())
                {
                    string fullName = dr["FullName"].ToString().Trim();
                    int id = Convert.ToInt32(dr["ID"]);
                    existingFullNames[fullName] = id;
                }
                conn.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading existing names: " + ex.Message);
                conn.Close();
            }
        }

        private void SetupDatePicker()
        {
            datePicker.Format = DateTimePickerFormat.Custom;
            datePicker.CustomFormat = "dddd, MMMM dd, yyyy";
            datePicker.MinDate = DateTime.Today;
        }

        private void SetupValidationEvents()
        {
            txtFirstName.KeyPress += TxtName_KeyPress;
            txtMiddleName.KeyPress += TxtName_KeyPress;
            txtLastName.KeyPress += TxtName_KeyPress;
            txtPhone.KeyPress += TxtPhone_KeyPress;
            txtHouseNo.KeyPress += TxtHouseNo_KeyPress;
            txtStreet.KeyPress += TxtAddressPart_KeyPress;
            txtBarangay.KeyPress += TxtAddressPart_KeyPress;
            txtMunicipality.KeyPress += TxtAddressPart_KeyPress;
            txtProvince.KeyPress += TxtAddressPart_KeyPress;
            txtAge.KeyPress += TxtAge_KeyPress;
            txtFee.KeyPress += TxtFee_KeyPress;
        }

        private void TxtName_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back || e.KeyChar == ' ')
                return;

            if (!char.IsLetter(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void TxtPhone_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back)
                return;

            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
                return;
            }

            string currentText = txtPhone.Text;
            string newText = currentText + e.KeyChar;

            if (newText.Length > 11)
            {
                e.Handled = true;
                return;
            }

            if (newText.Length >= 1 && newText[0] != '0')
            {
                e.Handled = true;
                return;
            }

            if (newText.Length >= 2 && newText[1] != '9')
            {
                e.Handled = true;
                return;
            }
        }

        private void TxtHouseNo_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back)
                return;

            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void TxtAddressPart_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back || e.KeyChar == ' ')
                return;

            if (!char.IsLetter(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void TxtAge_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back)
                return;

            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void cmbDoctor_SelectedIndexChanged(object sender, EventArgs e)
        {

        }

        private void TxtFee_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back)
                return;

            if (e.KeyChar == '.')
            {
                if (txtFee.Text.Contains("."))
                {
                    e.Handled = true;
                }
                return;
            }

            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void LoadDoctors()
        {
            try
            {
                conn.Open();
                OleDbCommand cmd = new OleDbCommand("SELECT FullName FROM Doctors WHERE DoctorStatus = 'Active' ", conn);
                OleDbDataReader dr = cmd.ExecuteReader();

                cmbDoctor.Items.Clear();
                while (dr.Read())
                {
                    cmbDoctor.Items.Add(dr["FullName"].ToString());
                }

                conn.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error loading doctors: " + ex.Message);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (isEditing)
            {
                MessageBox.Show("⚠️ You are currently in Update mode. Please complete the update first or cancel the update before adding a new appointment.");
                return;
            }

            if (!ValidateInputs())
                return;

            if (string.IsNullOrWhiteSpace(txtFirstName.Text) ||
                string.IsNullOrWhiteSpace(txtLastName.Text) ||
                string.IsNullOrWhiteSpace(txtPhone.Text) ||
                string.IsNullOrWhiteSpace(txtAge.Text) ||
                (!rbtnMale.Checked && !rbtnFemale.Checked) ||
                string.IsNullOrWhiteSpace(txtHouseNo.Text) ||
                string.IsNullOrWhiteSpace(txtStreet.Text) ||
                string.IsNullOrWhiteSpace(txtBarangay.Text) ||
                string.IsNullOrWhiteSpace(txtMunicipality.Text) ||
                string.IsNullOrWhiteSpace(txtProvince.Text) ||
                string.IsNullOrWhiteSpace(txtReason.Text) ||
                string.IsNullOrWhiteSpace(txtFee.Text) ||
                string.IsNullOrWhiteSpace(cmbDoctor.Text))
            {
                MessageBox.Show("⚠️ Please fill out all required fields");
                return;
            }

            if (!int.TryParse(txtAge.Text, out int age))
            {
                MessageBox.Show("❌ Age must be a valid number.");
                return;
            }

            if (!decimal.TryParse(txtFee.Text, out decimal fee))
            {
                MessageBox.Show("❌ Reservation Fee must be numeric.");
                return;
            }

            DialogResult confirm = MessageBox.Show("Add this appointment?", "Confirm",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm == DialogResult.No) return;

            string gender = rbtnMale.Checked ? "Male" : "Female";
            string fullName = string.IsNullOrWhiteSpace(txtMiddleName.Text)
                ? $"{txtFirstName.Text.Trim()} {txtLastName.Text.Trim()}"
                : $"{txtFirstName.Text.Trim()} {txtMiddleName.Text.Trim()} {txtLastName.Text.Trim()}";
            string fullAddress = $"{txtHouseNo.Text.Trim()} {txtStreet.Text.Trim()}, {txtBarangay.Text.Trim()}, {txtMunicipality.Text.Trim()}, {txtProvince.Text.Trim()}";
            string formattedDate = datePicker.Value.ToString("dddd, MMMM dd, yyyy");

            try
            {
                conn.Open();

                string query =
                    "INSERT INTO Appointment (FullName, PhoneNumber, Age, Gender, FullAddress, AppointmentDate, Reason, ReservationFee, Doctor, Status) " +
                    "VALUES (?, ?, ?, ?, ?, ?, ?, ?, ?, ?)";

                OleDbCommand cmd = new OleDbCommand(query, conn);
                cmd.Parameters.AddWithValue("@FullName", fullName);
                cmd.Parameters.AddWithValue("@PhoneNumber", txtPhone.Text.Trim());
                cmd.Parameters.AddWithValue("@Age", age);
                cmd.Parameters.AddWithValue("@Gender", gender);
                cmd.Parameters.AddWithValue("@FullAddress", fullAddress);
                cmd.Parameters.AddWithValue("@AppointmentDate", formattedDate);
                cmd.Parameters.AddWithValue("@Reason", txtReason.Text);
                cmd.Parameters.AddWithValue("@ReservationFee", fee);
                cmd.Parameters.AddWithValue("@Doctor", cmbDoctor.Text);
                cmd.Parameters.AddWithValue("@Status", "Pending");

                cmd.ExecuteNonQuery();
                conn.Close();

                MessageBox.Show("✅ Appointment Added Successfully!");
                DisplayData();
                ClearData();
                LoadExistingFullNames();
            }
            catch (Exception ex)
            {
                conn.Close();
                MessageBox.Show("Error: " + ex.Message);
            }
        }

        private bool ValidateInputs()
        {
            string fullName = string.IsNullOrWhiteSpace(txtMiddleName.Text)
                ? $"{txtFirstName.Text.Trim()} {txtLastName.Text.Trim()}"
                : $"{txtFirstName.Text.Trim()} {txtMiddleName.Text.Trim()} {txtLastName.Text.Trim()}";

            if (existingFullNames.ContainsKey(fullName))
            {
                if (!isEditing)
                {
                    MessageBox.Show("❌ This full name already exists.");
                    return false;
                }
                else
                {
                    int existingID = existingFullNames[fullName];
                    if (existingID != selectedID)
                    {
                        MessageBox.Show("❌ This full name already exists in another record");
                        return false;
                    }
                }
            }

            string phone = txtPhone.Text.Trim();
            if (phone.Length != 11 || !phone.StartsWith("09") || !phone.All(char.IsDigit))
            {
                MessageBox.Show("❌ Phone number must start with '09' and be exactly 11 digits.");
                return false;
            }

            if (ContainsNumbers(txtStreet.Text) || ContainsNumbers(txtBarangay.Text) ||
                ContainsNumbers(txtMunicipality.Text) || ContainsNumbers(txtProvince.Text))
            {
                MessageBox.Show("❌ Street, Barangay, Municipality, and Province should not contain numbers.");
                return false;
            }

            if (ContainsNumbers(txtFirstName.Text) || ContainsNumbers(txtLastName.Text) ||
                (!string.IsNullOrWhiteSpace(txtMiddleName.Text) && ContainsNumbers(txtMiddleName.Text)))
            {
                MessageBox.Show("❌ Names should not contain numbers.");
                return false;
            }

            return true;
        }

        private bool ContainsNumbers(string text)
        {
            return text.Any(char.IsDigit);
        }

        private void DisplayData()
        {
            conn.Open();
            OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM Appointment", conn);
            dt = new DataTable();
            da.Fill(dt);
            dataGridView1.DataSource = dt;
            conn.Close();

            originalTable = dt.Copy();

            dataGridView1.Columns["ID"].Visible = false;
            dataGridView1.ClearSelection();
            dataGridView1.ClearSelection();
        }

        private void ClearData()
        {
            txtFirstName.Clear();
            txtMiddleName.Clear();
            txtLastName.Clear();
            txtPhone.Clear();
            txtAge.Clear();
            txtHouseNo.Clear();
            txtStreet.Clear();
            txtBarangay.Clear();
            txtMunicipality.Clear();
            txtProvince.Clear();
            txtReason.Clear();
            txtFee.Clear();

            cmbDoctor.SelectedIndex = -1;

            rbtnMale.Checked = false;
            rbtnFemale.Checked = false;

            datePicker.Value = DateTime.Today;

            isEditing = false;
            selectedID = -1;

            button2.Text = "UPDATE";
            button2.Font = new Font("Arial", 15.75f, FontStyle.Bold);
        }

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dataGridView1.Rows[e.RowIndex];
            selectedID = Convert.ToInt32(row.Cells["ID"].Value);
        }

        private void button2_Click(object sender, EventArgs e)
        {
            if (!isEditing)
            {
                if (selectedID == -1)
                {
                    MessageBox.Show("Please select a record to update.");
                    return;
                }

                DialogResult ask = MessageBox.Show(
                    "Do you want to edit this appointment?",
                    "Edit Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (ask == DialogResult.No)
                {
                    return;
                }

                DataGridViewRow row = dataGridView1.Rows
                    .Cast<DataGridViewRow>()
                    .First(r => Convert.ToInt32(r.Cells["ID"].Value) == selectedID);

                string[] names = row.Cells["FullName"].Value.ToString().Split(' ');
                txtFirstName.Text = names.Length > 0 ? names[0] : "";

                if (names.Length == 2)
                {
                    txtMiddleName.Text = "";
                    txtLastName.Text = names.Length > 1 ? names[1] : "";
                }
                else if (names.Length >= 3)
                {
                    txtMiddleName.Text = names.Length > 1 ? names[1] : "";
                    txtLastName.Text = names.Length > 2 ? names[2] : "";
                }
                else
                {
                    txtMiddleName.Text = "";
                    txtLastName.Text = "";
                }

                oldFirstName = txtFirstName.Text;
                oldMiddleName = txtMiddleName.Text;
                oldLastName = txtLastName.Text;

                txtPhone.Text = row.Cells["PhoneNumber"].Value.ToString();
                oldPhone = txtPhone.Text;

                txtAge.Text = row.Cells["Age"].Value.ToString();
                oldAge = txtAge.Text;

                string gender = row.Cells["Gender"].Value.ToString();
                rbtnMale.Checked = (gender == "Male");
                rbtnFemale.Checked = (gender == "Female");
                oldGender = gender;

                string fullAddress = row.Cells["FullAddress"].Value.ToString();
                string[] add = fullAddress.Split(',');
                if (add.Length >= 4)
                {
                    string[] first = add[0].Trim().Split(' ');
                    txtHouseNo.Text = first[0];
                    txtStreet.Text = string.Join(" ", first.Skip(1));

                    txtBarangay.Text = add[1].Trim();
                    txtMunicipality.Text = add[2].Trim();
                    txtProvince.Text = add[3].Trim();

                    oldHouse = txtHouseNo.Text;
                    oldStreet = txtStreet.Text;
                    oldBarangay = txtBarangay.Text;
                    oldMunicipality = txtMunicipality.Text;
                    oldProvince = txtProvince.Text;
                }

                txtReason.Text = row.Cells["Reason"].Value.ToString();
                oldReason = txtReason.Text;

                txtFee.Text = row.Cells["ReservationFee"].Value.ToString();
                oldFee = txtFee.Text;

                cmbDoctor.Text = row.Cells["Doctor"].Value.ToString();
                oldDoctor = cmbDoctor.Text;

                string dateString = row.Cells["AppointmentDate"].Value.ToString();
                if (DateTime.TryParse(dateString, out DateTime appointmentDate))
                {
                    datePicker.Value = appointmentDate;
                }
                oldDate = datePicker.Value.ToString("dddd, MMMM dd, yyyy");

                isEditing = true;

                button2.Text = "SAVE";
                button2.Font = new Font("Arial", 14.75f, FontStyle.Bold);

                MessageBox.Show("You may now edit the fields.\nPress SAVE to save or make changes to cancel.");

                return;
            }

            if (!ValidateInputs())
                return;

            DialogResult saveAsk = MessageBox.Show(
                "Are you sure you want to save the changes?",
                "Save Confirmation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (saveAsk == DialogResult.No)
            {
                ClearData();
                MessageBox.Show("Update cancelled. All fields have been cleared.");
                return;
            }

            try
            {
                conn.Open();

                string fullName = string.IsNullOrWhiteSpace(txtMiddleName.Text)
                    ? $"{txtFirstName.Text.Trim()} {txtLastName.Text.Trim()}"
                    : $"{txtFirstName.Text.Trim()} {txtMiddleName.Text.Trim()} {txtLastName.Text.Trim()}";
                string fullAddress = $"{txtHouseNo.Text.Trim()} {txtStreet.Text.Trim()}, {txtBarangay.Text.Trim()}, {txtMunicipality.Text.Trim()}, {txtProvince.Text.Trim()}";
                string gender = rbtnMale.Checked ? "Male" : "Female";
                string formattedDate = datePicker.Value.ToString("dddd, MMMM dd, yyyy");

                string query = @"UPDATE Appointment SET 
            FullName=?, PhoneNumber=?, Age=?, Gender=?,
            FullAddress=?, AppointmentDate=?, Reason=?,
            ReservationFee=?, Doctor=? 
            WHERE ID=?";

                OleDbCommand cmd = new OleDbCommand(query, conn);

                cmd.Parameters.AddWithValue("@FullName", fullName);
                cmd.Parameters.AddWithValue("@PhoneNumber", txtPhone.Text.Trim());
                cmd.Parameters.AddWithValue("@Age", txtAge.Text);
                cmd.Parameters.AddWithValue("@Gender", gender);
                cmd.Parameters.AddWithValue("@FullAddress", fullAddress);
                cmd.Parameters.AddWithValue("@AppointmentDate", formattedDate);
                cmd.Parameters.AddWithValue("@Reason", txtReason.Text);
                cmd.Parameters.AddWithValue("@ReservationFee", txtFee.Text);
                cmd.Parameters.AddWithValue("@Doctor", cmbDoctor.Text);
                cmd.Parameters.AddWithValue("@ID", selectedID);

                cmd.ExecuteNonQuery();
                conn.Close();

                MessageBox.Show("Appointment updated successfully!");

                DisplayData();
                ClearData();
                LoadExistingFullNames();

                isEditing = false;
                selectedID = -1;
            }
            catch (Exception ex)
            {
                conn.Close();
                MessageBox.Show("Error updating: " + ex.Message);
            }
        }

        private void ProcessStatus(string newStatus)
        {
            if (dataGridView1.SelectedRows.Count == 0)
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

            DataGridViewRow row = dataGridView1.SelectedRows[0];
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
                    "INSERT INTO Status (FullName, PhoneNumber, Age, Gender, FullAddress, AppointmentDate, Reason, ReservationFee, Doctor, Status) " +
                    "VALUES (@FullName, @PhoneNumber, @Age, @Gender, @FullAddress, @AppointmentDate, @Reason, @ReservationFee, @Doctor, @Status)", conn);

                insert.Parameters.AddWithValue("@FullName", row.Cells["FullName"].Value.ToString());
                insert.Parameters.AddWithValue("@PhoneNumber", row.Cells["PhoneNumber"].Value.ToString());
                insert.Parameters.AddWithValue("@Age", row.Cells["Age"].Value.ToString());
                insert.Parameters.AddWithValue("@Gender", row.Cells["Gender"].Value.ToString());
                insert.Parameters.AddWithValue("@FullAddress", row.Cells["FullAddress"].Value.ToString());
                insert.Parameters.AddWithValue("@AppointmentDate", row.Cells["AppointmentDate"].Value.ToString());
                insert.Parameters.AddWithValue("@Reason", row.Cells["Reason"].Value.ToString());
                insert.Parameters.AddWithValue("@ReservationFee", row.Cells["ReservationFee"].Value.ToString());
                insert.Parameters.AddWithValue("@Doctor", row.Cells["Doctor"].Value.ToString());
                insert.Parameters.AddWithValue("@Status", newStatus);

                insert.ExecuteNonQuery();

                OleDbCommand delete = new OleDbCommand(
                    "DELETE FROM Appointment WHERE ID=@id", conn);
                delete.Parameters.AddWithValue("@id", id);
                delete.ExecuteNonQuery();

                conn.Close();

                MessageBox.Show("✅ Moved to Report as " + newStatus);

                DisplayData();
                LoadExistingFullNames();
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