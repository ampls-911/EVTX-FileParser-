using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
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
            openFileDialog.Filter = "All Files (*.*)|*.*"; // You can customize the filter
            if (openFileDialog.ShowDialog() == DialogResult.OK)
            {
                string filePath = openFileDialog.FileName;
                // Do something with the selected file path
                textBox1.Text = filePath;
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
    }



}
