using System.Drawing.Printing;
using Microsoft.AspNetCore.SignalR.Client;
using Newtonsoft.Json;
using QueueMEDApp.Models;

namespace QueueMEDApp;

public partial class Form1 : Form
{
    // ====== NEW: สำหรับ dropdown / queue printing ======
    private ComboBox cboDepartment;
    private TextBox txtHN;
    private Label lblCreateStatus;

    // ====== NEW: สำหรับ SignalR ======
    private HubConnection _hubConnection;
    private Label lblSignalRStatus;

    private List<Department> _departments = new List<Department>();
    private readonly PrintDocument printDocumentQueue = new PrintDocument();
    private readonly PrintDocument printDocumentQueue1 = new PrintDocument();
    private string _lastQueueHN = "";
    private int _lastQueueHx;
    private int _lastQueueDep;
    private string _lastQueueNameDep = "";
    private string _lastQueueDeptName = "";
    private int _lastQueueDdepartmentId = 0;
    
    // ====== FIX: ตัวแปรข้อมูลผู้ป่วย ======
    private string _lastcid = "";
    private string _lastfname = "";
    private string _lastlname = "";
    private string _lastpname = "";
    private string _lastsex = "";
    private string _lastage = "";
    private string _lastpttype = "";
    private string _lastname = "";
    
    private readonly HttpClient _httpClient = new HttpClient();

    // ====== FIX: เพิ่มตัวแปรนี้กลับมา ======
    private bool _printSecondCopy = false;

    public class Department
    {
        public int id { get; set; }
        public string name { get; set; } = string.Empty;
        public override string ToString() => name;
    }

    // // ====== NEW: Model Classes ======
    // public class QueuePatient
    // {
    //     public int? queueHx { get; set; } // FIX: เปลี่ยนเป็น nullable int
    //     public string QueueNameDep { get; set; } = string.Empty;
    //     public int? queueDep { get; set; } // FIX: เปลี่ยนเป็น nullable int
    // }

    public class LatestOpdDep
    {
        public string cid { get; set; } = string.Empty;
        public string fname { get; set; } = string.Empty;
        public string lname { get; set; } = string.Empty;
        public string name { get; set; } = string.Empty;
        public string pname { get; set; } = string.Empty;
        public string sex { get; set; } = string.Empty;
        public string pttype { get; set; } = string.Empty;
        public DateOnly? birthday { get; set; }
        public string title { get; set; } = string.Empty; // FIX: เพิ่ม property title
    }

    public class Patienthnimage
    {
        public string image_data { get; set; } = string.Empty;
    }

    public Form1()
    {
        InitializeComponent();
        InitializeQueueUI();
        printDocumentQueue.PrintPage += PrintDocumentQueue_PrintPage;
        printDocumentQueue1.PrintPage += PrintDocumentQueue_PrintPage1;
        InitializeSignalR();
    }

    private async void Form1_Load(object sender, EventArgs e)
    {
        await ConnectSignalR();
        // เรียก InitializeQueueUI() อีกครั้งเพื่อให้แน่ใจว่าโหลดเสร็จ
        LoadDepartmentsFromJson();
    }

    // ====== NEW: Initialize SignalR Connection ======
    private void InitializeSignalR()
    {
        _hubConnection = new HubConnectionBuilder()
            .WithUrl("http://172.16.200.202:5096/queuehub")
            .WithAutomaticReconnect()
            .Build();

        _hubConnection.Reconnecting += (sender) =>
        {
            this.Invoke((MethodInvoker)delegate
            {
                lblSignalRStatus.Text = "กำลังเชื่อมต่อใหม่...";
                lblSignalRStatus.ForeColor = Color.Orange;
            });
            return Task.CompletedTask;
        };

        _hubConnection.Reconnected += (sender) =>
        {
            this.Invoke((MethodInvoker)delegate
            {
                lblSignalRStatus.Text = "เชื่อมต่อแล้ว";
                lblSignalRStatus.ForeColor = Color.Green;
            });
            return Task.CompletedTask;
        };

        _hubConnection.Closed += async (sender) =>
        {
            this.Invoke((MethodInvoker)delegate
            {
                lblSignalRStatus.Text = "เชื่อมต่อขาด, กำลังลองใหม่...";
                lblSignalRStatus.ForeColor = Color.Red;
            });
            
            await Task.Delay(3000);
            await ConnectSignalR();
        };

        _hubConnection.On<object>("NewQueueAdded", (queueData) =>
        {
            this.Invoke((MethodInvoker)delegate
            {
                HandleNewQueueAdded(queueData);
            });
        });

        _hubConnection.On<object>("QueueStatusUpdated", (queueData) =>
        {
            this.Invoke((MethodInvoker)delegate
            {
                HandleQueueStatusUpdated(queueData);
            });
        });

        _hubConnection.On<object>("QueueStatusHxUpdated", (queueData) =>
        {
            this.Invoke((MethodInvoker)delegate
            {
                HandleQueueStatusHxUpdated(queueData);
            });
        });
    }

    // ====== NEW: Connect to SignalR Hub ======
    private async Task ConnectSignalR()
    {
        try
        {
            if (_hubConnection.State == HubConnectionState.Disconnected)
            {
                lblSignalRStatus.Text = "กำลังเชื่อมต่อ SignalR...";
                lblSignalRStatus.ForeColor = Color.Orange;
                
                await _hubConnection.StartAsync();
                
                lblSignalRStatus.Text = "เชื่อมต่อ SignalR สำเร็จ";
                lblSignalRStatus.ForeColor = Color.Green;
                await _hubConnection.InvokeAsync("JoinAllQueuesGroup");
            }
        }
        catch (Exception ex)
        {
            lblSignalRStatus.Text = "เชื่อมต่อ SignalR ล้มเหลว";
            lblSignalRStatus.ForeColor = Color.Red;
            await Task.Delay(5000);
            await ConnectSignalR();
        }
    }

