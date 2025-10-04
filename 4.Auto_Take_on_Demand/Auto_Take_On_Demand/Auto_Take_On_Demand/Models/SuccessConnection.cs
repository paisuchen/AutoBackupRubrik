using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Auto_Take_On_Demand.Models
{
    public class SuccessConnection
    {
        public string DemandId { get; set; }
        public string DatabaseId { get; set; }
        public DateTime BackupPeriode { get; set; }
        public string Status { get; set; }
        public string Type { get; set; }
    }
}
