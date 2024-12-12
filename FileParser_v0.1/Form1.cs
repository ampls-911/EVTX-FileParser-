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
    public partial class Form1 : Form
    {

        UserControl1 fileparsing = new UserControl1();
        public Form1()
        {
            InitializeComponent();
            this.AllowDrop = true; // Enable drag and drop for the form

            // Subscribe to DragEnter and DragDrop events
            this.DragEnter += Form1_DragEnter;
            this.DragDrop += Form1_DragDrop;
            // Set the default format for comboBox1 to ".csv"
            
        }
        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            // Check if the data being dragged is a file
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);

                // Check if the dragged data is a folder or a .evtx file
                if (items.Length > 0 && (Directory.Exists(items[0]) || Path.GetExtension(items[0]).ToLower() == ".evtx"))
                {
                    e.Effect = DragDropEffects.Copy; // Allow the drop
                }
                else
                {
                    e.Effect = DragDropEffects.None; // Disallow if it's neither a folder nor an evtx file
                }
            }
            else
            {
                e.Effect = DragDropEffects.None; // Disallow if not a file or folder
            }
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            // Get the file paths from the drag data
            string[] items = (string[])e.Data.GetData(DataFormats.FileDrop);

            // Reset text fields
            textBox1.Clear();
            textBox2.Clear();
            textBox4.Clear();
            textBox1.ForeColor = Color.Gray;
            textBox2.ForeColor = Color.Gray;

            if (items != null && items.Length > 0)
            {
                string itemPath = items[0];

                // Check if the item is a file
                if (File.Exists(itemPath) && Path.GetExtension(itemPath).ToLower() == ".evtx")
                {
                    // If it's a file, update textBox1 with the file path
                    textBox1.Text = itemPath;
                    textBox1.ForeColor = Color.Black;

                    // Update textBox4 with the selected format extension
                    string selectedFormat = comboBox1.SelectedItem?.ToString()?.ToLower() ?? "csv";
                    string fileNameWithSelectedExtension = Path.GetFileNameWithoutExtension(itemPath) + "." + selectedFormat;
                    textBox4.Text = fileNameWithSelectedExtension;

                    // Enable the parse button
                    button3.Enabled = true;
                }
                // Check if the item is a folder containing .evtx files
                else if (Directory.Exists(itemPath))
                {
                    string[] evtxFiles = Directory.GetFiles(itemPath, "*.evtx", SearchOption.TopDirectoryOnly);
                    if (evtxFiles.Length > 0)
                    {
                        // If it's a folder, update textBox2 with the folder path
                        textBox1.Text = itemPath;
                        textBox1.ForeColor = Color.Black;

                        // Set textBox4 to "MyCombinedOutput.csv" when it's a folder
                        textBox4.Text = "MyCombinedOutput.csv";

                        // Enable the parse button
                        button3.Enabled = true;
                    }
                    else
                    {
                        MessageBox.Show("The folder does not contain any .evtx files.", "Invalid Folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                }
                else
                {
                    MessageBox.Show("Only .evtx files or directories containing .evtx files are supported.", "Invalid File or Folder", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
        }


        private void button1_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Event Log Files (*.evtx)|*.evtx"; // Customize the filter as needed
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;

                // Update textBox1 with the full file path
                textBox1.Text = filePath;
                textBox1.ForeColor = Color.Black;

                // Set a default format (e.g., csv) if no selection has been made
                string selectedFormat = comboBox1.SelectedItem?.ToString()?.ToLower() ?? "csv";

                // Replace the file's extension with the selected format
                string fileNameWithSelectedExtension = Path.GetFileNameWithoutExtension(filePath) + "." + selectedFormat;

                // Update textBox4 with the modified filename
                textBox4.Text = fileNameWithSelectedExtension;
            }
        }




        private void textBox1_Enter(object sender, EventArgs e)
        {
            if (textBox1.Text == @"C:\Users\YourUsername\Documents\example.txt")
            {
                textBox1.Text = "";
                textBox1.ForeColor = Color.Black; // Change color to normal text color
            }
        }

        private void textBox1_Leave(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(textBox1.Text))
            {
                textBox1.Text = @"C:\Users\YourUsername\Documents\example.txt";
                textBox1.ForeColor = Color.Gray; // Change color to indicate placeholder
            }
        }

        private void button2_Click(object sender, EventArgs e)
        {
            // Create and configure the FolderBrowserDialog
            FolderBrowserDialog folderBrowserDialog = new FolderBrowserDialog();

            // Optional: Set a default folder path
            folderBrowserDialog.SelectedPath = @"C:\Users\YourUsername\Documents"; // Example path

            // Show the folder browser dialog
            if (folderBrowserDialog.ShowDialog() == DialogResult.OK)
            {
                string selectedFolderPath = folderBrowserDialog.SelectedPath;
                // Set the selected folder path into textBox2
                textBox2.Text = selectedFolderPath;
                textBox2.ForeColor = Color.Black;
            }

        }
        private void textBox2_Enter(object sender, EventArgs e)
        {
            // Check if the text is the placeholder
            if (textBox2.Text == @"C:\Users\YourUsername\Documents")
            {
                textBox2.Text = "";
                textBox2.ForeColor = Color.Black; // Change color to normal text color
            }
        }

        private void textBox2_Leave(object sender, EventArgs e)
        {
            // Check if the text is empty and set the placeholder again
            if (string.IsNullOrWhiteSpace(textBox2.Text))
            {
                textBox2.Text = @"C:\Users\YourUsername\Documents";
                textBox2.ForeColor = Color.Gray; // Change color to indicate placeholder
            }
        }

       
        private void comboBox1_SelectedIndexChanged(object sender, EventArgs e)
        {
            // Check if a file is already selected
            string filePath = textBox1.Text;
            if (!string.IsNullOrWhiteSpace(filePath) && File.Exists(filePath))
            {
                // Get the selected format from comboBox1
                string selectedFormat = comboBox1.SelectedItem?.ToString()?.ToLower();

                if (!string.IsNullOrWhiteSpace(selectedFormat))
                {
                    // Replace the file's extension with the selected format
                    string fileNameWithSelectedExtension = Path.GetFileNameWithoutExtension(filePath) + "." + selectedFormat;

                    // Update textBox4 with the modified filename
                    textBox4.Text = fileNameWithSelectedExtension;
                }
            }


        }

        private async void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // Get the input values from the text boxes
                string evtxFilePath = textBox1.Text;
                string outputDirectory = textBox2.Text;
                string outputFileName = textBox4.Text;

                // Get the selected format from comboBox1
                string selectedFormat = comboBox1.SelectedItem?.ToString()?.ToLower() ?? "csv";

                // Validate inputs
                if (string.IsNullOrWhiteSpace(evtxFilePath) &&
                    string.IsNullOrWhiteSpace(outputDirectory))
                {
                    MessageBox.Show("Please ensure all fields are filled in properly and a format is selected.");
                    return;
                }

                string arguments;

                // If a file is selected, use -f option
                if (File.Exists(evtxFilePath))
                {
                    // Ensure the file extension matches the selected format
                    string fileExtension = $".{selectedFormat.ToLower()}"; // e.g., .csv, .json, .xml
                    outputFileName = Path.GetFileNameWithoutExtension(outputFileName) + fileExtension;

                    arguments = $"/c EvtxECmd.exe -f \"{evtxFilePath}\" --{selectedFormat} \"{outputDirectory}\" --{selectedFormat}f \"{outputFileName}\"";
                }
                // If a folder is selected, use -d option
                else if (Directory.Exists(evtxFilePath))
                {
                    arguments = $"/c EvtxECmd.exe -d \"{evtxFilePath}\" --{selectedFormat} \"{outputDirectory}\" --{selectedFormat}f \"{outputFileName}\"";
                }
                else
                {
                    throw new InvalidOperationException("No valid file or directory selected.");
                }

                // Create and configure the process
                Process process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "cmd.exe",  // Command prompt
                        Arguments = arguments,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        UseShellExecute = false,
                        CreateNoWindow = true
                    }
                };

                // Start the process and read output asynchronously
                if (process.Start())
                {
                    string output = await process.StandardOutput.ReadToEndAsync();
                    string errorOutput = await process.StandardError.ReadToEndAsync();

                    // Display the output in textBox3
                    textBox3.Text = output;

                    // Show error output if any
                    if (!string.IsNullOrEmpty(errorOutput))
                    {
                        MessageBox.Show("Error: " + errorOutput);
                    }

                    process.WaitForExit();
                }
                else
                {
                    MessageBox.Show("The process did not start correctly.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error executing command: " + ex.Message);
            }
        }
        
       
        private void parseFolderToolStripMenuItem_Click(object sender, EventArgs e)
        {
            panel1.Controls.Clear();
            panel1.Controls.Add(fileparsing);
            fileparsing.Dock = DockStyle.Fill;

        }

        private void parseFileToolStripMenuItem_Click(object sender, EventArgs e)
        {
            Application.Restart();
        }
    }



}
