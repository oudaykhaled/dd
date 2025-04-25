using Newtonsoft.Json;
using System.ComponentModel;
using System.Data;
using System.Text;
using System.Security.Cryptography;

namespace DigitalDefender.Frontend.Helpers
{
    public class DataHelper : IDataHelper
    {
        #region Declarations

        protected readonly IHttpContextAccessor _httpContextAccessor;

        private readonly IWebHostEnvironment _webHostEnvironment;

        protected readonly IConfiguration Configuration;
        protected ISession _session => _httpContextAccessor.HttpContext.Session;

        #endregion

        #region General Properties

        public DataHelper(IConfiguration configuration, IHttpContextAccessor httpContextAccessor, IWebHostEnvironment webHostEnvironment)
        {
            Configuration = configuration;
            _httpContextAccessor = httpContextAccessor;
            _webHostEnvironment = webHostEnvironment;
        }

        #endregion

        #region Functions

        public string HashPassword(string password)
        {
            byte[] arrbyte = new byte[password.Length];
            SHA256 hash = new SHA256CryptoServiceProvider();
            arrbyte = hash.ComputeHash(Encoding.UTF8.GetBytes(password));
            return Convert.ToBase64String(arrbyte);
        }

        public DataTable ConvertToDataTable<T>(IList<T> data)
        {
            PropertyDescriptorCollection properties =
               TypeDescriptor.GetProperties(typeof(T));
            DataTable table = new DataTable();
            foreach (PropertyDescriptor prop in properties)
                table.Columns.Add(prop.Name, Nullable.GetUnderlyingType(prop.PropertyType) ?? prop.PropertyType);
            foreach (T item in data)
            {
                DataRow row = table.NewRow();
                foreach (PropertyDescriptor prop in properties)
                    row[prop.Name] = prop.GetValue(item) ?? DBNull.Value;
                table.Rows.Add(row);
            }
            return table;

        }

        public DataTable RemoveAllColumnsExcept(DataTable dt, string[] columnNames)
        {
            for (int i = dt.Columns.Count - 1; i >= 0; i--)
            {
                DataColumn _column = dt.Columns[i];
                string value = System.Array.Find<string>(columnNames, (string elm) => elm.ToLower().Equals(_column.ColumnName.ToLower()));
                if (string.IsNullOrEmpty(value))
                {
                    int index = dt.Columns.IndexOf(_column.ColumnName);
                    dt.Columns.RemoveAt(index);
                    dt.AcceptChanges();
                }
            }

            return dt;
        }

        #endregion

    }
}
