using Common;
using HtmlAgilityPack;
using System.Diagnostics;
using System.Globalization;
using System.Net.Sockets;
using System.Text;
using System.Text.Json;

namespace Parser
{
    public class Parser
    {
        static string jsonLastest = "[]";
        static void Main(string[] args)
        {
            CultureInfo ru = new CultureInfo("ru-RU");
            Trace.Listeners.Add(new TextWriterTraceListener("log.txt"));
            Trace.AutoFlush = true;

            Console.WriteLine("Введите период обновления");
            int second = int.Parse(Console.ReadLine());

            Console.WriteLine("Введите день, меясяц и год новости(dd.MM.yyyy)");
            DateTime Date = DateTime.Parse(Console.ReadLine());

            HttpClient client = new HttpClient();

            Task.Run(() =>
            {
                TcpListener server = new TcpListener(5000);
                server.Start();

                while (true)
                {
                    using TcpClient tcpClient = server.AcceptTcpClient();
                    using NetworkStream stream = tcpClient.GetStream();

                    Byte[] data = Encoding.UTF8.GetBytes(jsonLastest);
                    stream.Write(data, 0, data.Length);
                }
            });
            while (true)
            {
                HttpResponseMessage response = client.GetAsync($"https://npet.permarea.ru/Novosti/{Date.Year}/{Date.Month}/").Result;
                string html = response.Content.ReadAsStringAsync().Result;

                Trace.WriteLine("Status" + response.StatusCode);
                Trace.WriteLine("html" + html);

                HtmlDocument doc = new HtmlDocument();
                doc.LoadHtml(html);

                var cards = doc.DocumentNode.SelectNodes("//div[contains(@class, 'news-wrapper')]");
                List<NewsItem> newList = new List<NewsItem>();
                foreach (var card in cards)
                {
                    var titleNode = card.SelectSingleNode(".//*[contains(@class, 'titlenews')]");
                    var dateNode = card.SelectSingleNode(".//*[contains(@class, 'date')]");
                    var linkNode = card.SelectSingleNode(".//*[contains(@class, 'titlenews')]");

                    if (titleNode == null || dateNode == null || linkNode == null)
                        continue;

                    string title = titleNode.InnerText.Trim();
                    string datetext = dateNode.InnerText.Trim();
                    string link = "https://npet.permarea.ru" + linkNode.GetAttributeValue("href", "");
                    DateTime date = DateTime.Parse(datetext, ru);

                    if (date.Day != Date.Day || date.Month != Date.Month || date.Year != Date.Year)
                        continue;

                    newList.Add(new NewsItem(title, date, link));

                    Console.WriteLine($"{date:dd.MM.yyyy} | {title} | {link}");
                }
                jsonLastest = JsonSerializer.Serialize(newList);
                Thread.Sleep(second * 1000);
            }
        }
    }
}