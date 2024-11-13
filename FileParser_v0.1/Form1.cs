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
        }

        private void button1_Click(object sender, EventArgs e)
        {
            OpenFileDialog openFileDialog = new OpenFileDialog();
            openFileDialog.Filter = "Event Log Files (*.evtx)|*.evtx"; // You can customize the filter
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;

                // Replace the file's extension with ".csv"
                string fileNameWithCsvExtension = Path.GetFileNameWithoutExtension(filePath) + ".csv";

                // Update textBox1 with the full file path and textBox4 with the modified filename
                textBox1.Text = filePath;
                textBox4.Text = fileNameWithCsvExtension;
                textBox1.ForeColor = Color.Black;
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
            if (textBox2.Text == @"C:\Users\YourUsername\Documents\example_folder")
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
                textBox2.Text = @"C:\Users\YourUsername\Documents\example_folder";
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
        private async void button3_Click(object sender, EventArgs e)
        {
            try
            {
                // Get the input values from the text boxes
                string evtxFilePath = textBox1.Text;
                string outputDirectory = textBox2.Text;
                string outputFileName = textBox4.Text;

                // Validate inputs
                if (string.IsNullOrWhiteSpace(evtxFilePath) || string.IsNullOrWhiteSpace(outputDirectory) || string.IsNullOrWhiteSpace(outputFileName))
                {
                    MessageBox.Show("Please ensure all fields are filled in properly.");
                    return;
                }

                // Create a new process
                Process process = new Process();
                process.StartInfo.FileName = "cmd.exe";  // Command prompt
                process.StartInfo.Arguments = $"/c EvtxECmd.exe -f \"{evtxFilePath}\" --csv \"{outputDirectory}\" --csvf \"{outputFileName}\"";
                process.StartInfo.RedirectStandardOutput = true;
                process.StartInfo.RedirectStandardError = true;
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;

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
