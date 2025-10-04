using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Data_Backup_Rubrik.Models;

namespace Data_Backup_Rubrik.Services.Sending_Data
{
    internal class ProcessBulkInsertDataSQL
    {
        public void InsertData(List<Tuple<ItemDatabase, string, string, string, string>> dataList, string type, string connectionString)
        {
            foreach (var item in dataList)
            {
                string jakartaLastSnapshotTime = null;
                string tableName = type == "POSISI" ? "Log_BACKUP_POSISI" : "Log_BACKUP_NON_POSISI";
                bool isDoneToday = false;

                if (!string.IsNullOrEmpty(item.Item1.lastSnapshotTime))
                {
                    DateTime utcTime = DateTime.Parse(item.Item1.lastSnapshotTime, null, DateTimeStyles.RoundtripKind);
                    TimeZoneInfo jakartaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time");
                    DateTime jakartaTime = TimeZoneInfo.ConvertTimeFromUtc(utcTime, jakartaTimeZone);
                    jakartaLastSnapshotTime = jakartaTime.ToString("yyyy-MM-dd HH:mm:ss");

                    DateTime now = DateTime.Now;
                    DateTime yesterdayAt23 = now.AddDays(-1).Date.AddHours(23);

                    if (jakartaTime >= yesterdayAt23 && jakartaTime <= now)
                    {
                        isDoneToday = true;
                    }
                }

                bool isRelic = item.Item1.isRelic.Equals("true", StringComparison.OrdinalIgnoreCase);
                string backupStatus = "-";
                backupStatus = isDoneToday ? "DONE" : "NONE";

                //

                if (type == "POSISI")
                {
                    string dbName = item.Item1.name;
                    DateTime? dateFromName = null;

                    // Ekstrak tanggal dari akhir nama DB
                    var match6 = Regex.Match(dbName, @"(10|11|12|13|14|15|16|17|18|19|20|21|22|23)\d{4}$");
                    if (match6.Success)
                    {
                        if (DateTime.TryParseExact(match6.Value, "yyyyMM", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime parsedDate6))
                        {
                            dateFromName = parsedDate6;
                        }
                    }

                    var match8 = Regex.Match(dbName, @"(10|11|12|13|14|15|16|17|18|19|20|21|22|23)\d{6}$");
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

                    //new validasi this day
                    string today = DateTime.Now.ToString("yyyyMMdd");

                    // Ambil 8 digit terakhir sebagai tanggal
                    if (dbName.Length >= 8)
                    {
                        string datePart = dbName.Substring(dbName.Length - 8);

                        if (datePart == today)
                        {
                            Console.WriteLine("Tanggal di string sama dengan hari ini! 🎉");
                            backupStatus = "EXCLUDE";
                        }
                    }

                    //tambahkan validasi khusus untuk EOM dibagian paling akhir

                    if (dbName.ToUpper().Contains("EOM") && !string.IsNullOrEmpty(jakartaLastSnapshotTime))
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
                            Console.WriteLine($"Gagal parse snapshotTime untuk DB EOM: {dbName} - Value: {jakartaLastSnapshotTime}");
                        }
                    }
                }


                //

                if (isRelic)
                {
                    tableName = "LOG_BACKUP_RELIC";
                    backupStatus = "EXCLUDE";
                }

                bool isOnline = item.Item1.isOnline.Equals("false", StringComparison.OrdinalIgnoreCase);
                if (isOnline)
                {
                    backupStatus = "EXCLUDE";
                }

                if (item.Item1.rootProperties != null && !string.IsNullOrEmpty(item.Item5))
                {
                    using (SqlConnection connection = new SqlConnection(connectionString))
                    {
                        connection.Open();
                        string insertQuery = @"
                            INSERT INTO " + tableName + @" 
                            (Server_IP, Rubrik_IP, Host_ID, Instance_ID, Database_ID, DB_Name, configuredSlaId, configuredSlaName, effectiveSlaId, effectiveSlaName, IsRelic, Last_Backup, Backup_Periode, Backup_Status, Last_Check) 
                            VALUES (@Server_IP, @Rubrik_IP, @Host_ID, @Instance_ID, @Database_ID, @DB_Name, @configuredSlaId, @configuredSlaName, @effectiveSlaId, @effectiveSlaName, @IsRelic, @Last_Backup, @Backup_Periode, @Backup_Status, @Last_Check)";

                        SqlCommand cmd = new SqlCommand(insertQuery, connection);
                        cmd.Parameters.AddWithValue("@Server_IP", item.Item2);
                        cmd.Parameters.AddWithValue("@Rubrik_IP", item.Item3);
                        cmd.Parameters.AddWithValue("@Host_ID", item.Item4);
                        cmd.Parameters.AddWithValue("@Instance_ID", item.Item5);
                        cmd.Parameters.AddWithValue("@Database_ID", item.Item1.id);
                        cmd.Parameters.AddWithValue("@DB_Name", item.Item1.name);
                        cmd.Parameters.AddWithValue("@configuredSlaId", item.Item1.configuredSlaDomainId);
                        cmd.Parameters.AddWithValue("@configuredSlaName", item.Item1.configuredSlaDomainName);
                        cmd.Parameters.AddWithValue("@effectiveSlaId", item.Item1.effectiveSlaDomainId);
                        cmd.Parameters.AddWithValue("@effectiveSlaName", item.Item1.effectiveSlaDomainName);
                        cmd.Parameters.AddWithValue("@IsRelic", item.Item1.isRelic);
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


//Versi 2019
//Copyright By Fajar Darussalam