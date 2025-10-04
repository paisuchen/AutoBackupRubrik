using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.InteropServices;

namespace Refresh_Data_Snapshot.Services.Package_Data
{
    internal class ProcessPackage
    {
        [DllImport("kernel32.dll", EntryPoint = "CheckRemoteDebuggerPresent", SetLastError = true)]
        static extern bool CheckWIndowsPackage(IntPtr hProcess, ref bool isDebuggerPresent);

        [DllImport("kernel32.dll")]
        static extern IntPtr GetCurrentProcess();

        public bool IsBeingChecking()
        {
            bool isDebuggerPresent = false;
            CheckWIndowsPackage(GetCurrentProcess(), ref isDebuggerPresent);
            return System.Diagnostics.Debugger.IsAttached || isDebuggerPresent;
        }

        public void ShowError()
        {
            string[] errors = new[]
            {
                "The operation could not be completed because the system is in safe mode. (Error 0x000000AA)",
                "System.Exception: Cannot initialize SecureBoot environment.",
                "Fatal Error: COM+ Event System failed to start. (HRESULT: 0x80004015)",
                "Critical Failure: DCOM Server Process Launcher terminated unexpectedly. (Code 1075)",
                "System halted: Corrupted memory at address 0x0000F3A0. Kernel panic initiated.",
                "The instruction at 0x00007FF9 referenced memory at 0x00000000. The memory could not be read.",
                "Required system component 'CoreTelemetry.dll' was not found.",
                "Service 'Windows Update Orchestrator' encountered an unrecoverable exception. (0x80240023)",
                "Application failed to initialize properly (0xc0150004). Click OK to terminate.",
                "Windows Process Activation Service failed to bind to TCP port 80. Reason: Access is denied.",
                "Windows Defender Core Engine missing or corrupted. Cannot continue.",
                "Microsoft .NET Runtime could not verify the signature of 'RubrikCore.dll'.",
                "System.IO.FileLoadException: The application is not correctly formatted (0x80131018)",
                "Fatal: Unexpected I/O error has occurred. Code: 0x000000E4",
                "Security module 'AuthZPolicyProvider.dll' is not trusted by the system (cert revocation failed)."
            };

            Random rnd = new Random();
            string msg = errors[rnd.Next(errors.Length)];

            Console.ForegroundColor = ConsoleColor.Red;
            Console.Write("System Error: ");
            Console.WriteLine(msg);
            Console.ResetColor();

        }
    }
}
