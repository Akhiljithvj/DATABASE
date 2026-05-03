using System.Data;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace DATABASE
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            Loaded += MainWindow_Loaded;
        }

        // ──────────────────────────────────────────────────
        //  On load: auto-test connection
        // ──────────────────────────────────────────────────
        private void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            SetConnectionStatus(false, "Checking connection…");
            bool ok = DatabaseHelper.TestConnection(out string err);
            SetConnectionStatus(ok, ok ? "Connected to ETaskProUAE" : $"Connection failed: {err}");
        }

        // ──────────────────────────────────────────────────
        //  Test Connection button
        // ──────────────────────────────────────────────────
        private void TestConnectionBtn_Click(object sender, RoutedEventArgs e)
        {
            SetConnectionStatus(false, "Testing…");
            bool ok = DatabaseHelper.TestConnection(out string err);
            SetConnectionStatus(ok, ok ? "Connected to ETaskProUAE" : $"Connection failed: {err}");

            if (ok)
                UpdateStatus("Connection successful!", isError: false);
            else
                UpdateStatus(err, isError: true);
        }

        // ──────────────────────────────────────────────────
        //  Execute query
        // ──────────────────────────────────────────────────
        private async void ExecuteBtn_Click(object sender, RoutedEventArgs e)
        {
            await RunQuery();
        }

        // Ctrl+Enter shortcut in the query textbox
        private async void QueryTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true;
                await RunQuery();
            }
        }

        private async System.Threading.Tasks.Task RunQuery()
        {
            string sql = QueryTextBox.Text.Trim();
            if (string.IsNullOrEmpty(sql))
            {
                UpdateStatus("Please enter a SQL query.", isError: true);
                return;
            }

            // Show loading overlay
            LoadingOverlay.Visibility = Visibility.Visible;
            ExecuteBtn.IsEnabled = false;
            ResultsGrid.ItemsSource = null;
            RowCountLabel.Text = "Loading…";

            try
            {
                DataTable result = await System.Threading.Tasks.Task.Run(() =>
                    DatabaseHelper.ExecuteQuery(sql));

                ResultsGrid.ItemsSource = result.DefaultView;
                int rows = result.Rows.Count;
                RowCountLabel.Text = $"{rows:N0} {(rows == 1 ? "row" : "rows")}";
                UpdateStatus($"Query executed successfully — {rows:N0} row(s) returned.", isError: false);
            }
            catch (Exception ex)
            {
                ResultsGrid.ItemsSource = null;
                RowCountLabel.Text = "Error";
                UpdateStatus($"Error: {ex.Message}", isError: true);
            }
            finally
            {
                LoadingOverlay.Visibility = Visibility.Collapsed;
                ExecuteBtn.IsEnabled = true;
            }
        }

        // ──────────────────────────────────────────────────
        //  Clear button
        // ──────────────────────────────────────────────────
        private void ClearBtn_Click(object sender, RoutedEventArgs e)
        {
            QueryTextBox.Text = "SELECT TOP 100 * FROM ";
            ResultsGrid.ItemsSource = null;
            RowCountLabel.Text = "0 rows";
            UpdateStatus("Cleared.", isError: false);
            QueryTextBox.Focus();
            QueryTextBox.CaretIndex = QueryTextBox.Text.Length;
        }

        // ──────────────────────────────────────────────────
        //  Helpers
        // ──────────────────────────────────────────────────
        private void SetConnectionStatus(bool connected, string label)
        {
            ConnectionDot.Fill = connected
                ? new SolidColorBrush(Color.FromRgb(0x43, 0xD9, 0x8C))   // green
                : new SolidColorBrush(Color.FromRgb(0xF7, 0x4F, 0x6A));  // red
            ConnectionLabel.Text = label;
            ConnectionLabel.Foreground = connected
                ? new SolidColorBrush(Color.FromRgb(0x43, 0xD9, 0x8C))
                : new SolidColorBrush(Color.FromRgb(0xF7, 0x4F, 0x6A));
        }

        private void UpdateStatus(string message, bool isError)
        {
            StatusLabel.Text = message;
            StatusLabel.Foreground = isError
                ? new SolidColorBrush(Color.FromRgb(0xF7, 0x4F, 0x6A))
                : new SolidColorBrush(Color.FromRgb(0x8B, 0x90, 0xB8));
        }
    }
}