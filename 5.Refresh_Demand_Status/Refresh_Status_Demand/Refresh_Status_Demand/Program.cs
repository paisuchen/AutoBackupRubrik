using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Refresh_Status_Demand.Services.Callback_Data;
using Refresh_Status_Demand.Services.Package_Data;
using System.Globalization;

namespace Refresh_Status_Demand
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

            CheckingMissedSnapshot takeDemand = new CheckingMissedSnapshot();
            await takeDemand.GetTaskAsync();
            Console.ReadLine();
        }
    }
}


// Copyright By Fajar Darussalam