using System.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace DATABASE
{
    public partial class MainWindow : Window
    {
        private bool _isConnected = false;

        public MainWindow()
        {
            InitializeComponent();
            // Update the preview whenever any field changes
            TxtServer.TextChanged      += (_, _) => RefreshPreview();
            TxtDatabase.TextChanged    += (_, _) => RefreshPreview();
            TxtUserId.TextChanged      += (_, _) => RefreshPreview();
            PwdBox.PasswordChanged     += (_, _) => RefreshPreview();
            ChkMARS.Checked            += (_, _) => RefreshPreview();
            ChkMARS.Unchecked          += (_, _) => RefreshPreview();
            ChkTrustCert.Checked       += (_, _) => RefreshPreview();
            ChkTrustCert.Unchecked     += (_, _) => RefreshPreview();
            ChkEncrypt.Checked         += (_, _) => RefreshPreview();
            ChkEncrypt.Unchecked       += (_, _) => RefreshPreview();
        }

        // ──────────────────────────────────────────────────────────────
        //  Auth mode toggle
        // ──────────────────────────────────────────────────────────────
        private void AuthMode_Changed(object sender, RoutedEventArgs e)
        {
            if (SqlAuthPanel == null) return;
            bool isSql = RadioSqlAuth.IsChecked == true;
            SqlAuthPanel.Visibility = isSql ? Visibility.Visible : Visibility.Collapsed;
            RefreshPreview();
        }

        // ──────────────────────────────────────────────────────────────
        //  Show / Hide password
        // ──────────────────────────────────────────────────────────────
        private void ShowPwd_Checked(object sender, RoutedEventArgs e)
        {
            TxtPwdVisible.Text = PwdBox.Password;
            TxtPwdVisible.Visibility = Visibility.Visible;
            PwdBox.Visibility = Visibility.Collapsed;
        }

        private void ShowPwd_Unchecked(object sender, RoutedEventArgs e)
        {
            PwdBox.Password = TxtPwdVisible.Text;
            PwdBox.Visibility = Visibility.Visible;
            TxtPwdVisible.Visibility = Visibility.Collapsed;
        }

        // ──────────────────────────────────────────────────────────────
        //  Live preview of the connection string
        // ──────────────────────────────────────────────────────────────
        private void RefreshPreview()
        {
            bool winAuth = RadioWinAuth?.IsChecked == true;
            string pwd = TxtPwdVisible?.Visibility == Visibility.Visible
                ? TxtPwdVisible.Text
                : PwdBox?.Password ?? string.Empty;

            string cs = DatabaseHelper.BuildConnectionString(
                server:                   TxtServer?.Text ?? string.Empty,
                database:                 TxtDatabase?.Text ?? string.Empty,
                userId:                   TxtUserId?.Text ?? string.Empty,
                password:                 pwd,
                multipleActiveResultSets: ChkMARS?.IsChecked == true,
                trustServerCertificate:   ChkTrustCert?.IsChecked == true,
                encrypt:                  ChkEncrypt?.IsChecked == true,
                integratedSecurity:       winAuth);

            if (ConnStringPreview != null)
            {
                ConnStringPreview.Text = string.IsNullOrEmpty(TxtServer?.Text)
                    ? "—"
                    : cs;
            }
        }

        // ──────────────────────────────────────────────────────────────
        //  Connect button
        // ──────────────────────────────────────────────────────────────
        private async void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            await TryConnect(enableQuery: true);
        }

        private async void BtnTestOnly_Click(object sender, RoutedEventArgs e)
        {
            await TryConnect(enableQuery: false);
        }

        private async System.Threading.Tasks.Task TryConnect(bool enableQuery)
        {
            if (!ValidateInputs()) return;

            BtnConnect.IsEnabled  = false;
            BtnTestOnly.IsEnabled = false;
            SetStatus("Testing connection…", StatusType.Info);
            SetConnectionBadge(false, "Connecting…");

            bool winAuth = RadioWinAuth.IsChecked == true;
            string pwd = TxtPwdVisible.Visibility == Visibility.Visible
                ? TxtPwdVisible.Text
                : PwdBox.Password;

            // Build and store connection string
            DatabaseHelper.ConnectionString = DatabaseHelper.BuildConnectionString(
                server:                   TxtServer.Text.Trim(),
                database:                 TxtDatabase.Text.Trim(),
                userId:                   TxtUserId.Text.Trim(),
                password:                 pwd,
                multipleActiveResultSets: ChkMARS.IsChecked == true,
                trustServerCertificate:   ChkTrustCert.IsChecked == true,
                encrypt:                  ChkEncrypt.IsChecked == true,
                integratedSecurity:       winAuth);

            bool ok = await System.Threading.Tasks.Task.Run(() =>
                DatabaseHelper.TestConnection(out _));

            // Re-test for error message if needed
            DatabaseHelper.TestConnection(out string errMsg);

            if (ok)
            {
                _isConnected = true;
                SetConnectionBadge(true, $"Connected — {TxtDatabase.Text.Trim()}");
                SetStatus($"✔  Connected to [{TxtDatabase.Text.Trim()}] on {TxtServer.Text.Trim()}", StatusType.Success);
                if (enableQuery)
                {
                    BtnExecute.IsEnabled = true;
                    QueryBox.Focus();
                    QueryBox.CaretIndex = QueryBox.Text.Length;
                }
            }
            else
            {
                _isConnected = false;
                BtnExecute.IsEnabled = false;
                SetConnectionBadge(false, "Connection failed");
                SetStatus($"✘  {errMsg}", StatusType.Error);
            }

            BtnConnect.IsEnabled  = true;
            BtnTestOnly.IsEnabled = true;
        }

        // ──────────────────────────────────────────────────────────────
        //  Execute query
        // ──────────────────────────────────────────────────────────────
        private async void BtnExecute_Click(object sender, RoutedEventArgs e)
        {
            await RunQuery();
        }

        private async void QueryBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                await RunQuery();
            }
        }

        private async System.Threading.Tasks.Task RunQuery()
        {
            string sql = QueryBox.Text.Trim();
            if (string.IsNullOrEmpty(sql))
            {
                SetStatus("Please enter a SQL query.", StatusType.Error);
                return;
            }

            LoadingOverlay.Visibility = Visibility.Visible;
            EmptyState.Visibility     = Visibility.Collapsed;
            BtnExecute.IsEnabled      = false;
            ResultsGrid.ItemsSource   = null;
            RowCountLabel.Text        = "";
            ColCountLabel.Text        = "";
            SetStatus("Executing query…", StatusType.Info);

            try
            {
                DataTable result = await System.Threading.Tasks.Task.Run(() =>
                    DatabaseHelper.ExecuteQuery(sql));

                ResultsGrid.ItemsSource = result.DefaultView;

                int rows = result.Rows.Count;
                int cols = result.Columns.Count;

                RowCountLabel.Text = $"{rows:N0} {(rows == 1 ? "row" : "rows")}";
                ColCountLabel.Text = $"{cols} {(cols == 1 ? "column" : "columns")}";
                EmptyState.Visibility = rows == 0 ? Visibility.Visible : Visibility.Collapsed;

                SetStatus($"Query executed — {rows:N0} row(s) returned in {cols} column(s).", StatusType.Success);
            }
            catch (Exception ex)
            {
                ResultsGrid.ItemsSource = null;
                EmptyState.Visibility   = Visibility.Visible;
                RowCountLabel.Text      = "Error";
                ColCountLabel.Text      = "";
                SetStatus($"✘  {ex.Message}", StatusType.Error);
            }
            finally
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                BtnExecute.IsEnabled      = _isConnected;
            }
        }

        // ──────────────────────────────────────────────────────────────
        //  Clear query
        // ──────────────────────────────────────────────────────────────
        private void BtnClearQuery_Click(object sender, RoutedEventArgs e)
        {
            QueryBox.Text           = "SELECT TOP 100 * FROM ";
            ResultsGrid.ItemsSource = null;
            RowCountLabel.Text      = "";
            ColCountLabel.Text      = "";
            EmptyState.Visibility   = Visibility.Visible;
            SetStatus("Query cleared.", StatusType.Info);
            QueryBox.Focus();
            QueryBox.CaretIndex = QueryBox.Text.Length;
        }

        // ──────────────────────────────────────────────────────────────
        //  Validation
        // ──────────────────────────────────────────────────────────────
        private bool ValidateInputs()
        {
            if (string.IsNullOrWhiteSpace(TxtServer.Text))
            {
                SetStatus("Server name is required.", StatusType.Error);
                TxtServer.Focus();
                return false;
            }
            if (string.IsNullOrWhiteSpace(TxtDatabase.Text))
            {
                SetStatus("Database name is required.", StatusType.Error);
                TxtDatabase.Focus();
                return false;
            }
            if (RadioSqlAuth.IsChecked == true && string.IsNullOrWhiteSpace(TxtUserId.Text))
            {
                SetStatus("User ID is required for SQL Server Authentication.", StatusType.Error);
                TxtUserId.Focus();
                return false;
            }
            return true;
        }

        // ──────────────────────────────────────────────────────────────
        //  UI Helpers
        // ──────────────────────────────────────────────────────────────
        private enum StatusType { Info, Success, Error }

        private void SetStatus(string message, StatusType type)
        {
            StatusLabel.Text = message;
            StatusLabel.Foreground = type switch
            {
                StatusType.Success => new SolidColorBrush(Color.FromRgb(0x2D, 0xBD, 0x82)),
                StatusType.Error   => new SolidColorBrush(Color.FromRgb(0xF7, 0x4F, 0x6A)),
                _                  => new SolidColorBrush(Color.FromRgb(0x44, 0x48, 0x70))
            };
        }

        private void SetConnectionBadge(bool connected, string label)
        {
            var green = Color.FromRgb(0x2D, 0xBD, 0x82);
            var red   = Color.FromRgb(0xF7, 0x4F, 0x6A);

            ConnDot.Fill      = new SolidColorBrush(connected ? green : red);
            ConnLabel.Text    = label;
            ConnLabel.Foreground = new SolidColorBrush(connected ? green : red);
        }
    }
}