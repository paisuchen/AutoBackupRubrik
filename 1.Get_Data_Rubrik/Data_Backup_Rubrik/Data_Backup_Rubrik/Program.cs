using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Data_Backup_Rubrik.Services.Callback_Data;
using Data_Backup_Rubrik.Services.Package_Data;

namespace Data_Backup_Rubrik
{
    class Program
    {
        static async Task Main(string[] args)
        {
            GetDataFromRubrik rubrik = new GetDataFromRubrik();
            ProcessPackage package = new ProcessPackage();

            if (package.IsBeingChecking())
            {
                System.Threading.Thread.Sleep(2000);
                Environment.Exit(1);
            }

            await rubrik.GetDataAsync();
        }

    }
}



//Versi 2019
//Copyright By Fajar Darussalam