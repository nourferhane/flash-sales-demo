using System.Globalization;
using System.Net;
using System.Text.Json;
using System.Xml.Linq;

if (args.Length != 2 || !Uri.TryCreate(args[0].TrimEnd('/') + "/", UriKind.Absolute, out var baseUrl)
    || baseUrl.Scheme is not ("http" or "https"))
{
    Console.Error.WriteLine("Usage : dotnet run --project FlashSales.csproj -- <https://site/> <dossier-public>");
    return 1;
}

if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true" && baseUrl.Scheme == "http")
    baseUrl = new UriBuilder(baseUrl) { Scheme = "https", Port = -1 }.Uri;

var output = args[1];
var now = DateTimeOffset.UtcNow;
var launch = new DateTimeOffset(2026, 11, 29, 9, 0, 0, TimeSpan.Zero);
var products = JsonSerializer.Deserialize<Product[]>(File.ReadAllText("catalogue.json"),
    new JsonSerializerOptions(JsonSerializerDefaults.Web))
    ?? throw new InvalidDataException("Catalogue manquant.");
if (products.Length == 0)
    throw new InvalidDataException("Catalogue vide.");

const string category = "vestes-homme/";
var dates = new List<Sale>();
for (var start = launch; start <= now; start = start.AddDays(1))
{
    var day = (start - launch).Days;
    dates.Add(new Sale(start, products[day % products.Length]));
}

string Url(string path) => new Uri(baseUrl, path).AbsoluteUri;
string E(string value) => WebUtility.HtmlEncode(value);
string Price(decimal amount) => amount.ToString("C", CultureInfo.GetCultureInfo("fr-FR"));
string Paris(DateTimeOffset date) => TimeZoneInfo.ConvertTimeBySystemTimeZoneId(date, "Europe/Paris")
    .ToString("dd MMMM yyyy à HH:mm", CultureInfo.GetCultureInfo("fr-FR"));

bool Active(Sale sale) => sale.Start <= now && now < sale.End;

string Link(string path, string label) => $"<a href=\"{E(Url(path))}\">{E(label)}</a>";
string End(Sale sale) => $"<time datetime=\"{sale.End:O}\">{Paris(sale.End)}</time> (heure de Paris)";

void Write(string path, string content)
{
    var target = Path.Combine(output, path);
    Directory.CreateDirectory(Path.GetDirectoryName(target)!);
    File.WriteAllText(target, content);
}

void Page(string path, string title, string description, string body)
{
    Write(path + "index.html", $"""
        <!doctype html>
        <html lang="fr">
        <head>
          <meta charset="utf-8">
          <meta name="viewport" content="width=device-width, initial-scale=1">
          <title>{E(title)} · Ventes Flash Démo</title>
          <meta name="description" content="{E(description)}">
          <link rel="canonical" href="{E(Url(path))}">
          <link rel="stylesheet" href="{E(Url("style.css"))}">
        </head>
        <body>
          <header><nav aria-label="Navigation">{Link("", "Ventes Flash Démo")} {Link(category, "Vestes homme")}</nav></header>
          <main><p class="notice">Démonstration · Offres fictives · Aucun achat</p>
          <h1>{E(title)}</h1>
          {body}
          </main>
        </body>
        </html>
        """);
}

Page("", "Ventes flash de vestes d’hiver", "Catalogue de démonstration de ventes de vestes homme.",
    $"<p>Une vente fictive ouvre chaque jour pour 72 heures.</p><p>{Link(category, "Voir les ventes de vestes homme")}</p>");

var activeSales = dates.Where(Active).Reverse().ToArray();
var cards = string.Join("\n", activeSales.Select(sale => $"""
    <article><h2>{Link(sale.Path, sale.Product.Name)}</h2>
    <p>{E(sale.Product.Description)}</p>
    <p><strong>{Price(sale.Product.Price)}</strong> · Prix fictif</p>
    <p>Fin prévue le {End(sale)}</p></article>
    """));
Page(category, "Vestes et manteaux homme", "Ventes fictives de vestes et manteaux d’hiver pour homme.",
    activeSales.Length > 0 ? $"<div class=\"grid\">{cards}</div>" : "<p>Aucune vente active.</p>");

foreach (var sale in dates)
{
    var status = Active(sale) ? $"Vente fictive en cours · Fin prévue le {End(sale)}" : $"Vente terminée le {End(sale)}";
    var price = Active(sale) ? $"<p><strong>{Price(sale.Product.Price)}</strong> · Prix fictif</p>" : "";
    Page(sale.Path, sale.Product.Name, sale.Product.Description,
        $"<article><p>{status}</p><p>{E(sale.Product.Description)}</p>{price}</article><p>{Link(category, "Voir les ventes actives")}</p>");
}

XNamespace sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";
var publicPaths = new[] { "", category }.Concat(activeSales.Select(sale => sale.Path));
Write("sitemap.xml", new XDocument(new XElement(sitemap + "urlset",
    publicPaths.Select(path => new XElement(sitemap + "url", new XElement(sitemap + "loc", Url(path)))))).ToString());
Write("robots.txt", $"User-agent: *\nAllow: /\nSitemap: {Url("sitemap.xml")}\n");
Write("style.css", """
    :root { font: 17px/1.55 system-ui, sans-serif; color: #172f2b; background: #f8f5ee; }
    body { margin: 0; }
    header { background: #172f2b; padding: 1rem 1.5rem; }
    nav { max-width: 66rem; margin: auto; display: flex; gap: 1.5rem; flex-wrap: wrap; }
    nav a { color: #fff; }
    main { max-width: 66rem; margin: auto; padding: 3rem 1.5rem; }
    h1 { font: 600 clamp(2.4rem, 6vw, 4.5rem)/1.05 Georgia, serif; margin: .6em 0; }
    a { color: #23594d; text-underline-offset: .18em; }
    .notice { font-size: .9rem; }
    .grid { display: grid; grid-template-columns: repeat(auto-fit, minmax(min(100%, 15rem), 1fr)); gap: 1rem; }
    article { background: white; padding: 1.4rem; border: 1px solid #d7dfd4; border-radius: .6rem; }
    article h2 { margin-top: 0; font: 600 1.6rem/1.2 Georgia, serif; }
    """);
Console.WriteLine($"{activeSales.Length} vente(s) active(s), {dates.Count} page(s) de vente.");
return 0;

record Product(string Name, decimal Price, string Description);

record Sale(DateTimeOffset Start, Product Product)
{
    public DateTimeOffset End => Start.AddHours(72);
    public string Path => $"ventes/{Start:yyyy-MM-dd}/";
}
