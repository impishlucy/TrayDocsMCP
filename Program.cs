using System.Diagnostics;
using System.Runtime.InteropServices;

namespace DocsMCP
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new TrayApplicationContext());
        }
    }

    public class TrayApplicationContext : ApplicationContext
    {
        private NotifyIcon trayIcon;
        private Process bunProcess;

        // Native Windows APIs required to send a true Ctrl+C to a hidden process
        [DllImport("kernel32.dll", SetLastError = true)]
        static extern bool AttachConsole(uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
        static extern bool FreeConsole();

        [DllImport("kernel32.dll")]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool GenerateConsoleCtrlEvent(uint dwCtrlEvent, uint dwProcessGroupId);

        [DllImport("kernel32.dll")]
        static extern bool SetConsoleCtrlHandler(IntPtr HandlerRoutine, bool Add);

        public TrayApplicationContext()
        {
            // Initialize the Tray Icon
            trayIcon = new NotifyIcon()
            {
                Icon = SystemIcons.Application,
                ContextMenuStrip = new ContextMenuStrip(),
                Visible = true,
                Text = "Docs MCP Server"
            };

            var openWebUIItem = new ToolStripMenuItem("Open WebUI", null, OpenWebUI);
            trayIcon.ContextMenuStrip.Items.Add(openWebUIItem);

            var exitItem = new ToolStripMenuItem("Exit", null, ExitApp);
            trayIcon.ContextMenuStrip.Items.Add(exitItem);

            // Start the background server
            StartServer();
        }

        private void StartServer()
        {
            try
            {
                bunProcess = new Process();
                bunProcess.StartInfo.FileName = @"C:\Users\pulze\.bun\bin\bunx.exe";
                bunProcess.StartInfo.Arguments = "@arabold/docs-mcp-server";
                bunProcess.StartInfo.WorkingDirectory = @"C:\Users\pulze\.bun\bin";

                // UseShellExecute = false ensures the process is a direct child in Task Manager
                bunProcess.StartInfo.UseShellExecute = false;
                bunProcess.StartInfo.CreateNoWindow = true;

                bunProcess.Start();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to start the Bun server: " + ex.Message);
                ExitApp();
            }
        }

        private void OpenWebUI(object sender, EventArgs e)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "http://localhost:6280/",
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not open the browser: " + ex.Message);
            }
        }

        private void ExitApp()
        {
            trayIcon.Visible = false;
            StopServerGracefully();
            Application.Exit();
        }

        private void ExitApp(object sender, EventArgs e)
        {
            trayIcon.Visible = false;
            StopServerGracefully();
            Application.Exit();
        }

        private void StopServerGracefully()
        {
            if (bunProcess != null && !bunProcess.HasExited)
            {
                // Step 1: Attempt graceful shutdown via Ctrl+C
                if (AttachConsole((uint)bunProcess.Id))
                {
                    // Disable Ctrl+C handling for our C# app so we don't kill ourselves prematurely
                    SetConsoleCtrlHandler(IntPtr.Zero, true);

                    // Send the Ctrl+C signal (0 = CTRL_C_EVENT)
                    GenerateConsoleCtrlEvent(0, 0);

                    // Give the node/bun process up to 3 seconds to clean up and exit
                    bunProcess.WaitForExit(3000);

                    // Restore original state
                    SetConsoleCtrlHandler(IntPtr.Zero, false);
                    FreeConsole();
                }

                // Step 2: Force kill if the process ignored Ctrl+C or froze
                if (!bunProcess.HasExited)
                {
                    bunProcess.Kill();
                }

                bunProcess.Dispose();
            }
        }
    }
}