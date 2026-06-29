using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NetworkFileManager.Models
{
    /// <summary>
    /// Модель для сохранения сессии в JSON
    /// </summary>
    public class SessionData
    {
        public List<TabData> Tabs { get; set; } = new List<TabData>();

        public class TabData
        {
            public string Path { get; set; }
            public string Title { get; set; }
        }
    }
}  