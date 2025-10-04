using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using Newtonsoft.Json;
using System.Linq;
using System.Globalization;
using Data_Backup_Rubrik.Models;
using Data_Backup_Rubrik.Services.Sending_Data;
using Data_Backup_Rubrik.Services.Callback_Data;

namespace Data_Backup_Rubrik.Services.Callback_Data
{
    internal class GetDataFromRubrik
    {
        private readonly string connectionString =
            "Server=DESKTOP-31TB2CF;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";
            //"Server=172.18.36.191;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";

        public async Task GetDataAsync()
        {
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;

            var serverAreaList = new List<Tuple<string, string, string>>();
            var sqlServerList = new List<Tuple<string, string, string, string, string>>();
            var failedServers = new List<FailedConnection>();

            var getDataInstance = new ProcessGetDataInstance();
            var insertDataSQL = new ProcessBulkInsertDataSQL();
            var insertFailedConnection = new ProcessBulkInsertFailedConnection();

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT name, root_address, token FROM dbo.Server_Area";
                    using (var command = new SqlCommand(query, connection))
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            serverAreaList.Add(Tuple.Create(
                                reader["name"].ToString(),
                                reader["root_address"].ToString(),
                                reader["token"].ToString()
                            ));
                        }
                    }
                }

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT Server_IP, Rubrik_IP, Area, Host_ID, Instance_ID FROM dbo.List_SQL_Server WHERE Backup_DB = 'INCLUDE'";
                    using (var command = new SqlCommand(query, connection))
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            sqlServerList.Add(Tuple.Create(
                                reader["Server_IP"].ToString(),
                                reader["Rubrik_IP"].ToString(),
                                reader["Area"].ToString(),
                                reader["Host_ID"].ToString(),
                                reader["Instance_ID"].ToString()
                            ));
                        }
                    }
                }

                Console.WriteLine("Memulai pemrosesan API secara paralel...");

                var semaphore = new SemaphoreSlim(10);
                var tasks = new List<Task>();

                var handler = new HttpClientHandler();
                var client = new HttpClient(handler);

                foreach (var serverArea in serverAreaList)
                {
                    string areaName = serverArea.Item1;
                    string areaAddress = serverArea.Item2;
                    string areaToken = serverArea.Item3;

                    var matchingSqlServers = sqlServerList.Where(s => s.Item3 == areaName);

                    foreach (var sqlServer in matchingSqlServers)
                    {
                        await semaphore.WaitAsync();

                        var task = Task.Run(async () =>
                        {
                            try
                            {
                                await getDataInstance.ProcessApiForServerAsync(
                                    client,
                                    sqlServer.Item1,
                                    sqlServer.Item2,
                                    sqlServer.Item4,
                                    sqlServer.Item5,
                                    areaToken,
                                    areaAddress,
                                    failedServers
                                );
                            }
                            finally
                            {
                                semaphore.Release();
                            }
                        });

                        tasks.Add(task);
                    }
                }

                await Task.WhenAll(tasks);

                Console.WriteLine("Semua permintaan API selesai diproses.");

                await insertFailedConnection.BulkInsertFailedServersAsync(failedServers, connectionString);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Terjadi error di GetDataAsync: " + ex.Message);
            }

            try
            {

                var allData = new List<Tuple<ItemDatabase, string, string, string, string>>();

                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                foreach (var data in sqlServerList)
                {
                    string server_ip = data.Item1;
                    string rubrik_ip = data.Item2;
                    string host_id = data.Item4;
                    string instance_id = data.Item5;

                    string cleaned = Regex.Replace(instance_id, "[:-]", "");
                    string filePath = @"C:\Backup_Data_ETL\Instance_Data\" + server_ip + "_" + currentDate + "_" + cleaned + ".txt";

                    if (File.Exists(filePath))
                    {
                        string jsonData = File.ReadAllText(filePath);
                        RootDatabase root = JsonConvert.DeserializeObject<RootDatabase>(jsonData);

                        Console.WriteLine("Membaca file: " + filePath);
                        foreach (var item in root.data)
                        {
                            allData.Add(new Tuple<ItemDatabase, string, string, string, string>(item, server_ip, rubrik_ip, host_id, instance_id));
                        }
                    }
                    else
                    {
                        Console.WriteLine("File tidak ditemukan: " + filePath);
                    }
                }

                var posisiData = new List<Tuple<ItemDatabase, string, string, string, string>>();
                var nonPosisiData = new List<Tuple<ItemDatabase, string, string, string, string>>();

                foreach (var t in allData)
                {
                    if (IsPosisiDatabase(t.Item1.name))
                        posisiData.Add(t);
                    else
                        nonPosisiData.Add(t);
                }

                insertDataSQL.InsertData(posisiData, "POSISI", connectionString);
                insertDataSQL.InsertData(nonPosisiData, "NONPOSISI", connectionString);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error membaca JSON atau database: " + ex.Message);
            }
        }

        private bool IsPosisiDatabase(string dbName)
        {
            dbName = dbName.ToUpper();

            // 1. Jika mengandung 'EOM' di mana saja
            if (dbName.Contains("EOM"))
                return true;

            // 2. Jika di akhir nama terdapat pola YYYYMMDD
            if (Regex.IsMatch(dbName, @"(10|11|12|13|14|15|16|17|18|19|20|21|22|23)\d{6}$")) // contoh: 20240630 akhir nama
                return true;

            // 3. Jika di akhir nama terdapat pola YYYYMM
            if (Regex.IsMatch(dbName, @"(10|11|12|13|14|15|16|17|18|19|20|21|22|23)\d{4}$")) // contoh: 202406 akhir nama
                return true;

            // 4. Selain itu (termasuk jika hanya tahun saja), bukan posisi
            return false;
        }
    }

}



//Versi 2019
//Copyright By Fajar Darussalam