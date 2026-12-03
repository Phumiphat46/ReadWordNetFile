using System;
using System.Drawing;
using System.Windows.Forms;

namespace WordNetProgram.Test_Arrow_Button_30_Nov_26
{
    public partial class Test_Arrow_Button : Form
    {
        private ArrowKeyButton btnUp;
        private ArrowKeyButton btnDown;
        private ArrowKeyButton btnLeft;
        private ArrowKeyButton btnRight;

        public Test_Arrow_Button()
        {
            InitializeFormLayout();
        }

        private void InitializeFormLayout()
        {
            this.Text = "Arrow Key Buttons";
            this.Size = new Size(400, 320);
            this.BackColor = Color.White;
            this.StartPosition = FormStartPosition.CenterScreen;

            int btnW = 90;
            int btnH = 90;
            int gap = 14;
            int startX = 45;
            int startY = 35;

            btnUp = new ArrowKeyButton
            {
                Direction = ArrowDirectionKP.Up,
                Size = new Size(btnW, btnH),
                Location = new Point(startX + btnW + gap, startY)
            };

            btnLeft = new ArrowKeyButton
            {
                Direction = ArrowDirectionKP.Left,
                Size = new Size(btnW, btnH),
                Location = new Point(startX, startY + btnH + gap)
            };

            btnDown = new ArrowKeyButton
            {
                Direction = ArrowDirectionKP.Down,
                Size = new Size(btnW, btnH),
                Location = new Point(startX + btnW + gap, startY + btnH + gap)
            };

            btnRight = new ArrowKeyButton
            {
                Direction = ArrowDirectionKP.Right,
                Size = new Size(btnW, btnH),
                Location = new Point(startX + (btnW + gap) * 2, startY + btnH + gap)
            };

            // Wire up Click events
            btnUp.Click += (s, e) => MessageBox.Show("Up pressed");
            btnDown.Click += (s, e) => MessageBox.Show("Down pressed");
            btnLeft.Click += (s, e) => MessageBox.Show("Left pressed");
            btnRight.Click += (s, e) => MessageBox.Show("Right pressed");

            this.Controls.AddRange(new Control[] { btnUp, btnLeft, btnDown, btnRight });
        }
    }
}