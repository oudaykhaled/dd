using DigitalDefender.Application.Logging;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using DigitalDefender.Infrastructure.Core;

namespace DigitalDefender.Application.Services
{
    public class BaseService
    {
        #region Fields

        protected readonly IUnitOfWork _unitOfWork;
        protected readonly ILogEngine _logEngine;
        protected readonly IConfiguration _configuration;

        #endregion

        #region Constructor

        public BaseService(
            IUnitOfWork unitOfWork,
            ILogEngine logEngine,
            IConfiguration configuration)
        {
            _unitOfWork = unitOfWork;
            _logEngine = logEngine;
            _configuration = configuration;
        }

        #endregion
    }
}
