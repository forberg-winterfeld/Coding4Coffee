using System;
using System.Collections.Generic;
using System.Text;

namespace Coding4Coffee.Basics.Extensions
{
    public static class DirectoryInfoExtension
    {
        public static void EnsureExits(this DirectoryInfo directoryInfo)
        {
            if (!directoryInfo.Exists)
                directoryInfo.Create();
        }
    }
}
