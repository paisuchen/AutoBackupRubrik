using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.IO;
using Refresh_Data_Snapshot.Models;


namespace Refresh_Data_Snapshot.Services.Callback_Data
{
    internal class ProcessGetDataSnapshot
    {
        public async Task ProcessApiForServerAsync(
            HttpClient client,
            string serverIp,
            string rubrikIp,
            string hostId,
            string databaseId,
            string token,
            string rootAddress,
            List<FailedConnection> failedServers)
        {

            DateTime nowUtc = DateTime.UtcNow;
            DateTime startUtc = nowUtc.Date.AddDays(-2).AddHours(15).AddMinutes(59).AddSeconds(59);
            DateTime endUtc = nowUtc.Date.AddHours(16);

            string start_time = startUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");
            string end_time = endUtc.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");

            string apiUrl = $"https://{rootAddress}/api/v1/mssql/db/{databaseId}/snapshot?after_time={start_time}&before_time={end_time}";
            string currentDate = DateTime.Now.ToString("yyyyMMdd");
            string cleaned = Regex.Replace(databaseId, "[:-]", "");
            string filePath = $@"C:\Backup_Data_ETL\Snapshot_Data\{serverIp}_{currentDate}_{cleaned}.txt";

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
                Console.WriteLine($"Response dari API berhasil disimpan ke file: {filePath}");
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error API untuk server IP {serverIp}: {ex.Message}");
                lock (failedServers)
                {
                    failedServers.Add(new FailedConnection
                    {
                        ServerIp = serverIp,
                        RubrikIp = rubrikIp,
                        HostId = hostId,
                        InstanceId = databaseId,
                        Date = DateTime.Now,
                        Note = ex.Message
                    });
                }
            }
        }
    }
}
