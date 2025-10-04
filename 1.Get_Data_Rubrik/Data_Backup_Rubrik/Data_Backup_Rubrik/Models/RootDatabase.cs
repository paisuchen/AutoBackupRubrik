using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Data_Backup_Rubrik.Models
{
    public class RootDatabase
    {
        public bool hasMore { get; set; }
        public List<ItemDatabase> data { get; set; }
        public int total { get; set; }
    }
}


//Versi 2019
//Copyright By Fajar Darussalam