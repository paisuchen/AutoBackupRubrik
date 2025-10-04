using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Refresh_Data_Snapshot.Models;

namespace Refresh_Data_Snapshot.Services.Sending_Data
{
    internal class ProcessUpdateDataSnapshot
    {
        public void UpdateData(List<Tuple<ItemSnapshot, string, string, string, string, string, string>> dataList, string type, string connectionString)
        {
            string tableName = type == "POSISI" ? "Log_BACKUP_POSISI" : "Log_BACKUP_NON_POSISI";

            foreach (var item in dataList)
            {
                string server_ip = item.Item2;
                string rubrik_ip = item.Item3;
                string host_id = item.Item4;
                string databaseId = item.Item5;
                string db_name = item.Item6;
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
                    string jakartaLastSnapshotTime = null;
                    bool isDoneToday = false;

                    if (!string.IsNullOrEmpty(db_name))
                    {
                        DateTime utcTime = DateTime.Parse(item.Item1.date, null, DateTimeStyles.RoundtripKind);
                        TimeZoneInfo jakartaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                        DateTime jakartaTime = TimeZoneInfo.ConvertTimeFromUtc(utcTime, jakartaTimeZone);
                        jakartaLastSnapshotTime = jakartaTime.ToString("yyyy-MM-dd HH:mm:ss");

                        // Tentukan batas waktu mulai dan akhir
                        DateTime now = DateTime.Now;
                        DateTime todayAt23 = now.Date.AddHours(23);         // hari ini jam 23:00
                        DateTime yesterdayAt23 = now.AddDays(-1).Date.AddHours(23); // kemarin jam 23:00

                        if (jakartaTime >= yesterdayAt23 && jakartaTime < todayAt23)
                        {
                            isDoneToday = true;
                        }
                    }

                    string backupStatus = "-";
                    backupStatus = isDoneToday ? "DONE" : "NONE";

                    if (type == "POSISI")
                    {
                        DateTime? dateFromName = null;

                        // Ekstrak tanggal dari akhir nama DB
                        var match6 = Regex.Match(db_name, @"(10|11|12|13|14|15|16|17|18|19|20|21|22|23)\d{4}$");
                        if (match6.Success)
                        {
                            if (DateTime.TryParseExact(match6.Value, "yyyyMM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate6))
                            {
                                dateFromName = parsedDate6;
                            }
                        }

                        var match8 = Regex.Match(db_name, @"(10|11|12|13|14|15|16|17|18|19|20|21|22|23)\d{6}$");
                        if (match8.Success)
                        {
                            if (DateTime.TryParseExact(match8.Value, "yyyyMMdd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate8))
                            {
                                dateFromName = parsedDate8;
                            }
                        }

                        // Validasi jika lastSnapshotTime lebih dari jam 23:00 tanggal tersebut
                        if (dateFromName.HasValue && !string.IsNullOrEmpty(jakartaLastSnapshotTime))
                        {
                            DateTime lastSnapshot = DateTime.ParseExact(jakartaLastSnapshotTime, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
                            DateTime batas23malam = dateFromName.Value.Date.AddHours(23); // jam 23:00 di hari tsb

                            //validasi jika lastsnapshot lebih besar dari jam 23 di tanggal yang terkandung dalam nama db
                            if (lastSnapshot > batas23malam)
                            {
                                backupStatus = "DONE";
                            }
                        }

                        //tambahkan validasi khusus untuk EOM dibagian paling akhir
                        if (db_name.ToUpper().Contains("EOM") && !string.IsNullOrEmpty(jakartaLastSnapshotTime))
                        {
                            if (DateTime.TryParseExact(jakartaLastSnapshotTime, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime lastSnapshot))
                            {
                                DateTime now = DateTime.Now;

                                if (lastSnapshot.Month == now.Month && lastSnapshot.Year == now.Year)
                                {
                                    backupStatus = "DONE";
                                }
                                else
                                {
                                    backupStatus = "NONE";
                                }
                            }
                            else
                            {
                                Console.WriteLine($"Gagal parse snapshotTime untuk DB EOM: {db_name} - Value: {jakartaLastSnapshotTime}");
                            }
                        }
                    }

                    if(backupStatus == "NONE" & backup_status == "IN PROGRESS")
                    {
                        backupStatus = backup_status;
                    }

                    if (!string.IsNullOrEmpty(item.Item5))
                    {
                        using (SqlConnection connection = new SqlConnection(connectionString))
                        {
                            connection.Open();
                            string updateQuery = @"
                                UPDATE " + tableName + @"
                                SET 
                                    Last_Backup = @Last_Backup,
                                    Backup_Status = @Backup_Status,
                                    Last_Check = @Last_Check
                                WHERE 
                                    Database_ID = @Database_ID AND 
                                    Backup_Periode = @Backup_Periode ;";

                            SqlCommand cmd = new SqlCommand(updateQuery, connection);
                            cmd.Parameters.AddWithValue("@Database_ID", item.Item5);
                            cmd.Parameters.AddWithValue("@Last_Backup", string.IsNullOrEmpty(jakartaLastSnapshotTime) ? (object)DBNull.Value : jakartaLastSnapshotTime);
                            cmd.Parameters.AddWithValue("@Backup_Periode", DateTime.Today);
                            cmd.Parameters.AddWithValue("@Backup_Status", backupStatus);
                            cmd.Parameters.AddWithValue("@Last_Check", DateTime.Now);
                            cmd.ExecuteNonQuery();
                        }
                    }
                }
                
            }


        }
    }
}
