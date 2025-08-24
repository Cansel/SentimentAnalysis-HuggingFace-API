using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace AIProje.SentimentCore
{
    public sealed class SentimentClient
    {
        private readonly string _apiKey;
        private static readonly HttpClient _http = new() { Timeout = TimeSpan.FromSeconds(60) };

        public SentimentClient(string apiKey)
        {
            _apiKey = string.IsNullOrWhiteSpace(apiKey)
                ? throw new InvalidOperationException("HF_API_KEY missing.")
                : apiKey;
        }

        public async Task<List<Prediction>> AnalyzeAsync(
            string text,
            string model = "cardiffnlp/twitter-roberta-base-sentiment")
        {
            if (string.IsNullOrWhiteSpace(text))
                throw new ArgumentException("Text is empty.", nameof(text));

            var url = $"https://api-inference.huggingface.co/models/{model}";
            var payload = JsonSerializer.Serialize(new { inputs = text });
            using var content = new StringContent(payload, Encoding.UTF8, "application/json");

            _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _apiKey);
            _http.DefaultRequestHeaders.Accept.Clear();
            _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            var json = await PostWithRetry(url, content, maxRetries: 3);
            return ParseResponse(json);
        }

        private static async Task<string> PostWithRetry(string url, HttpContent body, int maxRetries)
        {
            for (int attempt = 1; attempt <= maxRetries; attempt++)
            {
                var resp = await _http.PostAsync(url, body);
                var text = await resp.Content.ReadAsStringAsync();

                if (resp.IsSuccessStatusCode) return text;

                var code = (int)resp.StatusCode;
                if (attempt < maxRetries && (code == 503 || code == 429))
                {
                    await Task.Delay(TimeSpan.FromSeconds(2 * attempt));
                    continue;
                }
                throw new HttpRequestException($"HTTP {(int)resp.StatusCode} - {resp.ReasonPhrase}\n{text}");
            }
            throw new HttpRequestException("Service unavailable after retries.");
        }

        private static List<Prediction> ParseResponse(string json)
        {
            using var doc = JsonDocument.Parse(json);
            JsonElement root = doc.RootElement;
            JsonElement arr;

            // [[{label,score},..]] veya [{label,score},..]
            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0 && root[0].ValueKind == JsonValueKind.Array)
                arr = root[0];
            else if (root.ValueKind == JsonValueKind.Array)
                arr = root;
            else
                throw new Exception("Unexpected JSON.");

            return arr.EnumerateArray()
                      .Select(e => new Prediction(
                          e.GetProperty("label").GetString() ?? "",
                          e.GetProperty("score").GetDouble()))
                      .ToList();
        }
    }

    public readonly record struct Prediction(string RawLabel, double Score)
    {
        public string NiceLabel => RawLabel switch
        {
            "LABEL_0" or "NEGATIVE" => "NEGATİF",
            "LABEL_1" or "NEUTRAL" => "NÖTR",
            "LABEL_2" or "POSITIVE" => "POZİTİF",
            _ => RawLabel
        };
        public string Emoji => RawLabel switch
        {
            "LABEL_0" or "NEGATIVE" => "😡",
            "LABEL_1" or "NEUTRAL" => "😐",
            "LABEL_2" or "POSITIVE" => "😍",
            _ => ""
        };
        public string ScorePercent => (Score * 100).ToString("F2", CultureInfo.InvariantCulture);
    }
}
