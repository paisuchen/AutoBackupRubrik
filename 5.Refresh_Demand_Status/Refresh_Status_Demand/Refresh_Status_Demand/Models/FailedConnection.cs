using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Refresh_Status_Demand.Models
{
    public class FailedConnection
    {
        public string ServerIp { get; set; }
        public string RubrikIp { get; set; }
        public string HostId { get; set; }
        public string InstanceId { get; set; }
        public DateTime Date { get; set; }
        public string Note { get; set; }
    }
}
