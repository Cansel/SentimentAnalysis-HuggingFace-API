using System.Net.Http.Headers;
using System.Net.Mime;
using System.Text.Json;
var apiKey = "8f3550d9d95fb8d163731106fa1db4ad42763aa7";
var filePath = "testtr.mp3";


if (!File.Exists(filePath))
{
    Console.WriteLine("Dosya Bulunamadı!");
    return;
}

using var client = new HttpClient();
client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Token", apiKey);
using var fileStream = File.OpenRead(filePath);

var content = new StreamContent(fileStream);
content.Headers.ContentType = new MediaTypeHeaderValue("audio/mp3");

var response = await client.PostAsync("https://api.deepgram.com/v1/listen?language=tr", content);

var json = await response.Content.ReadAsStringAsync();

try
{

    var doc = JsonDocument.Parse(json);
    var transcript = doc.RootElement
        .GetProperty("results")
        .GetProperty("channels")[0]
        .GetProperty("alternatives")[0]
        .GetProperty("transcript")
        .GetString();
    Console.WriteLine();
    Console.WriteLine("Transcribe Metni: /n");
    Console.WriteLine(transcript);
}
catch (Exception ex)
{
    Console.WriteLine("JSON Çözümleme sırasında bir hata oluştu");
    Console.WriteLine(ex.Message);
    Console.WriteLine("/n Gelen Yanıt /n" + json);
    throw;
}

//8f3550d9d95fb8d163731106fa1db4ad42763aa7
