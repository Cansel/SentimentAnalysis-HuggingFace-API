using System;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using AIProje.SentimentCore;


namespace AIProje.SentimentUI
{
    public partial class MainWindow : Window
    {
        private SentimentClient? _client;

        public MainWindow()
        {
            InitializeComponent();

            var key = Environment.GetEnvironmentVariable("HF_API_KEY");
            if (string.IsNullOrWhiteSpace(key))
            {
                StatusText.Text = "HF_API_KEY not set (Environment Variable).";
            }
            else
            {
                _client = new SentimentClient(key);
                StatusText.Text = "Ready";
            }
        }

        private async void AnalyzeBtn_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                if (_client is null)
                {
                    MessageBox.Show("HF_API_KEY environment variable is missing.",
                        "API Key", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                var text = InputBox.Text?.Trim();
                if (string.IsNullOrWhiteSpace(text))
                {
                    MessageBox.Show("Lütfen bir metin girin.", "Uyarı",
                        MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var model = (ModelCombo.SelectedItem as System.Windows.Controls.ComboBoxItem)?
                            .Content?.ToString()
                            ?? "cardiffnlp/twitter-roberta-base-sentiment";

                SetBusy(true, "Analyzing...");
                var preds = await _client.AnalyzeAsync(text, model);

                var top = preds.OrderByDescending(p => p.Score).First();
                TopLabelText.Text = $"{top.NiceLabel} {top.Emoji}";
                TopScoreText.Text = $"Confidence: {top.ScorePercent}%";
                ModelUsedText.Text = $"Model: {model}";
                ScoresGrid.ItemsSource = preds.OrderByDescending(p => p.Score).ToList();
                StatusText.Text = "Done";
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Hata", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Error";
            }
            finally
            {
                SetBusy(false);
            }
        }

        private void SetBusy(bool busy, string? text = null)
        {
            AnalyzeBtn.IsEnabled = !busy;
            Busy.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
            StatusText.Text = text ?? (busy ? "Working..." : "Ready");
        }
    }
}
