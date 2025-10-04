using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Refresh_Data_Snapshot.Models
{
    public class RootSnapshot
    {
        public bool hasMore { get; set; }
        public List<ItemSnapshot> data { get; set; }
        public int total { get; set; }
    }
}
