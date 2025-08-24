using System.Text;
using AIProje.SentimentCore;

Console.OutputEncoding = Encoding.UTF8;

var apiKey = Environment.GetEnvironmentVariable("HF_API_KEY")
            ?? throw new InvalidOperationException("HF_API_KEY not set.");

var client = new SentimentClient(apiKey);

Console.Write("Metin gir: ");
var text = Console.ReadLine();

var model = args.Length > 0
    ? args[0]
    : "cardiffnlp/twitter-roberta-base-sentiment"; // TR için: "savasy/bert-base-turkish-sentiment-cased"

var preds = await client.AnalyzeAsync(text!, model);
var top = preds.OrderByDescending(p => p.Score).First();

Console.WriteLine($"\nEn iyi sınıf: {top.NiceLabel} {top.Emoji}  ({top.ScorePercent}%)");
Console.WriteLine("\nTüm skorlar:");
foreach (var p in preds.OrderByDescending(p => p.Score))
    Console.WriteLine($"- {p.NiceLabel,-6} : {p.ScorePercent}%  (raw: {p.RawLabel})");

Console.WriteLine($"\nModel: {model}");
