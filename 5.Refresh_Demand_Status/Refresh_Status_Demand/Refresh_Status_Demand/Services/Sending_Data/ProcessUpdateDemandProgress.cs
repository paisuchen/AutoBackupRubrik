using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Refresh_Status_Demand.Models;

namespace Refresh_Status_Demand.Services.Sending_Data
{
    internal class ProcessUpdateDemandProgress
    {
        public void UpdateData(List<Tuple<MissedSnapshot, string, string, string, string, string, string>> dataList, string type, string connectionString)
        {

            string tableName = type == "POSISI" ? "Log_BACKUP_POSISI" : "Log_BACKUP_NON_POSISI";

            foreach (var item in dataList)
            {
                string server_ip = item.Item2;
                string rubrik_ip = item.Item3;
                string host_id = item.Item4;
                string databaseId = item.Item5;
                string demand_time = item.Item6; 
                string backup_status = item.Item7;

                if (item.Item1 == null)
                {
                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        string updateQuery = @"
                            UPDATE " + tableName + @"
                            SET 
                                Last_Check = @Last_Check
                            WHERE 
                                Database_ID = @Database_ID AND
                                BACKUP_PERIODE = @Backup_Periode ;";

                        SqlCommand cmd = new SqlCommand(updateQuery, connection);
                        cmd.Parameters.AddWithValue("@Database_ID", item.Item5);
                        cmd.Parameters.AddWithValue("@Backup_Periode", DateTime.Today);
                        cmd.Parameters.AddWithValue("@Last_Check", DateTime.Now);
                        cmd.ExecuteNonQuery();
                    }

                }
                else
                {
                    string backupStatus = item.Item1.status;

                    if (backupStatus == "FAILED")
                    {
                        backupStatus = "NONE";
                    }else if (backupStatus == "SUCCESS")
                    {
                        backupStatus = "DONE";
                    }
                    else
                    {
                        backupStatus = "IN PROGRESS";
                    }


                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        string updateQuery = @"
                            UPDATE " + tableName + @"
                            SET 
                                Last_Check = @Last_Check,
                                Backup_Status = @Backup_Status
                            WHERE 
                                Database_ID = @Database_ID AND
                                BACKUP_PERIODE = @Backup_Periode ;";

                        SqlCommand cmd = new SqlCommand(updateQuery, connection);
                        cmd.Parameters.AddWithValue("@Database_ID", item.Item5);
                        cmd.Parameters.AddWithValue("@Backup_Periode", DateTime.Today);
                        cmd.Parameters.AddWithValue("@Last_Check", DateTime.Now);
                        cmd.Parameters.AddWithValue("@Backup_Status", backupStatus);
                        cmd.ExecuteNonQuery();
                    }

                }

            }


        }
    }
}
