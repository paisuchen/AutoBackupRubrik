using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Refresh_Rubrik_Status.Extract_Data;
using Refresh_Rubrik_Status.Transform_Data;
using Refresh_Rubrik_Status.Package_Data;

namespace Refresh_Rubrik_Status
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

            Get_From_Rubrik rubrik = new Get_From_Rubrik();
            await rubrik.GetDataAsync();

            // Memanggil method dari class Read_List_DB_From_Json untuk membaca file JSON
            Read_List_DB_From_Json readList = new Read_List_DB_From_Json();
            readList.ReadJson();  // Memanggil method baru untuk membaca JSON
        }
    }
}
