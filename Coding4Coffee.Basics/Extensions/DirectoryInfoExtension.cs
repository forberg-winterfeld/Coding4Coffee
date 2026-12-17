using System;
using System.Collections.Generic;
using System.Text;

namespace Coding4Coffee.Basics.Extensions
{
    /// <summary>
    /// Provides extension methods for <see cref="DirectoryInfo"/>.
    /// </summary>
    public static class DirectoryInfoExtension
    {
        /// <summary>
        /// Creates the directory if it does not already exist.
        /// </summary>
        /// <param name="directoryInfo">The directory to ensure exists.</param>
        public static void EnsureExits(this DirectoryInfo directoryInfo)
        {
            if (!directoryInfo.Exists)
                directoryInfo.Create();
        }
    }
}
