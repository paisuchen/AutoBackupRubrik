using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Auto_Take_On_Demand.Services.Callback_Data;
using Auto_Take_On_Demand.Services.Package_Data;

namespace Auto_Take_On_Demand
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

            GetDataFromSQL takeDemand = new GetDataFromSQL();
            await takeDemand.GetTaskAsync();

        }
    }
}


// Copyright By Mochammad Fajar Darussalam