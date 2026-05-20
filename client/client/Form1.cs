using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace client
{
    
    public partial class Form1 : Form
    {
        TcpClient client;
        NetworkStream ns;
        public Form1()
        {
            InitializeComponent();
        }

        private async void Form1_Load(object sender, EventArgs e)
        {
            try
            {
                int port = 4000;
                client = new TcpClient();
                await client.ConnectAsync("127.0.0.1", port);
                ns = client.GetStream();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Could not connect to server: {ex.Message}", "Connection Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnSelectFile_Click(object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Title = "Select a file to compress";
                openFileDialog.Filter = "All Files (*.*)|*.*";

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    txtFilePath.Text = openFileDialog.FileName;
                }
            }
        }

        private async void btnCompress_Click(object sender, EventArgs e)
        {
            string filePath = txtFilePath.Text;

            if (string.IsNullOrEmpty(filePath) || !File.Exists(filePath))
            {
                MessageBox.Show("Please select a valid file first.", "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnCompress.Enabled = false;

                byte[] fileBytes = File.ReadAllBytes(filePath);
                long fileLength = fileBytes.Length;

                byte[] lengthBuffer = BitConverter.GetBytes(fileLength);
                await ns.WriteAsync(lengthBuffer, 0, lengthBuffer.Length);

                await ns.WriteAsync(fileBytes, 0, fileBytes.Length);
                await ns.FlushAsync();

                byte[] responseLengthBuffer = new byte[8];
                await ReadExactAsync(ns, responseLengthBuffer, 8);
                long compressedLength = BitConverter.ToInt64(responseLengthBuffer, 0);

                byte[] compressedBytes = new byte[compressedLength];
                await ReadExactAsync(ns, compressedBytes, (int)compressedLength);

                string savePath = filePath + ".gz";
                File.WriteAllBytes(savePath, compressedBytes);

                MessageBox.Show($"File successfully compressed and saved to:\n{savePath}", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                btnCompress.Enabled = true;
            }
        }

        private async Task ReadExactAsync(NetworkStream stream, byte[] buffer, int totalBytesToRead)
        {
            int bytesReadTotal = 0;
            while (bytesReadTotal < totalBytesToRead)
            {
                int read = await stream.ReadAsync(buffer, bytesReadTotal, totalBytesToRead - bytesReadTotal);
                if (read == 0)
                {
                    throw new Exception("Connection lost or closed by the server prematurely.");
                }
                bytesReadTotal += read;
            }
        }
    }
}
