using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.IO;
using Newtonsoft.Json;

namespace Refresh_Rubrik_Status.Transform_Data
{
    public class ServerItem
    {
        public string id { get; set; }
        public string name { get; set; }
        public string status { get; set; }
    }

    public class Root
    {
        public List<ServerItem> data { get; set; }
    }

    public class ServerArea
    {
        public string Name { get; set; }
        public string RootAddress { get; set; }
    }

    public class SqlServerInfo
    {
        public string ServerIp { get; set; }
        public string RubrikIp { get; set; }
        public string Area { get; set; }
    }

    internal class Read_List_DB_From_Json
    {
        private readonly string connectionString =
            "Server=DESKTOP-31TB2CF;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";
            //"Server=172.18.36.191;Database=Monitoring_Rubrik;User Id=edm_dba;Password=3dmP@ssw0rd;";

        public void ReadJson()
        {
            try
            {
                // Ganti tuple dengan class
                List<ServerArea> serverAreaList = new List<ServerArea>();
                List<SqlServerInfo> sqlServerList = new List<SqlServerInfo>();

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT name, root_address FROM dbo.Server_Area";
                    SqlCommand command = new SqlCommand(query, connection);
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        serverAreaList.Add(new ServerArea
                        {
                            Name = reader["name"].ToString(),
                            RootAddress = reader["root_address"].ToString()
                        });
                    }
                    reader.Close();
                }

                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string query = "SELECT server_ip, Rubrik_IP, Area FROM dbo.List_SQL_Server WHERE Rubrik_IP IS NOT NULL AND RUBRIK_IP != '-'";
                    SqlCommand command = new SqlCommand(query, connection);
                    SqlDataReader reader = command.ExecuteReader();

                    while (reader.Read())
                    {
                        sqlServerList.Add(new SqlServerInfo
                        {
                            ServerIp = reader["server_ip"].ToString(),
                            RubrikIp = reader["Rubrik_IP"].ToString(),
                            Area = reader["Area"].ToString()
                        });
                    }
                    reader.Close();
                }

                Console.WriteLine("Data List_SQL_Server yang Area sesuai dengan Server_Area:");

                foreach (var serverArea in serverAreaList)
                {
                    string areaName = serverArea.Name;
                    Console.WriteLine("\nServer Area: " + areaName);

                    List<ServerItem> rubrikDataList = new List<ServerItem>();
                    string currentDate = DateTime.Now.ToString("yyyyMMdd");
                    string filePath = string.Format("C:\\Backup_Data_ETL\\Host_Data\\{0}_{1}_{2}.txt",
                        serverArea.Name, serverArea.RootAddress, currentDate);

                    if (File.Exists(filePath))
                    {
                        string jsonContent = File.ReadAllText(filePath);
                        Root rootData = JsonConvert.DeserializeObject<Root>(jsonContent);

                        if (rootData != null && rootData.data != null)
                        {
                            rubrikDataList.AddRange(rootData.data);
                        }
                    }

                    foreach (var sqlServer in sqlServerList)
                    {
                        if (sqlServer.Area == areaName)
                        {
                            var rubrikData = rubrikDataList.Find(r => r.name == sqlServer.RubrikIp);

                            if (rubrikData != null)
                            {
                                Console.WriteLine("Server IP: {0}, Rubrik IP: {1}, Area: {2}, Status: {3}",
                                    sqlServer.ServerIp, sqlServer.RubrikIp, sqlServer.Area, rubrikData.status);

                                using (SqlConnection updateConn = new SqlConnection(connectionString))
                                {
                                    updateConn.Open();
                                    string updateQuery = @"UPDATE dbo.List_SQL_Server 
                                                          SET Rubrik_Status = @Status, Last_Check = GETDATE() 
                                                          WHERE Rubrik_IP = @RubrikIp AND Area = @Area";

                                    SqlCommand updateCmd = new SqlCommand(updateQuery, updateConn);
                                    updateCmd.Parameters.AddWithValue("@Status", rubrikData.status);
                                    updateCmd.Parameters.AddWithValue("@RubrikIp", sqlServer.RubrikIp);
                                    updateCmd.Parameters.AddWithValue("@Area", sqlServer.Area);
                                    updateCmd.ExecuteNonQuery();
                                }
                            }
                            else
                            {
                                Console.WriteLine("No matching Rubrik IP found for " + sqlServer.RubrikIp + " in JSON.");
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error membaca JSON atau database: " + ex.Message);
            }
        }
    }
}
