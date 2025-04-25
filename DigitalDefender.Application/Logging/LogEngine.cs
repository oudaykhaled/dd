using Microsoft.Extensions.Configuration;
using Newtonsoft.Json;
using System;
using System.Configuration;
using System.Diagnostics;
using System.Linq;

namespace DigitalDefender.Application.Logging
{
    /// <summary>
    /// Class LogEngine.
    /// </summary>
    public class LogEngine : ILogEngine
    {
        /// <summary>
        /// The log
        /// </summary>
        private readonly log4net.ILog log;
        /// <summary>
        /// The default enable
        /// </summary>
        private const bool defaultEnable = true;
        /// <summary>
        /// The default log trace enable
        /// </summary>
        private const bool defaultLogTraceEnable = false;
        /// <summary>
        /// The default prettify
        /// </summary>
        private const bool defaultPrettify = false;
        /// <summary>
        /// The configuration
        /// </summary>
        private readonly IConfiguration _configuration;

        /// <summary>
        /// Initializes a new instance of the <see cref="LogEngine"/> class.
        /// </summary>
        /// <param name="configuration">The configuration.</param>
        public LogEngine(IConfiguration configuration)
        {
            _configuration = configuration;
            this.log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
            log4net.Util.LogLog.InternalDebugging = true;
        }

        /// <summary>
        /// Gets a value indicating whether this <see cref="LogEngine"/> is enable.
        /// </summary>
        /// <value><c>true</c> if enable; otherwise, <c>false</c>.</value>
        private bool Enable
        {
            get
            {
                bool enable = defaultEnable;
                if (_configuration["AppSettings:Log_Enable"] != null)
                {
                    if (!bool.TryParse(_configuration["AppSettings:Log_Enable"], out enable))
                        enable = defaultEnable;
                }
                return enable;
            }
        }

        /// <summary>
        /// Gets a value indicating whether [log trace enable].
        /// </summary>
        /// <value><c>true</c> if [log trace enable]; otherwise, <c>false</c>.</value>
        private bool LogTraceEnable
        {
            get
            {
                bool logTraceEnable = defaultLogTraceEnable;
                if (_configuration["AppSettings:LogTrace_Enable"] != null)
                {
                    if (!bool.TryParse(_configuration["AppSettings:LogTrace_Enable"], out logTraceEnable))
                        logTraceEnable = defaultLogTraceEnable;
                }
                return logTraceEnable;
            }
        }


        /// <summary>
        /// Gets a value indicating whether [log prettify].
        /// </summary>
        /// <value><c>true</c> if [log prettify]; otherwise, <c>false</c>.</value>
        private bool Log_Prettify
        {
            get
            {
                bool prettify = defaultPrettify;
                if (_configuration["AppSettings:Log_Prettify"] != null)
                {
                    if (!bool.TryParse(_configuration["AppSettings:Log_Prettify"], out prettify))
                        prettify = defaultPrettify;
                }
                return prettify;
            }
        }

        /// <summary>
        /// Called when [begin].
        /// </summary>
        /// <param name="parameters">The parameters.</param>
        public virtual void OnBegin(params object[] parameters)
        {
            if (LogTraceEnable)
            {
                StackTrace stackTrace = new StackTrace();
                log.Info("--------------------------------------------------------");
                log.Info("Begin " + stackTrace.GetFrame(2).GetMethod().Name + Environment.NewLine);
                if (parameters != null && parameters.Length > 0)
                {
                    foreach (var item in parameters)
                    {
                        if (Log_Prettify)
                            log.Info(JsonConvert.SerializeObject(item, Formatting.Indented) + Environment.NewLine);
                        else
                            log.Info(JsonConvert.SerializeObject(item) + Environment.NewLine);
                    }
                }
            }
        }

        /// <summary>
        /// Called when [end].
        /// </summary>
        /// <param name="parameters">The parameters.</param>
        public virtual void OnEnd(params object[] parameters)
        {
            if (LogTraceEnable)
            {
                log.Info("End" + Environment.NewLine);
                if (parameters != null && parameters.Length > 0)
                {
                    foreach (var item in parameters)
                    {
                        if (Log_Prettify)
                            log.Info(JsonConvert.SerializeObject(item, Formatting.Indented) + Environment.NewLine);
                        else
                            log.Info(JsonConvert.SerializeObject(item) + Environment.NewLine);
                    }
                }
                log.Info("--------------------------------------------------------");
            }
        }

        /// <summary>
        /// Called when [exception].
        /// </summary>
        /// <param name="ex">The ex.</param>
        /// <param name="parameters">The parameters.</param>
        public virtual void OnException(Exception ex, params object[] parameters)
        {
            if (Enable)
            {
                StackTrace stackTrace = new StackTrace();
                log.Error("--------------------------------------------------------");
                log.Error("Exception ");

                if (parameters != null && parameters.Length > 0)
                {
                    foreach (var item in parameters)
                    {
                        if (Log_Prettify)
                            log.Error(JsonConvert.SerializeObject(item, Formatting.Indented) + Environment.NewLine);
                        else
                            log.Error(JsonConvert.SerializeObject(item) + Environment.NewLine);
                    }
                }

                string errorTrace = string.Empty;

                log.Error(ex.Message + Environment.NewLine);

                if (ex.StackTrace != null)
                    errorTrace = ex.StackTrace.ToString();
                if (ex.InnerException != null)
                    errorTrace = ex.InnerException.InnerException != null ? ex.InnerException.InnerException.Message : ex.InnerException.Message;

                log.Error(errorTrace + Environment.NewLine);
                log.Error("--------------------------------------------------------");
            }
        }

        /// <summary>
        /// Writes the specified log type.
        /// </summary>
        /// <param name="logType">Type of the log.</param>
        /// <param name="message">The message.</param>
        public virtual void Write(LogType logType, string message)
        {
            if (Enable)
            {
                switch (logType)
                {
                    case LogType.Info:
                        log.Info(message);
                        break;
                    case LogType.Warning:
                        log.Warn(message);
                        break;
                    case LogType.Error:
                        log.Error(message);
                        break;
                }
            }
        }

        /// <summary>
        /// Writes the specified log type.
        /// </summary>
        /// <param name="logType">Type of the log.</param>
        /// <param name="message">The message.</param>
        public virtual void Write(LogType logType, object message)
        {
            if (Enable)
            {
                switch (logType)
                {
                    case LogType.Info:
                        if (Log_Prettify)
                            log.Error(JsonConvert.SerializeObject(message, Formatting.Indented) + Environment.NewLine);
                        else
                            log.Info(message);
                        break;
                    case LogType.Warning:
                        if (Log_Prettify)
                            log.Error(JsonConvert.SerializeObject(message, Formatting.Indented) + Environment.NewLine);
                        else
                            log.Warn(message);
                        break;
                    case LogType.Error:
                        if (Log_Prettify)
                            log.Error(JsonConvert.SerializeObject(message, Formatting.Indented) + Environment.NewLine);
                        else
                            log.Error(message);
                        break;
                }
            }
        }
    }
}
