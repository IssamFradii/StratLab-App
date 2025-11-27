using System;
using System.Drawing;
using System.Windows.Forms;

namespace StratlabX
{
    public partial class CashInputForm : Form
    {
        public decimal InitialCash { get; private set; }
        private NumericUpDown cashInput;
        private Button okButton;
        private Button cancelButton;

        public CashInputForm()
        {
            SetupUI();
        }

        private void SetupUI()
        {
            this.SuspendLayout();

            // --- Form Properties ---
            this.Text = "Initial Capital";
            this.Size = new Size(420, 230);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = Color.FromArgb(30, 30, 30);

            // --- Title Label ---
            var titleLabel = new Label
            {
                Text = "Backtest Initial Capital",
                Font = new Font("Segoe UI", 14, FontStyle.Bold),
                ForeColor = Color.White,
                Location = new Point(0, 20),
                Size = new Size(420, 30),
                TextAlign = ContentAlignment.MiddleCenter
            };
            this.Controls.Add(titleLabel);

            // --- Input Label ---
            var cashLabel = new Label
            {
                Text = "Amount ($):",
                Font = new Font("Segoe UI", 11),
                ForeColor = Color.LightGray,
                Location = new Point(50, 80),
                AutoSize = true
            };
            this.Controls.Add(cashLabel);

            // --- Numeric Input ---
            cashInput = new NumericUpDown
            {
                Minimum = 0,
                Maximum = 1000000000, 
                Value = 10000,        

                // Styles
                Font = new Font("Segoe UI", 12),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(50, 50, 50),
                Location = new Point(150, 78),
                Size = new Size(200, 30),
                DecimalPlaces = 2,
                ThousandsSeparator = true,
                BorderStyle = BorderStyle.FixedSingle
            };

            // Fix text selection
            cashInput.Enter += (s, e) => cashInput.Select(0, cashInput.Text.Length);
            this.Controls.Add(cashInput);

            // --- Cancel Button ---
            cancelButton = new Button
            {
                Text = "Cancel",
                Font = new Font("Segoe UI", 10),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(70, 70, 70),
                Location = new Point(110, 140),
                Size = new Size(90, 35),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            cancelButton.FlatAppearance.BorderSize = 0;
            cancelButton.Click += (s, e) =>
            {
                this.DialogResult = DialogResult.Cancel;
                this.Close();
            };
            this.Controls.Add(cancelButton);

            // --- Start Button ---
            okButton = new Button
            {
                Text = "Start",
                Font = new Font("Segoe UI", 10, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(70, 130, 180),
                Location = new Point(220, 140),
                Size = new Size(90, 35),
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            okButton.FlatAppearance.BorderSize = 0;
            okButton.Click += OkButton_Click;
            this.Controls.Add(okButton);

            // --- Form Settings ---
            this.AcceptButton = okButton;
            this.CancelButton = cancelButton;

            this.ResumeLayout(false);
            this.PerformLayout();
        }

        private void OkButton_Click(object sender, EventArgs e)
        {
            decimal val = cashInput.Value;

            if (val > 0)
            {
                InitialCash = val;
                this.DialogResult = DialogResult.OK;
                this.Close();
            }
            else
            {
                MessageBox.Show("Please enter an amount greater than 0.",
                                "Invalid Input",
                                MessageBoxButtons.OK,
                                MessageBoxIcon.Warning);
            }
        }
    }
}