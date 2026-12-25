using System;
using System.IO;
using System.Text;
using System.Windows.Forms;

class KeyProbe
{
    [STAThread]
    static void Main(string[] args)
    {
        string outFile = args.Length > 0 ? args[0] : "keys.txt";
        Application.EnableVisualStyles();
        Form form = new Form();
        form.Text = "PCDECK_KEY_PROBE";
        form.Width = 360;
        form.Height = 160;
        form.StartPosition = FormStartPosition.CenterScreen;
        form.KeyPreview = true;
        form.TopMost = true;
        form.KeyDown += delegate(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.Menu || e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin)
                return;
            string line = e.KeyCode.ToString() + "|ctrl=" + e.Control + "|shift=" + e.Shift + "|alt=" + e.Alt;
            File.AppendAllText(outFile, line + Environment.NewLine, Encoding.UTF8);
        };
        Timer timer = new Timer();
        timer.Interval = 25000;
        timer.Tick += delegate { form.Close(); };
        timer.Start();
        Application.Run(form);
    }
}
