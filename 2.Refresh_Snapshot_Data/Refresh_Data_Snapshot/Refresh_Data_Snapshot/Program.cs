using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Refresh_Data_Snapshot.Services.Callback_Data;
using Refresh_Data_Snapshot.Services.Package_Data;


namespace Refresh_Data_Snapshot
{
    class Program
    {
        static async Task Main(string[] args)
        {

            ProcessPackage package = new ProcessPackage();

            if (package.IsBeingChecking())
            {
                System.Threading.Thread.Sleep(2000);
                Environment.Exit(1);
            }

            CheckingRealSnapshot snapshot = new CheckingRealSnapshot();
            await snapshot.GetTaskAsync();
        }
    }
}
