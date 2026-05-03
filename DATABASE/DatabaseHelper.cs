using System.Data;
using Microsoft.Data.SqlClient;

namespace DATABASE
{
    public static class DatabaseHelper
    {
        // Active connection string — set from the UI
        public static string ConnectionString { get; set; } = string.Empty;

        /// <summary>
        /// Builds a connection string from individual components.
        /// </summary>
        public static string BuildConnectionString(
            string server,
            string database,
            string userId,
            string password,
            bool multipleActiveResultSets,
            bool trustServerCertificate,
            bool encrypt,
            bool integratedSecurity = false)
        {
            var builder = new SqlConnectionStringBuilder
            {
                DataSource             = server,
                InitialCatalog         = database,
                MultipleActiveResultSets = multipleActiveResultSets,
                TrustServerCertificate = trustServerCertificate,
                Encrypt                = encrypt
            };

            if (integratedSecurity)
            {
                builder.IntegratedSecurity = true;
            }
            else
            {
                builder.UserID   = userId;
                builder.Password = password;
            }

            return builder.ConnectionString;
        }

        /// <summary>
        /// Tests the current connection string. Returns true on success.
        /// </summary>
        public static bool TestConnection(out string errorMessage)
        {
            errorMessage = string.Empty;
            if (string.IsNullOrWhiteSpace(ConnectionString))
            {
                errorMessage = "No connection string configured.";
                return false;
            }

            try
            {
                using var conn = new SqlConnection(ConnectionString);
                conn.Open();
                return true;
            }
            catch (Exception ex)
            {
                errorMessage = ex.Message;
                return false;
            }
        }

        /// <summary>
        /// Executes a SELECT query and returns results as a DataTable.
        /// </summary>
        public static DataTable ExecuteQuery(string sql, SqlParameter[]? parameters = null)
        {
            using var conn    = new SqlConnection(ConnectionString);
            using var command = new SqlCommand(sql, conn);

            if (parameters != null)
                command.Parameters.AddRange(parameters);

            using var adapter = new SqlDataAdapter(command);
            var table = new DataTable();
            adapter.Fill(table);
            return table;
        }
    }
}
