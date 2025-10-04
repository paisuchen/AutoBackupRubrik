using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.IO;
using Auto_Take_On_Demand.Models;
using Newtonsoft.Json;
using System.Text.RegularExpressions;


namespace Auto_Take_On_Demand.Services.Callback_Data
{
    internal class RequestCommand
    {
        public async Task ProcessApiForServerAsync(
            HttpClient client,
            string serverIp,
            string rubrikIp,
            string hostId,
            string databaseId,
            string slaId, 
            string token,
            string rootAddress,
            List<FailedConnection> failedServers,
            List<SuccessConnection> successBackup,
            string type)
        {
            string apiUrl = $"https://{rootAddress}/api/v1/mssql/db/{databaseId}/snapshot";

            var requestBody = new Dictionary<string, object>
            {
                { "slaId", slaId },
                { "forceFullSnapshot", true }
            };


            var jsonBody = JsonConvert.SerializeObject(requestBody);
            var request = new HttpRequestMessage(HttpMethod.Post, apiUrl)
            {
                Content = new StringContent(jsonBody, Encoding.UTF8, "application/json")
            };

            request.Headers.Add("Authorization", "Bearer " + token);

            try
            {
                var response = await client.SendAsync(request);
                string responseContent = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    var snapshotResponse = JsonConvert.DeserializeObject<SnapshotResponse>(responseContent);

                    Console.WriteLine("Test" + response.IsSuccessStatusCode.ToString());
                    lock (successBackup)
                    {
                        successBackup.Add(new SuccessConnection
                        {
                            DemandId = snapshotResponse.Id,
                            DatabaseId = databaseId,
                            BackupPeriode = DateTime.Today,
                            Status = "IN PROGRESS",
                            Type = type
                        });
                    }
                }
                else
                {
                    throw new Exception($"API returned status code: {(int)response.StatusCode} - {responseContent}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[ERROR] TOD API gagal untuk server : {ex.Message}");
                lock (failedServers)
                {
                    failedServers.Add(new FailedConnection
                    {
                        ServerIp = serverIp,
                        RubrikIp = rubrikIp,
                        HostId = hostId,
                        InstanceId = databaseId,
                        Date = DateTime.Now,
                        Note = "Request Backup Failed : " + ex.Message
                    });
                }
            }
        }
    }
}
