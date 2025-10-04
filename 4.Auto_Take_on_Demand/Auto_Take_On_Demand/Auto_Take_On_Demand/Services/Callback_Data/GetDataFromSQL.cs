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
using Auto_Take_On_Demand.Models;
using Auto_Take_On_Demand.Services.Callback_Data;
using Auto_Take_On_Demand.Services.Sending_Data;

namespace Auto_Take_On_Demand.Services.Callback_Data
{
    internal class GetDataFromSQL
    {
        private readonly string connectionString =
            "Server=DESKTOP-31TB2CF;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";
            //"Server=172.18.36.191;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";

        public async Task GetTaskAsync()
        {
            ServicePointManager.ServerCertificateValidationCallback += (sender, cert, chain, sslPolicyErrors) => true;

            //Array Data
            var serverAreaList = new List<Tuple<string, string, string, string>>();
            var failedServers = new List<FailedConnection>();
            var successConnection = new List<SuccessConnection>();
            var backupNonPosisiList = new List<Tuple<string, string, string, string, string, string>>();
            var backupPosisiList = new List<Tuple<string, string, string, string, string, string>>();


            //Services
            var requestCommand = new RequestCommand();
            var updateDataSQL = new UpdateStatusDemandSQL();
            var insertFailedConnection = new ProcessBulkInsertFailedConnection();

            try
            {
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT name, root_address, token, SLA_ID FROM dbo.Server_Area";
                    using (var command = new SqlCommand(query, connection))
                    using (var reader = await command.ExecuteReaderAsync())
                    {
                        while (await reader.ReadAsync())
                        {
                            serverAreaList.Add(Tuple.Create(
                                reader["name"].ToString(),
                                reader["root_address"].ToString(),
                                reader["token"].ToString(),
                                reader["SLA_ID"].ToString()
                            ));
                        }
                    }
                }

                Console.WriteLine("Step 1" + serverAreaList.Count);

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT np.SERVER_IP, np.RUBRIK_IP, listSql.AREA, np.HOST_ID, np.DATABASE_ID, np.DB_NAME FROM dbo.LOG_BACKUP_NON_POSISI as np LEFT JOIN dbo.LIST_SQL_SERVER as listSql on np.SERVER_IP = listSql.SERVER_IP WHERE np.BACKUP_PERIODE = @backupDate AND np.BACKUP_STATUS = 'NONE'";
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
                                    reader["DB_NAME"].ToString()
                                ));
                            }
                        }
                    }
                }

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    await connection.OpenAsync();
                    string query = "SELECT np.SERVER_IP, np.RUBRIK_IP, listSql.AREA, np.HOST_ID, np.DATABASE_ID, np.DB_NAME FROM dbo.LOG_BACKUP_POSISI as np LEFT JOIN dbo.LIST_SQL_SERVER as listSql on np.SERVER_IP = listSql.SERVER_IP WHERE np.BACKUP_PERIODE = @backupDate AND np.BACKUP_STATUS = 'NONE'";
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
                                    reader["DB_NAME"].ToString()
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
                    string slaId = serverArea.Item4;

                    var matchingNonPosisi = backupNonPosisiList.Where(s => s.Item3 == areaName);
                    var matchingPosisi = backupPosisiList.Where(s => s.Item3 == areaName);

                    foreach (var nonPosisi in matchingNonPosisi)
                    {
                        string serverIp = nonPosisi.Item1;
                        string rubrikIp = nonPosisi.Item2;
                        string hostId = nonPosisi.Item4;
                        string databaseId = nonPosisi.Item5;
                        string type = "NONPOSISI";
                        await semaphore.WaitAsync();

                        var task = Task.Run(async () =>
                        {
                            try
                            {
                                await requestCommand.ProcessApiForServerAsync(
                                    client, 
                                    serverIp,
                                    rubrikIp,
                                    hostId,
                                    databaseId,
                                    slaId,
                                    areaToken,
                                    areaAddress,
                                    failedServers,
                                    successConnection,
                                    type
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
                        string serverIp = posisi.Item1;
                        string rubrikIp = posisi.Item2;
                        string hostId = posisi.Item4;
                        string databaseId = posisi.Item5;
                        string type = "POSISI";
                        await semaphore.WaitAsync();

                        var task = Task.Run(async () =>
                        {
                            try
                            {
                                await requestCommand.ProcessApiForServerAsync(
                                    client,
                                    serverIp,
                                    rubrikIp,
                                    hostId,
                                    databaseId,
                                    slaId,
                                    areaToken,
                                    areaAddress,
                                    failedServers,
                                    successConnection,
                                    type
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
                
                updateDataSQL.BulkInsertSuccessServersAsync(successConnection, connectionString);

                await insertFailedConnection.BulkInsertFailedServersAsync(failedServers, connectionString);

            }
            catch (Exception ex)
            {
                Console.WriteLine("Terjadi error di GetDataAsync: " + ex.Message);
            }

        }
    }
}
