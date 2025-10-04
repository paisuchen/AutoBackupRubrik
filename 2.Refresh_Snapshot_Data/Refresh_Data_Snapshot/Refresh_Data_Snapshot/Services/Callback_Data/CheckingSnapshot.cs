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
using Refresh_Data_Snapshot.Models;
using Refresh_Data_Snapshot.Services.Sending_Data;

namespace Refresh_Data_Snapshot.Services.Callback_Data
{
    internal class CheckingRealSnapshot
    {
        private readonly string connectionString =
            "Server=DESKTOP-31TB2CF;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";
            //"Server=172.18.36.191;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";

        public async Task GetTaskAsync()
        {
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;

            //Array Data
            var serverAreaList = new List<Tuple<string, string, string>>();
            var failedServers = new List<FailedConnection>();
            var backupNonPosisiList = new List<Tuple<string, string, string, string, string, string, string>>();
            var backupPosisiList = new List<Tuple<string, string, string, string, string, string, string>>();


            //Services
            var getDataSnaphot = new ProcessGetDataSnapshot();
            var updateDataSQL = new ProcessUpdateDataSnapshot();
            var insertFailedConnection = new ProcessBulkInsertFailedConnectServer();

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
                    string query = "SELECT np.SERVER_IP, np.RUBRIK_IP, listSql.AREA, np.HOST_ID, np.DATABASE_ID, np.DB_NAME, np.BACKUP_STATUS FROM dbo.LOG_BACKUP_NON_POSISI as np LEFT JOIN dbo.LIST_SQL_SERVER as listSql on np.SERVER_IP = listSql.SERVER_IP WHERE np.BACKUP_PERIODE = @backupDate AND np.BACKUP_STATUS IN ('NONE', 'IN PROGRESS')";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@backupDate", DateTime.Today);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                backupNonPosisiList.Add(Tuple.Create(
                                    reader["SERVER_IP"].ToString(),
                                    reader["RUBRIK_IP"].ToString(),
                                    reader["AREA"].ToString(),
                                    reader["HOST_ID"].ToString(),
                                    reader["DATABASE_ID"].ToString(),
                                    reader["DB_NAME"].ToString(),
                                    reader["BACKUP_STATUS"].ToString()
                                ));
                            }
                        }
                    }
                }

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT np.SERVER_IP, np.RUBRIK_IP, listSql.AREA, np.HOST_ID, np.DATABASE_ID, np.DB_NAME, np.BACKUP_STATUS FROM dbo.LOG_BACKUP_POSISI as np LEFT JOIN dbo.LIST_SQL_SERVER as listSql on np.SERVER_IP = listSql.SERVER_IP WHERE np.BACKUP_PERIODE = @backupDate AND np.BACKUP_STATUS IN ('NONE', 'IN PROGRESS')";
                    using (var command = new SqlCommand(query, connection))
                    {
                        command.Parameters.AddWithValue("@backupDate", DateTime.Today);

                        using (var reader = await command.ExecuteReaderAsync())
                        {
                            while (await reader.ReadAsync())
                            {
                                backupPosisiList.Add(Tuple.Create(
                                    reader["SERVER_IP"].ToString(),
                                    reader["RUBRIK_IP"].ToString(),
                                    reader["AREA"].ToString(),
                                    reader["HOST_ID"].ToString(),
                                    reader["DATABASE_ID"].ToString(),
                                    reader["DB_NAME"].ToString(),
                                    reader["BACKUP_STATUS"].ToString()
                                ));
                            }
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

                    var matchingNonPosisi = backupNonPosisiList.Where(s => s.Item3 == areaName);
                    var matchingPosisi = backupPosisiList.Where(s => s.Item3 == areaName);

                    foreach (var nonPosisi in matchingNonPosisi)
                    {
                        await semaphore.WaitAsync();

                        var task = Task.Run(async () =>
                        {
                            try
                            {
                                await getDataSnaphot.ProcessApiForServerAsync(
                                    client,
                                    nonPosisi.Item1,
                                    nonPosisi.Item2,
                                    nonPosisi.Item4,
                                    nonPosisi.Item5,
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

                    foreach (var posisi in matchingPosisi)
                    {
                        await semaphore.WaitAsync();

                        var task = Task.Run(async () =>
                        {
                            try
                            {
                                await getDataSnaphot.ProcessApiForServerAsync(
                                    client,
                                    posisi.Item1,
                                    posisi.Item2,
                                    posisi.Item4,
                                    posisi.Item5,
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
                var allDataNonPosisi = new List<Tuple<ItemSnapshot, string, string, string, string, string, string>>();
                var allDataPosisi = new List<Tuple<ItemSnapshot, string, string, string, string, string, string>>();

                string currentDate = DateTime.Now.ToString("yyyyMMdd");
                foreach (var posisi in backupPosisiList)
                {
                    string server_ip = posisi.Item1;
                    string rubrik_ip = posisi.Item2;
                    string host_id = posisi.Item4;
                    string databaseId = posisi.Item5;
                    string db_name = posisi.Item6;
                    string backup_status = posisi.Item7;

                    string cleaned = Regex.Replace(databaseId, "[:-]", "");
                    string filePath = @"C:\Backup_Data_ETL\Snapshot_Data\" + server_ip + "_" + currentDate + "_" + cleaned + ".txt";

                    if (File.Exists(filePath))
                    {
                        string jsonData = File.ReadAllText(filePath);
                        RootSnapshot root = JsonConvert.DeserializeObject<RootSnapshot>(jsonData);

                        Console.WriteLine("Membaca file: " + filePath);
                        if (root?.data == null || root.data.Count == 0)
                        {
                            Console.WriteLine($"Data snapshot kosong/null untuk DB: {databaseId}");
                            allDataPosisi.Add(new Tuple<ItemSnapshot, string, string, string, string, string, string>(null, server_ip, rubrik_ip, host_id, databaseId, db_name, backup_status));
                        }
                        else
                        {
                            var firstItem = root.data.FirstOrDefault();
                            allDataPosisi.Add(new Tuple<ItemSnapshot, string, string, string, string, string, string>(firstItem, server_ip, rubrik_ip, host_id, databaseId, db_name, backup_status));
                        }
                    }
                    else
                    {
                        Console.WriteLine("File tidak ditemukan: " + filePath);
                    }
                }

                foreach (var nonPosisi in backupNonPosisiList)
                {
                    string server_ip = nonPosisi.Item1;
                    string rubrik_ip = nonPosisi.Item2;
                    string host_id = nonPosisi.Item4;
                    string databaseId = nonPosisi.Item5;
                    string db_name = nonPosisi.Item6;
                    string backup_status = nonPosisi.Item7;

                    string cleaned = Regex.Replace(databaseId, "[:-]", "");
                    string filePath = @"C:\Backup_Data_ETL\Snapshot_Data\" + server_ip + "_" + currentDate + "_" + cleaned + ".txt";

                    if (File.Exists(filePath))
                    {
                        string jsonData = File.ReadAllText(filePath);
                        RootSnapshot root = JsonConvert.DeserializeObject<RootSnapshot>(jsonData);

                        Console.WriteLine("Membaca file: " + filePath);
                        if (root?.data == null || root.data.Count == 0)
                        {
                            Console.WriteLine($"Data snapshot kosong/null untuk DB: {databaseId}");
                            allDataNonPosisi.Add(new Tuple<ItemSnapshot, string, string, string, string, string, string>(null, server_ip, rubrik_ip, host_id, databaseId, db_name, backup_status));
                        }
                        else
                        {
                            var firstItem = root.data.FirstOrDefault();
                            allDataNonPosisi.Add(new Tuple<ItemSnapshot, string, string, string, string, string, string>(firstItem, server_ip, rubrik_ip, host_id, databaseId, db_name, backup_status));
                        }
                    }
                    else
                    {
                        Console.WriteLine("File tidak ditemukan: " + filePath);
                    }
                }

                updateDataSQL.UpdateData(allDataPosisi, "POSISI", connectionString);
                updateDataSQL.UpdateData(allDataNonPosisi, "NONPOSISI", connectionString);

            }
            catch (Exception ex)
            {
                Console.WriteLine("Error membaca JSON atau database: " + ex.Message);
            }

        }

    }
}
