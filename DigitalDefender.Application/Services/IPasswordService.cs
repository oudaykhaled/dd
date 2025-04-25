using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DigitalDefender.Application.Services
{
    /// <summary>
    /// Interface IPasswordManager
    /// </summary>
    public interface IPasswordService
    {
        /// <summary>
        /// Creates the hash.
        /// </summary>
        /// <param name="password">The password.</param>
        /// <returns>System.String.</returns>
        string CreateHash(string password);
        /// <summary>
        /// Validates the password.
        /// </summary>
        /// <param name="password">The password.</param>
        /// <param name="correctHash">The correct hash.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        bool ValidatePassword(string password, string correctHash);
        /// <summary>
        /// Validates the hashed password.
        /// </summary>
        /// <param name="hashPassword">The hash password.</param>
        /// <param name="correctHashPassword">The correct hash password.</param>
        /// <returns><c>true</c> if XXXX, <c>false</c> otherwise.</returns>
        bool ValidateHashedPassword(string hashPassword, string correctHashPassword);
    }
}
