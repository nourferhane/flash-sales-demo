# Ventes flash — démonstration

POC public de découverte de ventes fictives par la recherche web. Aucun achat.

Le générateur .NET 10 publie une nouvelle vente à 09 h UTC chaque jour. Chaque vente reste active pendant 72 heures. L’accueil liste les ventes actives. Chaque vente possède une URL stable au format `/gr/catalog/899535/`, avec un identifiant numérique attribué une fois par jour. Les pages restent accessibles après expiration.

## Exécution locale

```sh
dotnet run --project FlashSales.csproj -- https://localhost:8080/ _site
```

Servir ensuite `_site` avec un serveur HTTP statique. Le workflow GitHub Actions publie le même HTML sur GitHub Pages. Dans **Settings → Pages → Source**, sélectionner **GitHub Actions** si Pages est désactivé. Le domaine par défaut reste celui de GitHub Pages jusqu’à configuration d’un domaine personnalisé.
