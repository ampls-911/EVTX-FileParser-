using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace FileParser_v0._1
{
    public partial class UserControl1 : UserControl
    {
        public UserControl1()
        {
            InitializeComponent();

            textBox4.Text = "MyCombinedOutput.csv";
            this.DragEnter += UserControl1_DragEnter;
            this.DragDrop += UserControl1_DragDrop;
        }
        private void UserControl1_DragEnter(object sender, DragEventArgs e)
        {
            // Check if the dragged item is a folder
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);

                if (items.Length > 0 && Directory.Exists(items[0]))
                {
                    // If it's a folder, allow the drop
                    e.Effect = DragDropEffects.Copy;
                }
                else
                {
                    // If it's not a folder, disallow the drop
                    e.Effect = DragDropEffects.None;
                }
            }
            else
            {
                // No valid data to drag (not a file or folder)
                e.Effect = DragDropEffects.None;
            }
        }
        private void UserControl1_DragDrop(object sender, DragEventArgs e)
        {
            try
            {
                string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);

                if (items.Length > 0)
                {
                    string droppedPath = items[0];

                    // Check if the dropped item is a folder
                    if (Directory.Exists(droppedPath))
                    {
                        // Check if the folder contains at least one .evtx file
                        var evtxFiles = Directory.GetFiles(droppedPath, "*.evtx", SearchOption.TopDirectoryOnly);

                        if (evtxFiles.Length > 0)
                        {
                            // Set the folder path in textBox1
                            textBox1.Text = droppedPath;
                            textBox1.ForeColor = Color.Black;
                        }
                        else
                        {
                            MessageBox.Show("The folder does not contain any .evtx files.", "Invalid Folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        }
                    }
                    else
                    {
                        MessageBox.Show("Please drag and drop a valid folder.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error processing the dropped item: " + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }


        private void button1_Click(object sender, EventArgs e)
        {
            // Select the folder to parse
            using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
            {
                if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    textBox1.Text = folderBrowserDialog.SelectedPath;
                    textBox1.ForeColor = Color.Black;
                }
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            // Select the destination folder
            using (FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog())
            {
                if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
                {
                    textBox2.Text = folderBrowserDialog.SelectedPath;
                    textBox2.ForeColor = Color.Black;
                }
            }
        }
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Update the output file extension based on the selected format
            if (!string.IsNullOrWhiteSpace(textBox4.Text))
            {
                string selectedFormat = comboBox1.SelectedItem?.ToString()?.ToLower();
                if (!string.IsNullOrWhiteSpace(selectedFormat))
                {
                    string fileNameWithoutExtension = Path.GetFileNameWithoutExtension(textBox4.Text);
                    textBox4.Text = fileNameWithoutExtension + "." + selectedFormat;
                }
            }
        }
        private async void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // Retrieve input values
                string sourceFolder = textBox1.Text;
                string destinationFolder = textBox2.Text;
                string outputFileName = textBox4.Text;
                string selectedFormat = comboBox1.SelectedItem?.ToString()?.ToLower();

                // Validate inputs
                if (string.IsNullOrWhiteSpace(sourceFolder) ||
                    string.IsNullOrWhiteSpace(destinationFolder) ||
                    string.IsNullOrWhiteSpace(outputFileName) ||
                    string.IsNullOrWhiteSpace(selectedFormat))
                {
                    MessageBox.Show("Please fill in all required fields and select a format.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                if (!Directory.Exists(sourceFolder) || !Directory.Exists(destinationFolder))
                {
                    MessageBox.Show("Ensure the source and destination folders exist.", "Invalid Directories", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                // Construct the command
                string commandArgs = $"-d \"{sourceFolder}\" --{selectedFormat} \"{destinationFolder}\" --{selectedFormat}f \"{outputFileName}\"";

                // Run EvtxECmd with the constructed arguments
                Process process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "EvtxECmd.exe",
                        Arguments = commandArgs,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                string output = await process.StandardOutput.ReadToEndAsync();
                string errorOutput = await process.StandardError.ReadToEndAsync();

                process.WaitForExit();

                // Display the results
                textBox3.Text = output;

                if (!string.IsNullOrWhiteSpace(errorOutput))
                {
                    MessageBox.Show("Error: " + errorOutput, "Execution Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error: " + ex.Message, "Unexpected Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void button4_Click(object sender, EventArgs e)
        {

        }
    }
}
