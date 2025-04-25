using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Logging
{
    /// <summary>
    /// Interface ILogEngine
    /// </summary>
    public interface ILogEngine
    {
        /// <summary>
        /// Called when [begin].
        /// </summary>
        /// <param name="parameters">The parameters.</param>
        void OnBegin(params object[] parameters);
        /// <summary>
        /// Called when [end].
        /// </summary>
        /// <param name="parameters">The parameters.</param>
        void OnEnd(params object[] parameters);
        /// <summary>
        /// Called when [exception].
        /// </summary>
        /// <param name="ex">The ex.</param>
        /// <param name="parameters">The parameters.</param>
        void OnException(Exception ex, params object[] parameters);
        /// <summary>
        /// Writes the specified log type.
        /// </summary>
        /// <param name="logType">Type of the log.</param>
        /// <param name="message">The message.</param>
        void Write(LogType logType, string message);
        void Write(LogType logType, object item);
    }
}
