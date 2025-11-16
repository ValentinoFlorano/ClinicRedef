using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;
using System.Data.OleDb;
using System.Drawing.Drawing2D;
using System.Drawing;
using System.Collections.Generic;

namespace CLINIC_Reservation
{
    public partial class Form3 : Form
    {
        OleDbConnection con;

        string oldFirst, oldMiddle, oldLast, oldAge, oldPhone, oldEmail, oldGender;
        string oldHouse, oldStreet, oldBrgy, oldMunicipality, oldProvince;

        int selectedID = -1;
        bool isLoadMode = true;

        Dictionary<string, int> existingFullNames = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> existingPhones = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        Dictionary<string, int> existingEmails = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        DataTable originalTable = new DataTable();

        public Form3()
        {
            InitializeComponent();

            con = new OleDbConnection(
                @"Provider=Microsoft.ACE.OLEDB.12.0;Data Source=Clinic.accdb;");

            LoadData();
            dataGridView1.ClearSelection();
            txtSearch.TextChanged += txtSearch_TextChanged;

            // Add validation events
            SetupValidationEvents();
            LoadExistingData();
        }

        private void SetupValidationEvents()
        {
            // Name validation - letters and spaces only
            txtFirst.KeyPress += TxtName_KeyPress;
            txtMiddle.KeyPress += TxtName_KeyPress;
            txtLast.KeyPress += TxtName_KeyPress;

            // Phone validation - numbers only, must start with 09
            txtPhone.KeyPress += TxtPhone_KeyPress;

            // Age validation - numbers only
            txtAge.KeyPress += TxtAge_KeyPress;

            // Address validation - FIXED: house number numbers only, others letters only
            txtHouse.KeyPress += TxtHouseNo_KeyPress;           // Numbers only for house no
            txtStreet.KeyPress += TxtStreet_KeyPress;           // Letters and spaces only for street
            txtBrgy.KeyPress += TxtBrgy_KeyPress;               // Letters and spaces only for barangay
            txtMunicipality.KeyPress += TxtMunicipality_KeyPress; // Letters and spaces only for municipality
            txtProvince.KeyPress += TxtProvince_KeyPress;       // Letters and spaces only for province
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

        private void TxtAge_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back)
                return;

            if (!char.IsDigit(e.KeyChar))
            {
                e.Handled = true;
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

        // FIXED: Street - letters and spaces only
        private void TxtStreet_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back || e.KeyChar == ' ')
                return;

