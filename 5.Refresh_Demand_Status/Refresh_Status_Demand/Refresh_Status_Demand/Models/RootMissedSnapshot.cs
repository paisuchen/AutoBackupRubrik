using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Refresh_Status_Demand.Models
{

    public class RootMissedSnapshot
    {
        public bool hasMore { get; set; }
        public List<MissedSnapshot> data { get; set; }
        public int total { get; set; }
    }
}
