using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace SimpleChat
{
    public partial class Form1 : Form
    {
        private TcpListener server = null;
        private TcpClient client = null;
        private NetworkStream stream = null;
        private Thread receiveThread = null;
        private bool isServer = false;
        private bool isConnected = false;

        public Form1()
        {
            InitializeComponent();
        }

        private void SetStatus(string text)
        {
            if (this.InvokeRequired)
                this.BeginInvoke((MethodInvoker)(() => lblStatus.Text = text));
            else
                lblStatus.Text = text;
        }

        // 🔹 Start Server
        private void btnStartService_Click(object sender, EventArgs e)
        {
            try
            {
                int port = (int)numPort.Value;
                server = new TcpListener(IPAddress.Any, port); // Lắng nghe tất cả IP
                server.Start();
                isServer = true;
                SetStatus("Server started. Waiting for client...");

                Thread acceptThread = new Thread(() =>
                {
                    try
                    {
                        client = server.AcceptTcpClient(); // blocking call
                        stream = client.GetStream();
                        isConnected = true;
                        SetStatus("Client connected.");
                        StartReceiveThread();
                    }
                    catch (Exception ex)
                    {
                        SetStatus("Accept failed: " + ex.Message);
                    }
                });
                acceptThread.IsBackground = true;
                acceptThread.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error starting server: " + ex.Message);
            }
        }

        // 🔹 Connect Client với timeout 5s
        private async void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                client = new TcpClient();
                SetStatus($"Trying to connect to {txtServerIP.Text}:{numPort.Value}...");

                var connectTask = client.ConnectAsync(txtServerIP.Text, (int)numPort.Value);
                if (await Task.WhenAny(connectTask, Task.Delay(5000)) != connectTask)
                {
                    SetStatus("Connection timeout!");
                    client = null;
                    return;
                }

                stream = client.GetStream();
                isConnected = true;
                isServer = false;
                SetStatus("Connected to server.");
                StartReceiveThread();
            }
            catch (Exception ex)
            {
                SetStatus("Connection failed: " + ex.Message);
                client = null;
            }
        }

        //  Start thread nhận tin nhắn
        private void StartReceiveThread()
        {
            receiveThread = new Thread(() =>
            {
                try
                {
                    byte[] buffer = new byte[1024];
                    int bytesRead;
                    while (isConnected && stream != null)
                    {
                        bytesRead = stream.Read(buffer, 0, buffer.Length);
                        if (bytesRead == 0) break; // connection closed
                        string msg = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                        txtChatLog.Invoke((MethodInvoker)(() =>
                        {
                            txtChatLog.AppendText($"[{(isServer ? "Client" : "Server")}] {msg}\r\n");
                        }));
                    }
                }
                catch { }
                finally
                {
                    SetStatus("Disconnected.");
                    isConnected = false;
                }
            });
            receiveThread.IsBackground = true;
            receiveThread.Start();
        }

        //  Gửi tin nhắn
        private void btnSend_Click(object sender, EventArgs e)
        {
            if (stream != null && stream.CanWrite)
            {
                string msg = txtMessage.Text.Trim();
                if (!string.IsNullOrEmpty(msg))
                {
                    try
                    {
                        byte[] buffer = Encoding.UTF8.GetBytes(msg);
                        stream.Write(buffer, 0, buffer.Length);
                        txtChatLog.AppendText($"[{(isServer ? "Server" : "Client")}] {msg}\r\n");
                        txtMessage.Clear();
                    }
                    catch (Exception ex)
                    {
                        SetStatus("Send failed: " + ex.Message);
                    }
                }
            }
        }

        //  Disconnect
        private void btnDisconnect_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        private void Disconnect()
        {
            try
            {
                isConnected = false;
                receiveThread?.Join(500); // đợi thread tự kết thúc
                receiveThread = null;

                stream?.Close();
                client?.Close();
                client = null;

                if (isServer)
                {
                    server?.Stop();
                    server = null;
                }

                SetStatus("Disconnected.");
            }
            catch { }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Disconnect();
            base.OnFormClosing(e);
        }

        private void btnStopService_Click(object sender, EventArgs e)
        {
            Disconnect();
        }

        private void labelTitle_Click(object sender, EventArgs e) { }
        private void statusStrip1_ItemClicked(object sender, ToolStripItemClickedEventArgs e) { }
    }
}