            if (!char.IsLetter(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // FIXED: Barangay - letters and spaces only
        private void TxtBrgy_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back || e.KeyChar == ' ')
                return;

            if (!char.IsLetter(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // FIXED: Municipality - letters and spaces only
        private void TxtMunicipality_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back || e.KeyChar == ' ')
                return;

            if (!char.IsLetter(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        // FIXED: Province - letters and spaces only
        private void TxtProvince_KeyPress(object sender, KeyPressEventArgs e)
        {
            if (e.KeyChar == (char)Keys.Back || e.KeyChar == ' ')
                return;

            if (!char.IsLetter(e.KeyChar))
            {
                e.Handled = true;
            }
        }

        private void LoadExistingData()
        {
            try
            {
                con.Open();
                OleDbCommand cmd = new OleDbCommand("SELECT ID, FullName, Phone, Email FROM Doctors", con);
                OleDbDataReader dr = cmd.ExecuteReader();

                existingFullNames.Clear();
                existingPhones.Clear();
                existingEmails.Clear();

                while (dr.Read())
                {
                    int id = Convert.ToInt32(dr["ID"]);
                    string fullName = dr["FullName"].ToString().Trim();
                    string phone = dr["Phone"].ToString().Trim();
                    string email = dr["Email"].ToString().Trim();

                    if (!string.IsNullOrEmpty(fullName))
                        existingFullNames[fullName] = id;
                    if (!string.IsNullOrEmpty(phone))
                        existingPhones[phone] = id;
                    if (!string.IsNullOrEmpty(email))
                        existingEmails[email] = id;
                }
                con.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ Error loading existing data: " + ex.Message);
                con.Close();
            }
        }

        private void Form3_Load(object sender, EventArgs e)
        {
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

            MakeRounded(btnInsert, 30);
            MakeRounded(btnUpdate, 30);
            MakeRounded(btnActive, 30);
            MakeRounded(btnInactive, 30);
        }

        private void txtSearch_TextChanged(object sender, EventArgs e)
        {
            if (originalTable.Rows.Count == 0) return;

            string value = txtSearch.Text.Trim().Replace("'", "''");

            if (string.IsNullOrWhiteSpace(value))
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

        private void LoadData()
        {
            try
            {
                con.Open();
                OleDbDataAdapter da = new OleDbDataAdapter("SELECT * FROM Doctors", con);
                DataTable dt = new DataTable();
                da.Fill(dt);
                dataGridView1.DataSource = dt;

                dataGridView1.Columns["ID"].Visible = false;

                con.Close();
                dataGridView1.ClearSelection();

                originalTable = dt.Copy();
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ " + ex.Message);
                con.Close();
            }
        }

        private void btnInsert_Click_1(object sender, EventArgs e)
        {
            if (!isLoadMode && selectedID != -1)
            {
                MessageBox.Show("⚠️ You are currently in Update mode. Please complete the update first or cancel the update before adding a new doctor.",
                    "Update in Progress",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (!ValidateInputs())
                return;

            // Check for duplicates
            string fullname = $"{txtFirst.Text} {txtMiddle.Text} {txtLast.Text}".Trim();
            if (existingFullNames.ContainsKey(fullname))
            {
                MessageBox.Show("❌ This full name already exists.",
                    "Duplicate Name",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (existingPhones.ContainsKey(txtPhone.Text))
            {
                MessageBox.Show("❌ This phone number already exists.",
                    "Duplicate Phone",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            if (existingEmails.ContainsKey(txtEmail.Text))
            {
                MessageBox.Show("❌ This email already exists.",
                    "Duplicate Email",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirm = MessageBox.Show(
                "Add this doctor?",
                "Confirm Insert",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.No) return;

            string fulladdress = $"{txtHouse.Text} {txtStreet.Text}, {txtBrgy.Text}, {txtMunicipality.Text}, {txtProvince.Text}";

            try
            {
                con.Open();
                OleDbCommand cmd = new OleDbCommand(
                    "INSERT INTO Doctors (FullName, Age, Gender, Phone, Email, FullAddress, DoctorStatus) " +
                    "VALUES (@FullName, @Age, @Gender, @Phone, @Email, @FullAddress, @DoctorStatus)", con);

                cmd.Parameters.AddWithValue("@FullName", fullname);
                cmd.Parameters.AddWithValue("@Age", txtAge.Text);
                cmd.Parameters.AddWithValue("@Gender", rbMale.Checked ? "Male" : "Female");
                cmd.Parameters.AddWithValue("@Phone", txtPhone.Text);
                cmd.Parameters.AddWithValue("@Email", txtEmail.Text);
                cmd.Parameters.AddWithValue("@FullAddress", fulladdress);
                cmd.Parameters.AddWithValue("@DoctorStatus", "Active"); // Auto Active

                cmd.ExecuteNonQuery();
                con.Close();

                MessageBox.Show("✅ Doctor Added Successfully!",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadData();
                ClearFields();
                LoadExistingData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ Error: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                con.Close();
            }
        }

        private void btnUpdate_Click_1(object sender, EventArgs e)
        {
            if (isLoadMode)
            {
                // SELECT MODE - Load record for editing
                if (dataGridView1.SelectedRows.Count == 0)
                {
                    MessageBox.Show("⚠️ Please select a doctor record to update.",
                        "No Selection",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning);
                    return;
                }

                DataGridViewRow row = dataGridView1.SelectedRows[0];
                selectedID = Convert.ToInt32(row.Cells["ID"].Value);

                DialogResult ask = MessageBox.Show(
                    "Do you want to edit this doctor?",
                    "Edit Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (ask == DialogResult.No)
                    return;

                // FULLNAME
                string[] nameParts = row.Cells["FullName"].Value.ToString().Trim().Split(' ');

                txtFirst.Text = nameParts.Length > 0 ? nameParts[0] : "";
                txtMiddle.Text = nameParts.Length > 2 ? nameParts[1] : "";
                txtLast.Text = nameParts.Length > 1 ? nameParts[nameParts.Length - 1] : "";

                // ADDRESS
                LoadAddressToFields(row.Cells["FullAddress"].Value.ToString());

                txtAge.Text = row.Cells["Age"].Value.ToString();
                txtPhone.Text = row.Cells["Phone"].Value.ToString();
                txtEmail.Text = row.Cells["Email"].Value.ToString();

                rbMale.Checked = row.Cells["Gender"].Value.ToString() == "Male";
                rbFemale.Checked = row.Cells["Gender"].Value.ToString() == "Female";

                SaveOldValues();
                isLoadMode = false;

                btnUpdate.Text = "SAVE";
                btnUpdate.Font = new Font("Arial", 14.75f, FontStyle.Bold);

                MessageBox.Show("You may now edit the fields.\nPress SAVE to save or make changes to cancel.",
                    "Edit Mode",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }
            else
            {
                // SAVE MODE - Save changes
                if (!ValidateInputs())
                    return;

                // Check for duplicates (excluding current record)
                string fullname = $"{txtFirst.Text} {txtMiddle.Text} {txtLast.Text}".Trim();
                if (existingFullNames.ContainsKey(fullname))
                {
                    int existingID = existingFullNames[fullname];
                    if (existingID != selectedID)
                    {
                        MessageBox.Show("❌ This full name already exists in another record.",
                            "Duplicate Name",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                }

                if (existingPhones.ContainsKey(txtPhone.Text))
                {
                    int existingID = existingPhones[txtPhone.Text];
                    if (existingID != selectedID)
                    {
                        MessageBox.Show("❌ This phone number already exists in another record.",
                            "Duplicate Phone",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                }

                if (existingEmails.ContainsKey(txtEmail.Text))
                {
                    int existingID = existingEmails[txtEmail.Text];
                    if (existingID != selectedID)
                    {
                        MessageBox.Show("❌ This email already exists in another record.",
                            "Duplicate Email",
                            MessageBoxButtons.OK,
                            MessageBoxIcon.Warning);
                        return;
                    }
                }

                DialogResult saveAsk = MessageBox.Show(
                    "Are you sure you want to save the changes?",
                    "Save Confirmation",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (saveAsk == DialogResult.No)
                {
                    RollbackValues();
                    isLoadMode = true;
                    btnUpdate.Text = "UPDATE";
                    btnUpdate.Font = new Font("Arial", 15.75f, FontStyle.Bold);

                    MessageBox.Show("Update cancelled. All changes have been reverted.",
                        "Update Cancelled",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                    return;
                }

                string fulladdr = $"{txtHouse.Text} {txtStreet.Text}, {txtBrgy.Text}, {txtMunicipality.Text}, {txtProvince.Text}";

                try
                {
                    con.Open();
                    OleDbCommand cmd = new OleDbCommand(
                        "UPDATE Doctors SET FullName=@FullName, Age=@Age, Gender=@Gender, " +
                        "Phone=@Phone, Email=@Email, FullAddress=@FullAddress WHERE ID=@ID", con);

                    cmd.Parameters.AddWithValue("@FullName", fullname);
                    cmd.Parameters.AddWithValue("@Age", txtAge.Text);
                    cmd.Parameters.AddWithValue("@Gender", rbMale.Checked ? "Male" : "Female");
                    cmd.Parameters.AddWithValue("@Phone", txtPhone.Text);
                    cmd.Parameters.AddWithValue("@Email", txtEmail.Text);
                    cmd.Parameters.AddWithValue("@FullAddress", fulladdr);
                    cmd.Parameters.AddWithValue("@ID", selectedID);

                    cmd.ExecuteNonQuery();
                    con.Close();

                    MessageBox.Show("✅ Doctor updated successfully!",
                        "Success",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);

                    LoadData();
                    ClearFields();
                    LoadExistingData();

                    isLoadMode = true;
                    btnUpdate.Text = "UPDATE";
                    btnUpdate.Font = new Font("Arial", 15.75f, FontStyle.Bold);
                }
                catch (Exception ex)
                {
                    MessageBox.Show("❌ Error updating: " + ex.Message,
                        "Error",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Error);
                    con.Close();
                }
            }
        }

        private bool ValidateInputs()
        {
            // Check required fields
            if (string.IsNullOrWhiteSpace(txtFirst.Text) ||
                string.IsNullOrWhiteSpace(txtLast.Text) ||
                string.IsNullOrWhiteSpace(txtAge.Text) ||
                string.IsNullOrWhiteSpace(txtPhone.Text) ||
                string.IsNullOrWhiteSpace(txtEmail.Text) ||
                string.IsNullOrWhiteSpace(txtHouse.Text) ||
                string.IsNullOrWhiteSpace(txtStreet.Text) ||
                string.IsNullOrWhiteSpace(txtBrgy.Text) ||
                string.IsNullOrWhiteSpace(txtMunicipality.Text) ||
                string.IsNullOrWhiteSpace(txtProvince.Text) ||
                (!rbMale.Checked && !rbFemale.Checked))
            {
                MessageBox.Show("⚠️ Please fill out all required fields",
                    "Incomplete Information",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            // Age validation (25-100 for doctors)
            if (!int.TryParse(txtAge.Text, out int age) || age < 25 || age > 100)
            {
                MessageBox.Show("❌ Age must be between 25 and 100 for doctors.",
                    "Invalid Age",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            // Phone validation
            if (!System.Text.RegularExpressions.Regex.IsMatch(txtPhone.Text, @"^09\d{9}$"))
            {
                MessageBox.Show("❌ Phone number must start with '09' and be exactly 11 digits.",
                    "Invalid Phone",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            // Email validation
            if (!txtEmail.Text.EndsWith("@gmail.com"))
            {
                MessageBox.Show("❌ Email must be a valid Gmail address (ending with @gmail.com).",
                    "Invalid Email",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void SaveOldValues()
        {
            oldFirst = txtFirst.Text;
            oldMiddle = txtMiddle.Text;
            oldLast = txtLast.Text;

            oldAge = txtAge.Text;
            oldPhone = txtPhone.Text;
            oldEmail = txtEmail.Text;

            oldHouse = txtHouse.Text;
            oldStreet = txtStreet.Text;
            oldBrgy = txtBrgy.Text;
            oldMunicipality = txtMunicipality.Text;
            oldProvince = txtProvince.Text;

            oldGender = rbMale.Checked ? "Male" : "Female";
        }

        private void RollbackValues()
        {
            txtFirst.Text = oldFirst;
            txtMiddle.Text = oldMiddle;
            txtLast.Text = oldLast;

            txtAge.Text = oldAge;
            txtPhone.Text = oldPhone;
            txtEmail.Text = oldEmail;

            txtHouse.Text = oldHouse;
            txtStreet.Text = oldStreet;
            txtBrgy.Text = oldBrgy;
            txtMunicipality.Text = oldMunicipality;
            txtProvince.Text = oldProvince;

            rbMale.Checked = oldGender == "Male";
            rbFemale.Checked = oldGender == "Female";
        }

        private void LoadAddressToFields(string address)
        {
            try
            {
                string[] parts = address.Split(',');
                string[] houseStreet = parts[0].Trim().Split(' ');

                txtHouse.Text = houseStreet[0];
                txtStreet.Text = string.Join(" ", houseStreet.Skip(1));

                txtBrgy.Text = parts.Length > 1 ? parts[1].Trim() : "";
                txtMunicipality.Text = parts.Length > 2 ? parts[2].Trim() : "";
                txtProvince.Text = parts.Length > 3 ? parts[3].Trim() : "";
            }
            catch
            {
                txtHouse.Text = txtStreet.Text = txtBrgy.Text = txtMunicipality.Text = txtProvince.Text = "";
            }
        }

        private void ClearFields()
        {
            txtFirst.Clear();
            txtMiddle.Clear();
            txtLast.Clear();
            txtAge.Clear();
            txtPhone.Clear();
            txtEmail.Clear();
            txtHouse.Clear();
            txtStreet.Clear();
            txtBrgy.Clear();
            txtMunicipality.Clear();
            txtProvince.Clear();
            txtSearch.Clear();

            rbMale.Checked = false;
            rbFemale.Checked = false;

            selectedID = -1;
            isLoadMode = true;

            btnUpdate.Text = "UPDATE";
            btnUpdate.Font = new Font("Arial", 15.75f, FontStyle.Bold);

            dataGridView1.ClearSelection();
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

        private void dataGridView1_CellClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            DataGridViewRow row = dataGridView1.Rows[e.RowIndex];
            selectedID = Convert.ToInt32(row.Cells["ID"].Value);
        }

        private void btnActive_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ Please select a doctor to activate.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dataGridView1.SelectedRows[0];
            int doctorID = Convert.ToInt32(row.Cells["ID"].Value);
            string doctorName = row.Cells["FullName"].Value.ToString();

            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to activate Dr. {doctorName}?",
                "Confirm Activation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.No) return;

            try
            {
                con.Open();
                OleDbCommand cmd = new OleDbCommand(
                    "UPDATE Doctors SET DoctorStatus = 'Active' WHERE ID = @ID", con);
                cmd.Parameters.AddWithValue("@ID", doctorID);
                cmd.ExecuteNonQuery();
                con.Close();

                MessageBox.Show("✅ Doctor activated successfully!",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ Error: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                con.Close();
            }
        }

        private void btnInactive_Click(object sender, EventArgs e)
        {
            if (dataGridView1.SelectedRows.Count == 0)
            {
                MessageBox.Show("⚠️ Please select a doctor to deactivate.",
                    "No Selection",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            DataGridViewRow row = dataGridView1.SelectedRows[0];
            int doctorID = Convert.ToInt32(row.Cells["ID"].Value);
            string doctorName = row.Cells["FullName"].Value.ToString();

            DialogResult confirm = MessageBox.Show(
                $"Are you sure you want to deactivate Dr. {doctorName}?",
                "Confirm Deactivation",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (confirm == DialogResult.No) return;

            try
            {
                con.Open();
                OleDbCommand cmd = new OleDbCommand(
                    "UPDATE Doctors SET DoctorStatus = 'Inactive' WHERE ID = @ID", con);
                cmd.Parameters.AddWithValue("@ID", doctorID);
                cmd.ExecuteNonQuery();
                con.Close();

                MessageBox.Show("✅ Doctor deactivated successfully!",
                    "Success",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);

                LoadData();
            }
            catch (Exception ex)
            {
                MessageBox.Show("❌ Error: " + ex.Message,
                    "Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                con.Close();
            }
        }
    }
}