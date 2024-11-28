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
        public Form1()
        {
            InitializeComponent();
            this.AllowDrop = true; // Enable drag and drop for the form

            // Subscribe to DragEnter and DragDrop events
            this.DragEnter += Form1_DragEnter;
            this.DragDrop += Form1_DragDrop;
        }
        private void Form1_DragEnter(object sender, DragEventArgs e)
        {
            // Check if the data being dragged is a file
            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
                if (files != null && files.Length > 0 && Path.GetExtension(files[0]).ToLower() == ".evtx")
                {
                    e.Effect = DragDropEffects.Copy; // Allow the drop
                }
                else
                {
                    e.Effect = DragDropEffects.None; // Disallow if not .evtx
                }
            }
            else
            {
                e.Effect = DragDropEffects.None; // Disallow if not a file
            }
        }

        private void Form1_DragDrop(object sender, DragEventArgs e)
        {
            // Get the file paths from the drag data
            string[] files = (string[])e.Data.GetData(DataFormats.FileDrop);
            if (files != null && files.Length > 0)
            {
                string filePath = files[0];

                // Check if the file has a .evtx extension
                if (Path.GetExtension(filePath).ToLower() == ".evtx")
                {
                    // Update textBox1 with the file path
                    textBox1.Text = filePath;
                    textBox1.ForeColor = Color.Black;

                    // Update textBox4 with the selected format extension
                    string selectedFormat = comboBox1.SelectedItem?.ToString()?.ToLower() ?? "csv";
                    string fileNameWithSelectedExtension = Path.GetFileNameWithoutExtension(filePath) + "." + selectedFormat;
                    textBox4.Text = fileNameWithSelectedExtension;
                }
                else
                {
                    MessageBox.Show("Only .evtx files are supported.", "Invalid File", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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

        /*private void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // Create a new process to run the cmd command
                Process process = new Process();
                process.StartInfo.FileName = "cmd.exe";  // Command prompt
                process.StartInfo.Arguments = "\"EvtxECmd.exe\" -f \"Security.evtx\" --csv \"C:\\Users\\garaa\\source\\repos\\FileParser_v0.1\\FileParser_v0.1\\bin\\Debug\\Security.csv\" --csvf \"Security.csv\"";

                process.StartInfo.RedirectStandardOutput = true;  // Redirect output to be read
                process.StartInfo.UseShellExecute = false;  // Do not use the shell to execute
                process.StartInfo.CreateNoWindow = true;  // Do not show the command window

                // Start the process
                process.Start();

                // Read the output from the command
                string output = process.StandardOutput.ReadToEnd();

                // Optionally, show the output in a message box or a text box
               
                textBox3.Text = output;

                // Wait for the process to exit
                process.WaitForExit();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error executing command: " + ex.Message);
            }
        }*/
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
                string selectedFormat = comboBox1.SelectedItem?.ToString();

                // Validate inputs
                if (string.IsNullOrWhiteSpace(evtxFilePath) ||
                    string.IsNullOrWhiteSpace(outputDirectory) ||
                    string.IsNullOrWhiteSpace(outputFileName) ||
                    string.IsNullOrWhiteSpace(selectedFormat))
                {
                    MessageBox.Show("Please ensure all fields are filled in properly and a format is selected.");
                    return;
                }

                // Ensure the file extension matches the selected format
                string fileExtension = $".{selectedFormat.ToLower()}"; // e.g., .csv, .json, .xml
                outputFileName = Path.GetFileNameWithoutExtension(outputFileName) + fileExtension;

                // Adjust the command based on the selected format
                string arguments;
                if (selectedFormat.ToLower() == "csv")
                {
                    arguments = $"/c EvtxECmd.exe -f \"{evtxFilePath}\" --csv \"{outputDirectory}\" --csvf \"{outputFileName}\"";
                }
                else if (selectedFormat.ToLower() == "json")
                {
                    arguments = $"/c EvtxECmd.exe -f \"{evtxFilePath}\" --json \"{outputDirectory}\" --jsonf \"{outputFileName}\"";
                }
                else if (selectedFormat.ToLower() == "xml")
                {
                    arguments = $"/c EvtxECmd.exe -f \"{evtxFilePath}\" --xml \"{outputDirectory}\" --xmlf \"{outputFileName}\"";
                }
                else
                {
                    throw new InvalidOperationException("Unsupported format selected.");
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





    }



}
