using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.OleDb;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using static System.Windows.Forms.VisualStyles.VisualStyleElement;
using static System.Windows.Forms.VisualStyles.VisualStyleElement.ListView;
using System.Text.RegularExpressions;

namespace CLINIC_Reservation
{
    public partial class SignUp : Form
    {
        public SignUp()
        {
            InitializeComponent();
        }

        private OleDbConnection con = new OleDbConnection("Provider=Microsoft.ACE.OLEDB.12.0;Data Source=Clinic.accdb");
        private OleDbCommand cmd = new OleDbCommand();

        private void radioButton2_CheckedChanged(object sender, EventArgs e)
        {

        }

        private void SignUp_Load(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = true;
            txtConfirmPass.UseSystemPasswordChar = true;
            MakeRounded(button1, 30);

            // Add KeyPress events for real-time validation
            SetupValidationEvents();
        }

        private void SetupValidationEvents()
        {
            // Name validation - letters and spaces only
            txtFirstName.KeyPress += TxtName_KeyPress;
            txtLastName.KeyPress += TxtName_KeyPress;

            // Phone validation - numbers only, must start with 09
            txtPhone.KeyPress += TxtPhone_KeyPress;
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

        private void button1_Click(object sender, EventArgs e)
        {
            if (!chkAgree.Checked)
            {
                MessageBox.Show("Please agree to the terms before continuing.",
                    "Agreement Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string gender = "";
            if (rdoMale.Checked)
                gender = "Male";
            else if (rdoFemale.Checked)
                gender = "Female";

            string firstName = txtFirstName.Text.Trim();
            string lastName = txtLastName.Text.Trim();
            string phone = txtPhone.Text.Trim();
            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;
            string confirmPassword = txtConfirmPass.Text;

            if (string.IsNullOrWhiteSpace(firstName) ||
                string.IsNullOrWhiteSpace(lastName) ||
                string.IsNullOrWhiteSpace(phone) ||
                string.IsNullOrWhiteSpace(email) ||
                string.IsNullOrWhiteSpace(password) ||
                string.IsNullOrWhiteSpace(confirmPassword) ||
                string.IsNullOrWhiteSpace(gender))
            {
                MessageBox.Show("Please fill in all fields.",
                    "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            // Name validation - at least 3 letters
            if (firstName.Length < 3 || !firstName.All(c => char.IsLetter(c) || c == ' '))
            {
                MessageBox.Show("First Name must contain only letters and at least 3 characters.",
                    "Invalid Name", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (lastName.Length < 3 || !lastName.All(c => char.IsLetter(c) || c == ' '))
            {
                MessageBox.Show("Last Name must contain only letters and at least 3 characters.",
                    "Invalid Name", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Phone validation - must be exactly 11 digits and start with 09
            if (phone.Length != 11 || !phone.StartsWith("09") || !phone.All(char.IsDigit))
            {
                MessageBox.Show("Phone number must start with '09' and be exactly 11 digits.",
                    "Invalid Phone Number", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string emailPattern = @"^[A-Za-z][A-Za-z0-9\.]{2,}@gmail\.com$";
            if (!Regex.IsMatch(email, emailPattern))
            {
                MessageBox.Show("Email must start with a letter and end with @gmail.com.\nExample: john123@gmail.com",
                    "Invalid Email", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (password != confirmPassword)
            {
                MessageBox.Show("Passwords do not match. Please re-enter.",
                    "Registration Failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                txtPassword.Clear();
                txtConfirmPass.Clear();
                txtPassword.Focus();
                return;
            }

            string passwordPattern = @"^(?=.*[A-Z])(?=.*\d).{8,}$";
            if (!Regex.IsMatch(password, passwordPattern))
            {
                MessageBox.Show("Password must be at least 8 characters, include an uppercase letter and a number.",
                    "Weak Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            DialogResult confirmSave = MessageBox.Show("Are you sure you want to create this account?",
                "Confirm Registration", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirmSave == DialogResult.No)
                return;

            try
            {
                con.Open();

                string fullNameQuery = @"SELECT COUNT(*) FROM SignUp 
                                 WHERE [First Name] = ? AND [Last Name] = ?";
                OleDbCommand cmdName = new OleDbCommand(fullNameQuery, con);
                cmdName.Parameters.AddWithValue("?", firstName);
                cmdName.Parameters.AddWithValue("?", lastName);

                if ((int)cmdName.ExecuteScalar() > 0)
                {
                    MessageBox.Show("This Name already exists.\n" +
                        "First Name AND Last Name cannot both be the same.",
                        "Duplicate Name", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string checkEmailQuery = "SELECT COUNT(*) FROM SignUp WHERE Email = ?";
                OleDbCommand cmdEmail = new OleDbCommand(checkEmailQuery, con);
                cmdEmail.Parameters.AddWithValue("?", email);

                if ((int)cmdEmail.ExecuteScalar() > 0)
                {
                    MessageBox.Show("Email already exists. Please use another.",
                        "Duplicate Email", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                string checkPhoneQuery = "SELECT COUNT(*) FROM SignUp WHERE [Phone Number] = ?";
                OleDbCommand cmdPhone = new OleDbCommand(checkPhoneQuery, con);
                cmdPhone.Parameters.AddWithValue("?", phone);

                if ((int)cmdPhone.ExecuteScalar() > 0)
                {
                    MessageBox.Show("Phone Number already exists. Please use another.",
                        "Duplicate Phone", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                // INSERT NEW ACCOUNT WITH ACCOUNT STATUS AS "Active"
                string insertQuery = @"INSERT INTO SignUp 
            ([First Name], [Last Name], [Phone Number], [Gender], [Email], [password], [Account Status]) 
            VALUES (?, ?, ?, ?, ?, ?, ?)";

                cmd = new OleDbCommand(insertQuery, con);
                cmd.Parameters.AddWithValue("?", firstName);
                cmd.Parameters.AddWithValue("?", lastName);
                cmd.Parameters.AddWithValue("?", phone);
                cmd.Parameters.AddWithValue("?", gender);
                cmd.Parameters.AddWithValue("?", email);
                cmd.Parameters.AddWithValue("?", password);
                cmd.Parameters.AddWithValue("?", "Active"); // Automatically set to Active

                cmd.ExecuteNonQuery();

                MessageBox.Show("Account successfully created!\nAccount Status: Active",
                    "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                ClearForm();

                LogIn loginForm = new LogIn();
                loginForm.Show();
                this.Hide();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message,
                    "Database Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                con.Close();
            }
        }

        private void ClearForm()
        {
            txtFirstName.Clear();
            txtLastName.Clear();
            txtPhone.Clear();
            txtEmail.Clear();
            txtPassword.Clear();
            txtConfirmPass.Clear();
            rdoMale.Checked = false;
            rdoFemale.Checked = false;
            chkAgree.Checked = false;
        }

        private void button4_Click(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = false;
            button3.BringToFront();
            button4.SendToBack();
        }

        private void button3_Click(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = true;
            button4.BringToFront();
            button3.SendToBack();
        }

        private void button6_Click(object sender, EventArgs e)
        {
            txtConfirmPass.UseSystemPasswordChar = false;
            button5.BringToFront();
            button6.SendToBack();
        }

        private void button5_Click(object sender, EventArgs e)
        {
            txtConfirmPass.UseSystemPasswordChar = true;
            button6.BringToFront();
            button5.SendToBack();
        }

        private void button2_Click(object sender, EventArgs e)
        {
            LogIn logIn = new LogIn();
            logIn.Show();
            this.Hide();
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

        private void panel1_Paint(object sender, PaintEventArgs e)
        {

        }
    }
}