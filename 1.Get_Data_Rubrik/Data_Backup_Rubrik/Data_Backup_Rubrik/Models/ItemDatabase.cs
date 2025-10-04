using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data_Backup_Rubrik.Models
{
    public class ItemDatabase
    {
        public string id { get; set; }
        public string configuredSlaDomainId { get; set; }
        public string configuredSlaDomainName { get; set; }
        public string effectiveSlaDomainId { get; set; }
        public string effectiveSlaDomainName { get; set; }
        public string name { get; set; }
        public string lastSnapshotTime { get; set; }
        public string isRelic { get; set; }
        public string isOnline { get; set; }
        public string instanceId { get; set; }
        public RootProperties rootProperties { get; set; }
    }
}


//Versi 2019
//Copyright By Fajar Darussalam