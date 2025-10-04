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

namespace Refresh_Rubrik_Status.Extract_Data
{
    internal class Get_From_Rubrik
    {
        private readonly string connectionString =
            "Server=DESKTOP-31TB2CF;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";
            //"Server=172.18.36.191;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";

        public async Task GetDataAsync()
        {
            ServicePointManager.ServerCertificateValidationCallback = delegate { return true; };

            var failedServers = new List<FailedServer>();
            var tasks = new List<Task>();
            var semaphore = new SemaphoreSlim(10); // Maksimum 10 permintaan paralel

            var serverAreaList = new List<Tuple<string, string, string, string>>(); // name, rootAddress, token, note

            // Ambil data dari DB
            using (var connection = new SqlConnection(connectionString))
            using (var command = new SqlCommand("SELECT name, root_address, token, note FROM dbo.Server_Area", connection))
            {
                try
                {
                    connection.Open();
                    using (var reader = command.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            serverAreaList.Add(Tuple.Create(
                                reader["name"].ToString(),
                                reader["root_address"].ToString(),
                                reader["token"].ToString(),
                                reader["note"].ToString()
                            ));
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Error saat mengakses database: " + ex.Message);
                    return;
                }
            }

            Console.WriteLine("Memulai pemrosesan API secara paralel...");

            using (var client = new HttpClient())
            {
                foreach (var area in serverAreaList)
                {
                    await semaphore.WaitAsync();

                    tasks.Add(Task.Run(async () =>
                    {
                        try
                        {
                            string name = area.Item1;
                            string rootAddress = area.Item2;
                            string token = area.Item3;
                            string note = area.Item4;

                            string currentDate = DateTime.Now.ToString("yyyyMMdd");
                            string safeRoot = Regex.Replace(rootAddress, "[^a-zA-Z0-9.-]", "_");
                            string filePath = $@"C:\Backup_Data_ETL\Host_Data\{name}_{safeRoot}_{currentDate}.txt";

                            await ProcessApiForServerAsync(name, rootAddress, filePath, failedServers, token, note, client);
                        }
                        finally
                        {
                            semaphore.Release();
                        }
                    }));
                }

                await Task.WhenAll(tasks);
            }

            Console.WriteLine("Semua permintaan API selesai diproses.");
            BulkInsertFailedServers(failedServers);
            Console.WriteLine("Koneksi ke database berhasil ditutup.");
        }

        private async Task ProcessApiForServerAsync(string name, string rootAddress, string filePath, List<FailedServer> failedServers, string token, string note, HttpClient client)
        {
            string apiUrl = $"https://{rootAddress}/api/v1/host";

            var request = new HttpRequestMessage(HttpMethod.Get, apiUrl);
            request.Headers.Add("Authorization", "Bearer " + token);

            try
            {
                var response = await client.SendAsync(request);
                response.EnsureSuccessStatusCode();
                var responseData = await response.Content.ReadAsStringAsync();

                var formattedJson = JsonConvert.SerializeObject(
                    JsonConvert.DeserializeObject(responseData),
                    Formatting.Indented
                );

                File.WriteAllText(filePath, formattedJson);
                Console.WriteLine($"[OK] {name} - response berhasil disimpan ke file.");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[FAILED] {name} - {ex.Message}");
                lock (failedServers)
                {
                    failedServers.Add(new FailedServer
                    {
                        ServerIp = rootAddress,
                        RubrikIp = rootAddress,
                        HostId = name,
                        InstanceId = "-",
                        Date = DateTime.Now,
                        Note = ex.Message
                    });
                }
            }
        }

        private void BulkInsertFailedServers(List<FailedServer> failedServers)
        {
            if (failedServers.Count == 0) return;

            using (var connection = new SqlConnection(connectionString))
            {
                string insertQuery = "INSERT INTO Failed_Connection (Server_IP, Rubrik_IP, Host_ID, Instance_ID, Date, Note) " +
                                     "VALUES (@ServerIp, @RubrikIp, @HostId, @InstanceId, @Date, @Note)";

                connection.Open();
                var transaction = connection.BeginTransaction();

                try
                {
                    foreach (var server in failedServers)
                    {
                        using (var insertCommand = new SqlCommand(insertQuery, connection, transaction))
                        {
                            insertCommand.Parameters.AddWithValue("@ServerIp", server.ServerIp);
                            insertCommand.Parameters.AddWithValue("@RubrikIp", server.RubrikIp);
                            insertCommand.Parameters.AddWithValue("@HostId", server.HostId);
                            insertCommand.Parameters.AddWithValue("@InstanceId", server.InstanceId);
                            insertCommand.Parameters.AddWithValue("@Date", server.Date);
                            insertCommand.Parameters.AddWithValue("@Note", server.Note);

                            insertCommand.ExecuteNonQuery();
                        }
                    }

                    transaction.Commit();
                    Console.WriteLine("Semua data server yang gagal berhasil diinsert ke tabel Failed_Connection.");
                }
                catch (Exception ex)
                {
                    transaction.Rollback();
                    Console.WriteLine("Gagal melakukan bulk insert ke tabel Failed_Connection: " + ex.Message);
                }
            }
        }
    }

    public class FailedServer
    {
        public string ServerIp { get; set; }
        public string RubrikIp { get; set; }
        public string HostId { get; set; }
        public string InstanceId { get; set; }
        public DateTime Date { get; set; }
        public string Note { get; set; }
    }
}
