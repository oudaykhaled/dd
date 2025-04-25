using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Logging
{
    /// <summary>
    /// Enum LogType
    /// </summary>
    [Flags]
    public enum LogType
    {
        /// <summary>
        /// The information
        /// </summary>
        Info,
        /// <summary>
        /// The warning
        /// </summary>
        Warning,
        /// <summary>
        /// The error
        /// </summary>
        Error
    }
}
