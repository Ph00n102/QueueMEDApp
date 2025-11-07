using System.Drawing.Drawing2D;

namespace QueueMEDApp;

partial class Form1
{
   private System.ComponentModel.IContainer components = null;
    
    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    #region Windows Form Designer generated code

    // ทำให้พื้นหลังเป็น Gradient
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        using (LinearGradientBrush brush = new LinearGradientBrush(
            this.ClientRectangle,
            Color.FromArgb(245, 247, 250),   // สีบน (ฟ้าอ่อน)
            Color.FromArgb(200, 220, 255),   // สีล่าง (ฟ้าอมม่วง)
            LinearGradientMode.Vertical))    // ไล่สีแนวตั้ง
        {
            e.Graphics.FillRectangle(brush, this.ClientRectangle);
        }
    }

    private void InitializeComponent()
    {
        components = new System.ComponentModel.Container();
        AutoScaleMode = AutoScaleMode.Font;
        ClientSize = new Size(1920 , 1080);
        Text = "ระบบจัดการคิวผู้ป่วย";
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Color.White;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point, 0);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
    }

    // ====== NEW: UI สำหรับสร้างคิว ======
    private void InitializeQueueUI()
    {
        // Panel หลัก
        var mainPanel = new Panel
        {
            BorderStyle = BorderStyle.None,
            BackColor = Color.White,
            Size = new Size(1400, 850),
            Location = new Point((this.ClientSize.Width - 1400) / 2, 80),
            Padding = new Padding(10)
        };
        mainPanel.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, mainPanel.Width, mainPanel.Height, 20, 20));
        this.Controls.Add(mainPanel);

        // Title
        var lblTitle = new Label
        {
            Text = "สร้างคิวผู้ป่วย",
            Font = new Font("Segoe UI", 50F, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 62, 80),
            AutoSize = true,
            Location = new Point(80, 5)
        };
        mainPanel.Controls.Add(lblTitle);

        var lblHn = new Label
        {
            Text = "HN",
            Font = new Font("Segoe UI", 48F, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 62, 80),
            AutoSize = true,
            Location = new Point(265, 110)
        };
        mainPanel.Controls.Add(lblHn);

        // TextBox HN
        txtHN = new TextBox
        {
            Name = "txtHN",
            Width = 300,
            Height = 55,
            Location = new Point(415, 110),
            Font = new Font("Segoe UI", 48F),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = Color.WhiteSmoke,
            ForeColor = Color.Black
        };
        txtHN.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, txtHN.Width, txtHN.Height, 10, 10));
        mainPanel.Controls.Add(txtHN);

        // ====== FIX: ลบ Label "เลือกแผนก" เนื่องจากเราใช้เฉพาะปุ่มแผนก ======
        // var lblDepartment = new Label
        // {
        //     Text = "เลือกแผนก",
        //     Font = new Font("Segoe UI", 26F, FontStyle.Bold),
        //     ForeColor = Color.FromArgb(44, 62, 80),
        //     AutoSize = true,
        //     Location = new Point(110, 280)
        // };
        // mainPanel.Controls.Add(lblDepartment);

        // ====== FIX: เพิ่ม Label แสดงคำแนะนำแทน ======
        var lblInstruction = new Label
        {
            Text = "กรุณาเลือกแผนกที่ต้องการด้านล่าง",
            Font = new Font("Segoe UI", 26F, FontStyle.Bold),
            ForeColor = Color.FromArgb(44, 62, 80),
            AutoSize = true,
            Location = new Point(80, 230)
        };
        mainPanel.Controls.Add(lblInstruction);

        // Panel สำหรับปุ่มแผนก
        var buttonsPanel = new Panel
        {
            Name = "buttonsPanel",
            Location = new Point(40, 295),
            Size = new Size(1500, 950),
            BackColor = Color.Transparent
        };
        mainPanel.Controls.Add(buttonsPanel);

        // Label สถานะ
        lblCreateStatus = new Label
        {
            Name = "lblCreateStatus",
            AutoSize = true,
            Location = new Point(80, 670),
            ForeColor = Color.FromArgb(46, 204, 113),
            Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            Text = ""
        };
        mainPanel.Controls.Add(lblCreateStatus);

        // Label สถานะ SignalR
        lblSignalRStatus = new Label
        {
            Text = "กำลังเชื่อมต่อ SignalR...",
            ForeColor = Color.Orange,
            AutoSize = true,
            Location = new Point(80, 700),
            Font = new Font("Segoe UI", 12F)
        };
        mainPanel.Controls.Add(lblSignalRStatus);

        // โหลดข้อมูลแผนก
        LoadDepartmentsFromJson();
    }

    #endregion
}