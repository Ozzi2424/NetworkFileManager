using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NetworkFileManager.Utils
{
    public static class IconHelper
    {
        public static Icon GetIcon(string path, bool isFolder, bool large = false)
        {
            try
            {
                if (isFolder)
                    return SystemIcons.Warning;

                string ext = Path.GetExtension(path).ToLower();

                if (ext == ".exe" || ext == ".msi")
                    return SystemIcons.Application;
                else if (ext == ".txt" || ext == ".log" || ext == ".ini")
                    return SystemIcons.WinLogo;
                else if (ext == ".doc" || ext == ".docx" || ext == ".pdf")
                    return SystemIcons.WinLogo;
                else if (ext == ".jpg" || ext == ".png" || ext == ".gif" || ext == ".bmp")
                    return SystemIcons.WinLogo;
                else
                    return SystemIcons.WinLogo;
            }
            catch
            {
                return SystemIcons.WinLogo;
            }
        }
    }
}