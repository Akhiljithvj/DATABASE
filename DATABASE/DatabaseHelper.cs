using System.Data;
using Microsoft.Data.SqlClient;

namespace DATABASE
{
    public static class DatabaseHelper
    {
        private const string ConnectionString =
            "Data Source=.;Initial Catalog=ETaskProUAE;Integrated Security=True;Trust Server Certificate=True";

        /// <summary>
        /// Executes a SELECT query and returns the result as a DataTable.
        /// </summary>
        public static DataTable ExecuteQuery(string sql, SqlParameter[]? parameters = null)
        {
            using var connection = new SqlConnection(ConnectionString);
            using var command = new SqlCommand(sql, connection);

            if (parameters != null)
                command.Parameters.AddRange(parameters);

            using var adapter = new SqlDataAdapter(command);
            var table = new DataTable();
            adapter.Fill(table);
            return table;
        }

        /// <summary>
        /// Tests the connection and returns true if successful.
        /// </summary>
        public static bool TestConnection(out string errorMessage)
        {
            errorMessage = string.Empty;
            try
            {
                using var connection = new SqlConnection(ConnectionString);
                connection.Open();
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }
    }
}
