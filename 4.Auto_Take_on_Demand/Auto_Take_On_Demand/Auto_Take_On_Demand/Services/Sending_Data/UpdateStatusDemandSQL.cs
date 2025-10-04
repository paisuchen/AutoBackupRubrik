using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Auto_Take_On_Demand.Models;

namespace Auto_Take_On_Demand.Services.Sending_Data
{
    internal class UpdateStatusDemandSQL
    {
        public void BulkInsertSuccessServersAsync(List<SuccessConnection> successBackup, String connectionString)
        {
            if (successBackup.Count == 0)
            {
                Console.WriteLine("Tidak ada Backup Data");
                return;
            }

            foreach (var data in successBackup)
            {
                string tableName = data.Type == "POSISI" ? "Log_BACKUP_POSISI" : "Log_BACKUP_NON_POSISI";
                using (SqlConnection connection = new SqlConnection(connectionString))
                {
                    connection.Open();
                    string updateQuery = @"
                            UPDATE " + tableName + @"
                            SET 
                                BACKUP_STATUS = @Backup_Status,
                                DEMAND_TIME = @Demand_Time,
                                DEMAND_ID = @Demand_id
                            WHERE 
                                Database_ID = @Database_ID AND
                                BACKUP_PERIODE = @Backup_Periode ;";

                    SqlCommand cmd = new SqlCommand(updateQuery, connection);
                    cmd.Parameters.AddWithValue("@Database_ID", data.DatabaseId);
                    cmd.Parameters.AddWithValue("@Backup_Periode", DateTime.Today);
                    cmd.Parameters.AddWithValue("@Backup_Status", data.Status);
                    cmd.Parameters.AddWithValue("@Demand_Time", DateTime.Now);
                    cmd.Parameters.AddWithValue("@Demand_id", data.DemandId);
                    cmd.ExecuteNonQuery();
                }

            }

        }
    }
}