    // ====== NEW: Handle New Queue Added ======
    private void HandleNewQueueAdded(object queueData)
    {
        try
        {
            var json = JsonConvert.SerializeObject(queueData);
            var queue = JsonConvert.DeserializeObject<dynamic>(json);

            // ====== FIX: แก้ไข conversion error ======
            string hn = queue?.Hn?.ToString() ?? "";
            int? queueHx = queue?.QueueHx;
            int? queueDep = queue?.QueueDep;
            string queueNameDep = queue?.QueueNameDep?.ToString() ?? "";

            MessageBox.Show($"มีคิวใหม่: HN {hn}\nคิวที่ {queueHx}\nแผนก {queueNameDep}",
                "แจ้งเตือนคิวใหม่", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling new queue: {ex.Message}");
        }
    }

    // ====== NEW: Handle Queue Status Updated ======
    private void HandleQueueStatusUpdated(object queueData)
    {
        try
        {
            var json = JsonConvert.SerializeObject(queueData);
            var queue = JsonConvert.DeserializeObject<dynamic>(json);

            string hn = queue?.Hn;
            string status = queue?.Status;

            // อัปเดต UI ตามสถานะคิว
            // สามารถเพิ่ม logic การอัปเดตตามต้องการ
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling queue status update: {ex.Message}");
        }
    }

    // ====== NEW: Handle Queue Status Hx Updated ======
    private void HandleQueueStatusHxUpdated(object queueData)
    {
        try
        {
            var json = JsonConvert.SerializeObject(queueData);
            var queue = JsonConvert.DeserializeObject<dynamic>(json);

            string hn = queue?.Hn;
            string statusHx = queue?.StatusHx;

            // อัปเดต UI ตามสถานะประวัติคิว
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error handling queue status Hx update: {ex.Message}");
        }
    }

    private async Task<string> SafeGetStringAsync(HttpClient client, string url)
    {
        try
        {
            var response = await client.GetAsync(url);
            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"API Error: {url} returned {response.StatusCode}");
                return "{}"; // Return empty JSON object
            }
            return await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Failed to get data from {url}: {ex.Message}");
            return "{}"; // Return empty JSON object
        }
    }

    // ====== NEW: ตั้งค่า default values ======
    private void SetDefaultPatientValues()
    {
        _lastcid = "ไม่พบข้อมูล";
        _lastfname = "ไม่พบข้อมูล";
        _lastlname = "ไม่พบข้อมูล";
        _lastname = "ไม่พบข้อมูล";
        _lastpname = "";
        _lastsex = "";
        _lastage = "";
        _lastpttype = "";
    }

    private async void LoadDepartmentsFromJson()
{
    try
    {
        using (var client = new HttpClient())
        {
            // ดึงข้อมูลจาก API
            var response = await client.GetAsync("http://172.16.200.202:5096/api/DepartmentName");

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                Console.WriteLine($"API Response JSON: {json}");

                // Deserialize JSON เป็น List<Department>
                _departments = JsonConvert.DeserializeObject<List<Department>>(json) ?? new List<Department>();
                
                Console.WriteLine($"Loaded {_departments.Count} departments");

                // ====== FIX: ลบส่วนที่ตั้งค่า ComboBox ======
                // cboDepartment.DataSource = _departments;
                // cboDepartment.DisplayMember = "name";
                // cboDepartment.ValueMember = "id";
                // if (_departments.Count > 0) cboDepartment.SelectedIndex = 0;

                // สร้างปุ่มตามจำนวนแผนก
                CreateDepartmentButtons();
            }
            else
            {
                Console.WriteLine($"API Error: {response.StatusCode}");
                MessageBox.Show($"ไม่สามารถดึงข้อมูลแผนกได้: {response.StatusCode}", "แจ้งเตือน", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                LoadFallbackDepartments(); // ใช้ข้อมูลสำรอง
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error loading departments: {ex.Message}");
        MessageBox.Show($"เกิดข้อผิดพลาดในการโหลดแผนก: {ex.Message}", "ผิดพลาด", MessageBoxButtons.OK, MessageBoxIcon.Error);
        LoadFallbackDepartments(); // ใช้ข้อมูลสำรอง
    }
}

    // ====== NEW: โหลดรายการแผนกจาก JSON ======
    private void LoadFallbackDepartments()
    {
        try
        {
            var json = @"[
            { ""id"": 1, ""name"": ""นัดตรวจเอกซเรย์"" },
            { ""id"": 2, ""name"": ""ตรวจเอกซเรย์พิเศษ"" },
            { ""id"": 3, ""name"": ""ตรวจเอกซเรย์ทั่วไป"" },
            { ""id"": 4, ""name"": ""ขอ/ลง ข้อมูลทางรังสี"" }
            ]";
            
            _departments = JsonConvert.DeserializeObject<List<Department>>(json) ?? new List<Department>();
            Console.WriteLine($"Fallback: Loaded {_departments.Count} departments");
            
            cboDepartment.DataSource = _departments;
            if (_departments.Count > 0) 
                cboDepartment.SelectedIndex = 0;

            // สร้างปุ่มตามจำนวนแผนก
            CreateDepartmentButtons();
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error in fallback: {ex.Message}");
        }
    }

    // ====== NEW: สร้างปุ่มตามจำนวนแผนก ======
    private void CreateDepartmentButtons()
    {
        try
        {
            // หา panel หลักก่อน
            var mainPanel = this.Controls.OfType<Panel>()
                .FirstOrDefault(p => p.Size.Width == 1400 && p.Size.Height == 850);
            
            if (mainPanel == null)
            {
                Console.WriteLine("Main panel not found!");
                return;
            }

            // หา panel สำหรับปุ่ม
            var buttonsPanel = mainPanel.Controls.OfType<Panel>()
                .FirstOrDefault(p => p.Name == "buttonsPanel");
            
            if (buttonsPanel == null)
            {
                Console.WriteLine("Buttons panel not found!");
                return;
            }

            // ล้างปุ่มเก่า
            buttonsPanel.Controls.Clear();
            Console.WriteLine($"Creating buttons for {_departments?.Count ?? 0} departments");

            if (_departments == null || _departments.Count == 0)
            {
                // ถ้าไม่มีแผนก ให้สร้างปุ่ม default
                CreateDefaultButton(buttonsPanel, 0);
                return;
            }

            // สร้างปุ่มตามจำนวนแผนก
            for (int i = 0; i < _departments.Count; i++)
            {
                CreateDepartmentButton(buttonsPanel, _departments[i], i);
            }

            Console.WriteLine($"Created {buttonsPanel.Controls.Count} buttons");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating buttons: {ex.Message}");
        }
    }

    // ====== NEW: สร้างปุ่มสำหรับแต่ละแผนก ======
    private void CreateDepartmentButton(Panel parentPanel, Department department, int index)
    {
        try
        {
            int row = index / 5; // 2 ปุ่มต่อแถว
            int col = index % 5;
            
            int buttonWidth = 250;
            int buttonHeight = 90;
            int margin = 15;
            
            int x = col * (buttonWidth + margin);
            int y = row * (buttonHeight + margin);
            

            var button = new Button
            {
                Name = $"btnDept_{department.id}",
                Text = "แพทย์"+department.name + (department.id == 10 || department.id == 11 || department.id == 12 || department.id == 13 || department.id == 14 || department.id == 15 || department.id == 16 || department.id == 17 || department.id == 18 ? " - บ่าย" : "") ,
                Tag = department, // เก็บข้อมูลแผนกใน Tag
                Size = new Size(buttonWidth, buttonHeight),
                Location = new Point(x, y),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold),
                BackColor = GetDepartmentColor(index),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Cursor = Cursors.Hand
            };
            
            button.FlatAppearance.BorderSize = 0;
            button.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, button.Width, button.Height, 5, 5));
            button.Click += BtnCreateQueue_Click;
            
            parentPanel.Controls.Add(button);
            Console.WriteLine($"Created button: {department.name} at ({x}, {y})");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error creating button for {department.name}: {ex.Message}");
        }
    }

    // ====== NEW: สร้างปุ่ม default เมื่อไม่มีแผนก ======
    private void CreateDefaultButton(Panel parentPanel, int index)
    {
        var button = new Button
        {
            Name = "btnCreateQueue",
            Text = "สร้างคิว",
            Size = new Size(400, 100),
            Location = new Point(0, 0),
            Font = new Font("Segoe UI", 20F, FontStyle.Bold),
            BackColor = Color.FromArgb(110, 210, 250),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            Cursor = Cursors.Hand
        };
        
        button.FlatAppearance.BorderSize = 0;
        button.Region = Region.FromHrgn(CreateRoundRectRgn(0, 0, button.Width, button.Height, 10, 10));
        button.Click += BtnCreateQueue_Click;
        
        parentPanel.Controls.Add(button);
        Console.WriteLine("Created default button");
    }

    // ====== NEW: สีสำหรับปุ่มแผนกต่างๆ ======
    private Color GetDepartmentColor(int index)
    {
        Color[] colors = new Color[]
        {
            Color.FromArgb(110, 210, 250), // ฟ้าอ่อน
            Color.FromArgb(52, 152, 219),  // ฟ้า
            Color.FromArgb(155, 89, 182),  // ม่วง
            Color.FromArgb(46, 204, 113),  // เขียว
            Color.FromArgb(241, 196, 15),  // เหลือง
            Color.FromArgb(230, 126, 34),  // ส้ม
            Color.FromArgb(231, 76, 60)    // แดง
        };
        
        return colors[index % colors.Length];
    }

    // ====== NEW: ฟังก์ชันสร้าง rounded rectangle ======
    [System.Runtime.InteropServices.DllImport("Gdi32.dll", EntryPoint = "CreateRoundRectRgn")]
    private static extern IntPtr CreateRoundRectRgn(
        int nLeftRect, int nTopRect,
        int nRightRect, int nBottomRect,
        int nWidthEllipse, int nHeightEllipse);

    // ====== FIX: คลิกปุ่มสร้างคิว - แก้ไขให้ทำงานตามแผนกที่เลือกจากปุ่ม ======
    // ====== FIX: คลิกปุ่มสร้างคิว - แก้ไขให้ทำงานตามแผนกที่เลือกจากปุ่ม ======
    private async void BtnCreateQueue_Click(object sender, EventArgs e)
        {
            Button button = null;

            try
            {
                lblCreateStatus.Text = "";
                button = sender as Button;
                if (button == null) return;

                // Disable ปุ่มชั่วคราวเพื่อป้องกันการกดซ้ำ
                button.Enabled = false;
                button.BackColor = Color.Gray; // เปลี่ยนสีให้รู้ว่ากำลังทำงาน

                var hn = txtHN.Text.Trim();
                if (string.IsNullOrWhiteSpace(hn) || !System.Text.RegularExpressions.Regex.IsMatch(hn, @"^\d+$"))
                {
                    MessageBox.Show("กรุณากรอก HN ที่เป็นตัวเลขเท่านั้น", "แจ้งเตือน", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    EnableButton(button); // เปิดปุ่มกลับมา
                    return;
                }

                var selectedDept = button.Tag as Department;
                if (selectedDept == null)
                {
                    MessageBox.Show("ไม่พบข้อมูลแผนก", "แจ้งเตือน", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    EnableButton(button); // เปิดปุ่มกลับมา
                    return;
                }

                // บันทึกข้อมูลพื้นฐาน
                _lastQueueHN = hn;
                _lastQueueDeptName = selectedDept.name ?? "ไม่ระบุแผนก";
                _lastQueueDdepartmentId = selectedDept.id;

                lblCreateStatus.Text = "กำลังสร้างคิว...";

                // ★ ลำดับการทำงานที่ถูกต้อง ★

                // 1. ส่งข้อมูลสร้างคิวไปที่ API
                var (success, newQueueHx) = await SendQueueToAPIAndGetResponse(hn, selectedDept.id);

                if (success)
                {
                    // 2. ดึงข้อมูลคิวล่าสุด (ต้องทำหลังจากสร้างคิวเสร็จ)
                    await GetAdditionalQueueData(hn);

                    // 3. ดึงข้อมูลผู้ป่วย
                    await GetPatientData(hn);

                    // 4. พิมพ์บัตรคิว
                    PrintBothQueueTicketsImmediately();

                    lblCreateStatus.Text = $"สร้างคิวสำเร็จ - แผนก: {_lastQueueDeptName}";
                    txtHN.Clear();
                    txtHN.Focus();

                    Console.WriteLine($"🎉 สร้างคิวสำเร็จ: {_lastQueueDdepartmentId}{_lastQueueHx:D2}");
                }
                else
                {
                    lblCreateStatus.Text = "สร้างคิวไม่สำเร็จ";
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"เกิดข้อผิดพลาด: {ex.Message}", "ผิดพลาด", MessageBoxButtons.OK, MessageBoxIcon.Error);
                lblCreateStatus.Text = "เกิดข้อผิดพลาด";
            }
            finally
            {
                // ★ FIX: เปิดปุ่มกลับมาไม่ว่าจะสำเร็จหรือล้มเหลว ★
                if (button != null)
                {
                    EnableButton(button);
                }
            }
        }
    // ====== NEW: ฟังก์ชันเปิดปุ่มกลับมา ======
    private void EnableButton(Button button)
    {
        if (button != null && button.IsHandleCreated)
        {
            if (button.InvokeRequired)
            {
                button.Invoke(new Action(() => EnableButton(button)));
            }
            else
            {
                button.Enabled = true;
                
                // คืนสีเดิมให้ปุ่ม
                var selectedDept = button.Tag as Department;
                if (selectedDept != null)
                {
                    // หา index ของแผนกเพื่อคืนสีที่ถูกต้อง
                    var index = _departments?.FindIndex(d => d.id == selectedDept.id) ?? -1;
                    if (index >= 0)
                    {
                        button.BackColor = GetDepartmentColor(index);
                    }
                    else
                    {
                        button.BackColor = Color.FromArgb(110, 210, 250); // สี default
                    }
                }
            }
        }
    }

    // ====== NEW: ฟังก์ชันเปิดปุ่มทั้งหมด (สำรอง) ======
    private void EnableAllDepartmentButtons()
    {
        var mainPanel = this.Controls.OfType<Panel>()
            .FirstOrDefault(p => p.Size.Width == 1500 && p.Size.Height == 850);
        
        if (mainPanel == null) return;

        var buttonsPanel = mainPanel.Controls.OfType<Panel>()
            .FirstOrDefault(p => p.Name == "buttonsPanel");
        
        if (buttonsPanel == null) return;

        foreach (Control control in buttonsPanel.Controls)
        {
            if (control is Button button)
            {
                EnableButton(button);
            }
        }
    }

    // // ====== NEW: Enable ปุ่มทั้งหมด ======
    // private void EnableAllDepartmentButtons()
    // {
    //     var mainPanel = this.Controls.OfType<Panel>()
    //         .FirstOrDefault(p => p.Size.Width == 1000 && p.Size.Height == 700);

    //     if (mainPanel == null) return;

    //     var buttonsPanel = mainPanel.Controls.OfType<Panel>()
    //         .FirstOrDefault(p => p.Name == "buttonsPanel");

    //     if (buttonsPanel == null) return;

    //     foreach (Control control in buttonsPanel.Controls)
    //     {
    //         if (control is Button button)
    //         {
    //             button.Enabled = true;
    //         }
    //     }
    // }
    // ====== FIX: ส่งข้อมูลไปยัง API และรับ response ======
    private async Task<(bool success, int? queueHx)> SendQueueToAPIAndGetResponse(string hn, int departmentId)
    {
        try
        {
            // ★ FIX: กำหนดค่าเริ่มต้นของคิวตามแผนก ★
            int? initialQueue = null;
            
            // ตรวจสอบแผนกและกำหนดค่าเริ่มต้นของคิว
            if (departmentId == 19) // อายุรกรรม
            {
                initialQueue = 51;
            }
            else if (departmentId == 20) // รับปรึกษาในวัน
            {
                initialQueue = 31;
            }
            else if (departmentId == 21) // ผิดนัด
            {
                initialQueue = 301;
            }
            // สำหรับแผนกอื่นๆ ให้ใช้ค่าเริ่มต้นคือ 1 (หรือไม่ส่งค่าให้ API จัดการเอง)

            string url = $"http://172.16.200.202:5096/api/QueueMED/AddQueueHx1?hn={Uri.EscapeDataString(hn)}&departmentId={departmentId}";
            
            // ★ FIX: เพิ่ม parameter initialQueue ถ้ามีค่า ★
            if (initialQueue.HasValue)
            {
                url += $"&initialQueue={initialQueue.Value}";
            }
            
            Console.WriteLine($"🚀 Sending request to: {url}");

            using (var req = new HttpRequestMessage(HttpMethod.Post, url))
            using (var res = await _httpClient.SendAsync(req))
            {
                Console.WriteLine($"📨 Response Status: {res.StatusCode}");
                
                if (res.IsSuccessStatusCode)
                {
                    var responseBody = await res.Content.ReadAsStringAsync();
                    Console.WriteLine($"📄 API Response Body: {responseBody}");

                    // ★ เพิ่มการตรวจสอบ response ให้ละเอียดขึ้น ★
                    if (!string.IsNullOrEmpty(responseBody) && responseBody != "null")
                    {
                        try
                        {
                            var responseObj = JsonConvert.DeserializeObject<dynamic>(responseBody);
                            Console.WriteLine($"🔍 Full Response Structure: {JsonConvert.SerializeObject(responseObj, Formatting.Indented)}");
                            
                            // ตรวจสอบ property ต่างๆ ที่อาจมีค่า queue
                            if (responseObj != null)
                            {
                                var properties = responseObj.GetType().GetProperties();
                                foreach (var prop in properties)
                                {
                                    Console.WriteLine($"📋 Property: {prop.Name} = {prop.GetValue(responseObj)}");
                                }
                                
                                // ลองหาคิวจาก property ต่างๆ
                                if (responseObj.queueHx != null)
                                {
                                    int? queueHx = responseObj.queueHx;
                                    Console.WriteLine($"✅ ได้คิวจาก queueHx: {queueHx}");
                                    return (true, queueHx);
                                }
                                // ... property อื่นๆ ...
                            }
                        }
                        catch (Exception jsonEx)
                        {
                            Console.WriteLine($"❌ JSON Parse Error: {jsonEx.Message}");
                        }
                    }
                    
                    return (true, null);
                }
                else
                {
                    Console.WriteLine($"❌ API Error: {res.StatusCode}");
                    var errorContent = await res.Content.ReadAsStringAsync();
                    Console.WriteLine($"❌ Error Content: {errorContent}");
                    return (false, null);
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"💥 API Connection Error: {ex.Message}");
            return (false, null);
        }
    }

    // ====== FIX: ส่งข้อมูลไปยัง API และรับ response ======
    // private async Task<(bool success, int? queueHx)> SendQueueToAPIAndGetResponse(string hn, int departmentId)
    // {
    //     try
    //     {
    //         string url = $"http://localhost:5096/api/QueueMED/AddQueueHx1?hn={Uri.EscapeDataString(hn)}&departmentId={departmentId}";

    //         Console.WriteLine($"🚀 Sending request to: {url}");

    //         using (var req = new HttpRequestMessage(HttpMethod.Post, url))
    //         using (var res = await _httpClient.SendAsync(req))
    //         {
    //             Console.WriteLine($"📨 Response Status: {res.StatusCode}");

    //             if (res.IsSuccessStatusCode)
    //             {
    //                 var responseBody = await res.Content.ReadAsStringAsync();
    //                 Console.WriteLine($"📄 API Response Body: {responseBody}");

    //                 // ★ เพิ่มการตรวจสอบ response ให้ละเอียดขึ้น ★
    //                 if (!string.IsNullOrEmpty(responseBody) && responseBody != "null")
    //                 {
    //                     try
    //                     {
    //                         var responseObj = JsonConvert.DeserializeObject<dynamic>(responseBody);
    //                         Console.WriteLine($"🔍 Full Response Structure: {JsonConvert.SerializeObject(responseObj, Formatting.Indented)}");

    //                         // ตรวจสอบ property ต่างๆ ที่อาจมีค่า queue
    //                         if (responseObj != null)
    //                         {
    //                             var properties = responseObj.GetType().GetProperties();
    //                             foreach (var prop in properties)
    //                             {
    //                                 Console.WriteLine($"📋 Property: {prop.Name} = {prop.GetValue(responseObj)}");
    //                             }

    //                             // ลองหาคิวจาก property ต่างๆ
    //                             if (responseObj.queueHx != null)
    //                             {
    //                                 int? queueHx = responseObj.queueHx;
    //                                 Console.WriteLine($"✅ ได้คิวจาก queueHx: {queueHx}");
    //                                 return (true, queueHx);
    //                             }
    //                             // ... property อื่นๆ ...
    //                         }
    //                     }
    //                     catch (Exception jsonEx)
    //                     {
    //                         Console.WriteLine($"❌ JSON Parse Error: {jsonEx.Message}");
    //                     }
    //                 }

    //                 return (true, null);
    //             }
    //             else
    //             {
    //                 // ... error handling ...
    //                 return (false, null);
    //             }
    //         }
    //     }
    //     catch (Exception ex)
    //     {
    //         Console.WriteLine($"💥 API Connection Error: {ex.Message}");
    //         return (false, null);
    //     }
    // }

   // ====== FIX: ดึงข้อมูลผู้ป่วยแยกจากข้อมูลคิว ======
private async Task GetPatientData(string hn)
{
    try
    {
        using (var client = new HttpClient())
        {
            // ลองใช้ API ใหม่ถ้า API เก่าไม่ทำงาน
            string urlc = $"http://172.16.200.202:5096/api/QueueMED/GetPatientVisits/{hn}";
            Console.WriteLine($"Loading patient data from: {urlc}");
            
            string responsec = await SafeGetStringAsync(client, urlc);
            
            Console.WriteLine($"Patient API Response: {responsec}");
            
            if (string.IsNullOrEmpty(responsec) || responsec == "null" || responsec == "[]")
            {
                Console.WriteLine("Patient API returned empty response, trying fallback API...");
                
                // ลองใช้ API เก่าเป็น fallback
                string fallbackUrl = $"http://172.16.200.202:8089/api/Hos/GetLatestOpdDepByHn?_hn={hn}";
                responsec = await SafeGetStringAsync(client, fallbackUrl);
                
                if (string.IsNullOrEmpty(responsec) || responsec == "null" || responsec == "[]")
                {
                    Console.WriteLine("Fallback API also returned empty response");
                    SetDefaultPatientValues();
                    return;
                }
            }

            var latestOpdDep = JsonConvert.DeserializeObject<LatestOpdDep>(responsec);

            if (latestOpdDep != null)
            {
                _lastcid = latestOpdDep.cid ?? "ไม่พบข้อมูล";
                _lastfname = latestOpdDep.fname ?? "ไม่พบข้อมูล";
                _lastlname = latestOpdDep.lname ?? "ไม่พบข้อมูล";
                _lastname = latestOpdDep.name ?? "ไม่พบข้อมูล";
                _lastsex = latestOpdDep.sex ?? "ไม่พบข้อมูล";
                _lastpttype = latestOpdDep.pttype ?? "ไม่พบข้อมูล";
                
                // FIX: แปลงวันเกิดเป็นอายุ
                if (latestOpdDep.birthday.HasValue)
                {
                    DateTime birthDate = latestOpdDep.birthday.Value.ToDateTime(TimeOnly.MinValue);
                    int age = CalculateAge(birthDate);
                    _lastage = age.ToString() + " ปี";
                }
                else
                {
                    _lastage = "ไม่พบข้อมูล";
                }
                
                // FIX: ใช้ property title ที่เพิ่มเข้ามา
                _lastpname = latestOpdDep.pname ?? $"{latestOpdDep.title ?? ""} {latestOpdDep.fname ?? ""}".Trim();
                
                Console.WriteLine($"Successfully loaded patient: {_lastpname}{_lastfname} {_lastlname}, CID: {_lastcid}");
            }
            else
            {
                SetDefaultPatientValues();
                Console.WriteLine("Failed to deserialize patient data");
            }
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error getting patient data: {ex.Message}");
        SetDefaultPatientValues();
    }
}

    // เพิ่ม method คำนวณอายุ
    private int CalculateAge(DateTime birthDate)
    {
        DateTime today = DateTime.Today;
        int age = today.Year - birthDate.Year;
        
        // ถ้ายังไม่ถึงวันเกิดในปีนี้ ให้ลดอายุลง 1
        if (birthDate.Date > today.AddYears(-age)) 
        {
            age--;
        }
        
        return age;
    }

    // ====== FIX: ดึงข้อมูลคิวล่าสุด ======
    private async Task GetAdditionalQueueData(string hn)
    {
        try
        {
            using (var client = new HttpClient())
            {
                string urlp = $"http://172.16.200.202:5096/api/QueueMED/GetLatestQueue?hn={hn}";
                string responsep = await SafeGetStringAsync(client, urlp);
                
                // ★ เพิ่มการ debug ตรงนี้ ★
                Console.WriteLine($"Raw JSON Response: {responsep}");
                
                if (string.IsNullOrEmpty(responsep) || responsep == "null" || responsep == "[]")
                {
                    Console.WriteLine("Queue API returned empty response");
                    return;
                }

                // ★ ใช้ JsonConvert.DeserializeObject แบบมี error handling ★
                try
                {
                    var patients = JsonConvert.DeserializeObject<QueuePatient>(responsep);
                    Console.WriteLine($"Deserialized patient: {JsonConvert.SerializeObject(patients)}");
                    
                    if (patients != null)
                    {
                        // ★ ตรวจสอบค่าทั้งหมด ★
                        Console.WriteLine($"QueueDep: {patients.QueueDep}");
                        Console.WriteLine($"QueueNameDep: {patients.QueueNameDep}");
                        Console.WriteLine($"queueHx: {patients.queueHx}");
                        
                        _lastQueueHx = patients.queueHx ?? 0;
                        _lastQueueNameDep = patients.QueueNameDep ?? "";
                        _lastQueueDep = patients.QueueDep ?? 0; // ← ตรงนี้แหละที่ปัญหา
                    }
                }
                catch (JsonException jsonEx)
                {
                    Console.WriteLine($"JSON Deserialize Error: {jsonEx.Message}");
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Error getting queue data: {ex.Message}");
        }
    }

    // ====== NEW: พิมพ์ทั้งสองแบบแบบเร็วที่สุด ======
    private void PrintBothQueueTicketsImmediately()
    {
        try
        {
            // พิมพ์ครั้งที่ 1 - ทันที
            _printSecondCopy = false;
            printDocumentQueue.Print();

            // พิมพ์ครั้งที่ 2 - ทันที
            _printSecondCopy = true;
            printDocumentQueue1.Print();
            
            Console.WriteLine($"Printed both queue tickets successfully - Queue: {_lastQueueDdepartmentId}{_lastQueueHx:D2}");
        }
        catch (Exception ex)
        {
            MessageBox.Show($"พิมพ์ใบคิวไม่สำเร็จ: {ex.Message}", "ผิดพลาด", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void PrintDocumentQueue_PrintPage(object sender, PrintPageEventArgs e)
    {
        // กำหนดฟอนต์ตามแบบในรูปภาพ
        var fontHeader = new Font("TH-Sarabun-PSK", 16, FontStyle.Bold);
        var fontSubHeader = new Font("TH-Sarabun-PSK", 14, FontStyle.Bold);
        var fontBody = new Font("TH-Sarabun-PSK", 12);
        var fontSmall = new Font("TH-Sarabun-PSK", 10);
        var fontQueue = new Font("TH-Sarabun-PSK", 30);
        var fontQueue1 = new Font("TH-Sarabun-PSK", 20, FontStyle.Bold);

        var g = e.Graphics;

        // วาดกรอบสี่เหลี่ยมรอบบัตรคิว (เหมือนในรูป)
        Pen borderPen = new Pen(Brushes.Black, 1);
        StringFormat sfCenter = new StringFormat();
        sfCenter.Alignment = StringAlignment.Center;
        g.DrawRectangle(borderPen, 5, 5, 278, 240);

        // วันที่และเวลา - จัดรูปแบบให้เหมือนในรูป
        g.DrawString($"วันที่ {DateTime.Now:dd MMM yyyy HH:mm:ss}", fontSubHeader, Brushes.Black, 8, 9);

        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawLine(new Pen(Brushes.Black, 1), 5, 37, 284, 37);
        // ====== FIX: แสดงคิวให้ถูกต้อง ======
        // string queueNumber = _lastQueueHx < 10 ?
        //     $"{_lastQueueDdepartmentId}0{_lastQueueHx}" :
        //     $"{_lastQueueDdepartmentId}{_lastQueueHx}";

        g.DrawString($"คิว {_lastQueueHx}", fontQueue, Brushes.Black, new RectangleF(0, 58, 284, 58), sfCenter);

        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawLine(new Pen(Brushes.Black, 1), 5, 123, 284, 123);

        string queueX = _lastQueueDdepartmentId == 10 || _lastQueueDdepartmentId == 11 || _lastQueueDdepartmentId == 12 || _lastQueueDdepartmentId == 13 || _lastQueueDdepartmentId == 14 || _lastQueueDdepartmentId == 15 || _lastQueueDdepartmentId == 16 || _lastQueueDdepartmentId == 17 || _lastQueueDdepartmentId == 18 ? " - บ่าย" : "";

        // if (_lastQueueDdepartmentId == 1)
        // {
        //     string queueY = "ห้องตรวจที่ 2";
        // }
        // else if (_lastQueueDdepartmentId == 2)
        // {
        //     string queueY = "ห้องตรวจที่ 3";
        // }
        string queueY = _lastQueueDdepartmentId switch
        {
            1 => "ห้องตรวจที่ 2",
            2 => "ห้องตรวจที่ 3",
            3 => "ห้องตรวจที่ 4",
            4 => "ห้องตรวจที่ 5",
            5 => "ห้องตรวจที่ 10",
            6 => "ห้องตรวจที่ 11",
            7 => "ห้องตรวจที่ 12",
            8 => "ห้องตรวจที่ 13",
            9 => "ห้องตรวจที่ 14",
            10 => "ห้องตรวจที่ 2",
            11 => "ห้องตรวจที่ 3",
            12 => "ห้องตรวจที่ 4",
            13 => "ห้องตรวจที่ 5",
            14 => "ห้องตรวจที่ 10",
            15 => "ห้องตรวจที่ 11",
            16 => "ห้องตรวจที่ 12",
            17 => "ห้องตรวจที่ 13",
            18 => "ห้องตรวจที่ 14",
            19 => "",
            20 => "",
            21 => "",
            22 => "",
            _ => "" // default case
        };
        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawString($"แพทย์ {_lastQueueDeptName} {queueY}{queueX}", fontBody, Brushes.Black, 128, 128, sfCenter);

        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawLine(new Pen(Brushes.Black, 1), 5, 151, 284, 151);

        // ชื่อ
        g.DrawString($"ชื่อ-สกุล: {_lastpname}{_lastfname} {_lastlname}", fontSmall, Brushes.Black, 8, 156);

        // HN และ CID
        g.DrawString($"HN: {_lastQueueHN}", fontSmall, Brushes.Black, 8, 176);
        g.DrawString($"อายุ: {_lastage}", fontSmall, Brushes.Black, 110, 176);
        string queueSex = _lastsex == "1" ?
            $"ชาย" :
            $"หญิง";
        g.DrawString($"เพศ: {queueSex}", fontSmall, Brushes.Black, 180, 176);

        // g.DrawString($"CID: {_lastcid}", fontSmall, Brushes.Black, 115, 215);
        g.DrawString($"สิทธิ: ({_lastpttype}) {_lastname}", fontSmall, Brushes.Black, 8, 196);
         // วาด CheckBox และข้อความ
        // int checkboxY = 220;
                // CheckBox ที่ 2
        // int checkbox2Y = checkboxY + 15;
        g.DrawRectangle(Pens.Black, 80, 222, 14, 14);
        g.DrawString("รถนั่ง", fontSmall, Brushes.Black, 95, 220);
        g.DrawRectangle(Pens.Black, 165, 222, 14, 14);
        g.DrawString("รถนอน", fontSmall, Brushes.Black, 180, 220);
    }

    private void PrintDocumentQueue_PrintPage1(object sender, PrintPageEventArgs e)
    {
        // กำหนดฟอนต์ตามแบบในรูปภาพ
        var fontHeader = new Font("TH-Sarabun-PSK", 16, FontStyle.Bold);
        var fontSubHeader = new Font("TH-Sarabun-PSK", 14, FontStyle.Bold);
        var fontBody = new Font("TH-Sarabun-PSK", 12);
        var fontSmall = new Font("TH-Sarabun-PSK", 10);
        var fontQueue = new Font("TH-Sarabun-PSK", 30);
        var fontQueue1 = new Font("TH-Sarabun-PSK", 20, FontStyle.Bold);

        var g = e.Graphics;

        // วาดกรอบสี่เหลี่ยมรอบบัตรคิว (เหมือนในรูป)
        Pen borderPen = new Pen(Brushes.Black, 1);
        StringFormat sfCenter = new StringFormat();
        sfCenter.Alignment = StringAlignment.Center;
        g.DrawRectangle(borderPen, 5, 5, 278, 240);

        // วันที่และเวลา - จัดรูปแบบให้เหมือนในรูป
        g.DrawString($"วันที่ {DateTime.Now:dd MMM yyyy HH:mm:ss}", fontSubHeader, Brushes.Black, 8, 9);

        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawLine(new Pen(Brushes.Black, 1), 5, 37, 284, 37);
        // ====== FIX: แสดงคิวให้ถูกต้อง ======
        // string queueNumber = _lastQueueHx < 10 ?
        //     $"{_lastQueueDdepartmentId}0{_lastQueueHx}" :
        //     $"{_lastQueueDdepartmentId}{_lastQueueHx}";

        g.DrawString($"คิว {_lastQueueHx}", fontQueue, Brushes.Black, new RectangleF(0, 58, 284, 58), sfCenter);

        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawLine(new Pen(Brushes.Black, 1), 5, 123, 284, 123);
        string queueX = _lastQueueDdepartmentId == 10 || _lastQueueDdepartmentId == 11 || _lastQueueDdepartmentId == 12 || _lastQueueDdepartmentId == 13 || _lastQueueDdepartmentId == 14 || _lastQueueDdepartmentId == 15 || _lastQueueDdepartmentId == 16 || _lastQueueDdepartmentId == 17 || _lastQueueDdepartmentId == 18 ? " - บ่าย" : "";
        string queueY = _lastQueueDdepartmentId switch
        {
            1 => "ห้องตรวจที่ 2",
            2 => "ห้องตรวจที่ 3",
            3 => "ห้องตรวจที่ 4",
            4 => "ห้องตรวจที่ 5",
            5 => "ห้องตรวจที่ 10",
            6 => "ห้องตรวจที่ 11",
            7 => "ห้องตรวจที่ 12",
            8 => "ห้องตรวจที่ 13",
            9 => "ห้องตรวจที่ 14",
            10 => "ห้องตรวจที่ 2",
            11 => "ห้องตรวจที่ 3",
            12 => "ห้องตรวจที่ 4",
            13 => "ห้องตรวจที่ 5",
            14 => "ห้องตรวจที่ 10",
            15 => "ห้องตรวจที่ 11",
            16 => "ห้องตรวจที่ 12",
            17 => "ห้องตรวจที่ 13",
            18 => "ห้องตรวจที่ 14",
            19 => "",
            20 => "",
            21 => "",
            22 => "",
            _ => "" // default case
        };            
        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawString($"แพทย์ {_lastQueueDeptName} {queueY}{queueX}", fontBody, Brushes.Black, 128, 128, sfCenter);

        // วาดเส้นคั่น (เหมือนในรูป)
        g.DrawLine(new Pen(Brushes.Black, 1), 5, 151, 284, 151);

        // ชื่อ
        g.DrawString($"ชื่อ-สกุล: {_lastpname}{_lastfname} {_lastlname}", fontSmall, Brushes.Black, 8, 156);

        // HN และ CID
        g.DrawString($"HN: {_lastQueueHN}", fontSmall, Brushes.Black, 8, 176);
        g.DrawString($"อายุ: {_lastage}", fontSmall, Brushes.Black, 110, 176);
        string queueSex = _lastsex == "1" ?
            $"ชาย" :
            $"หญิง";
        g.DrawString($"เพศ: {queueSex}", fontSmall, Brushes.Black, 180, 176);

        // g.DrawString($"CID: {_lastcid}", fontSmall, Brushes.Black, 115, 215);
        g.DrawString($"สิทธิ: ({_lastpttype}) {_lastname}", fontSmall, Brushes.Black, 8, 196);
         // วาด CheckBox และข้อความ
        // int checkboxY = 220;
                // CheckBox ที่ 2
        // int checkbox2Y = checkboxY + 15;
        g.DrawRectangle(Pens.Black, 80, 222, 14, 14);
        g.DrawString("รถนั่ง", fontSmall, Brushes.Black, 95, 220);
        g.DrawRectangle(Pens.Black, 165, 222, 14, 14);
        g.DrawString("รถนอน", fontSmall, Brushes.Black, 180, 220);
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _hubConnection?.StopAsync();
        _hubConnection?.DisposeAsync();
        base.OnFormClosed(e);
    }
}