using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Data_Backup_Rubrik.Models;

namespace Data_Backup_Rubrik.Services.Sending_Data
{
    internal class ProcessBulkInsertFailedConnection
    {
        public async Task BulkInsertFailedServersAsync(List<FailedConnection> failedServers, String connectionString)
        {
            if (failedServers.Count == 0)
            {
                //Console.WriteLine("Tidak ada server yang gagal.");
                return;
            }

            using (var connection = new SqlConnection(connectionString))
            {
                await connection.OpenAsync();
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        string insertQuery = "INSERT INTO Failed_Connection (Server_IP, Rubrik_IP, Host_ID, Instance_ID, Date, Note) " +
                                             "VALUES (@ServerIp, @RubrikIp, @HostId, @InstanceId, @Date, @Note)";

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

                                await insertCommand.ExecuteNonQueryAsync();
                            }
                        }

                        transaction.Commit();
                        //Console.WriteLine("Semua data server yang gagal berhasil disimpan ke tabel Failed_Connection.");
                    }
                    catch (Exception ex)
                    {
                        transaction.Rollback();
                        Console.WriteLine("Gagal menyimpan data gagal ke database: " + ex.Message);
                    }
                }
            }
        }
    }
}


//Versi 2019
//Copyright By Fajar Darussalam