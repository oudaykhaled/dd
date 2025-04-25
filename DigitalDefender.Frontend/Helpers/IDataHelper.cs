using System.Data;

namespace DigitalDefender.Frontend.Helpers
{
    public interface IDataHelper
    {
        string HashPassword(string password);

        DataTable ConvertToDataTable<T>(IList<T> data);

        DataTable RemoveAllColumnsExcept(DataTable dt, string[] columnNames);
    }
}
