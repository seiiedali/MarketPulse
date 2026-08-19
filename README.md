# MarketPulse

A Windows 11 native market-data dashboard built with WinUI 3 (Windows App SDK 1.8) and C#/.NET 8.

Shows live prices for Iranian currencies, gold & coins, global commodities, and cryptocurrency. Runs in the system tray between refreshes.

## Features

- **Dashboard** — 8 pinned price cards with Fluent Design styling
- **Commodities** — Gold (XAU/XAG/XPT/XPD), WTI & Brent crude oil, copper, natural gas, wheat, corn
- **Cryptocurrencies** — Top 20 coins (CoinGecko + Binance fallback)
- **Currencies → Toman** — 28+ currencies converted to Iranian Toman (TGJU + Bonbast + Alanchand)
- **Iran Gold** — All coin types (Emami, Bahar Azadi, half, quarter, gram gold) + USDT/TMN
- Automatic refresh every 5 minutes with source indicator per row
- Minimize to system tray on close; double-click tray icon to restore, right-click for Open/Exit menu

## Prerequisites

**To build:**
- .NET 8 SDK — `winget install Microsoft.DotNet.SDK.8`

**To run (build output or published exe):**
- Windows 10 1903+ or Windows 11
- [Windows App Runtime 1.8](https://aka.ms/windowsappsdk/1.8/latest/windowsappruntimeinstall-x64.exe) (free from Microsoft)

## Build & Run

```powershell
# Restore packages
dotnet restore MarketPulse/MarketPulse.csproj

# Build (Debug)
dotnet build MarketPulse/MarketPulse.csproj -c Debug

# Run directly
dotnet run --project MarketPulse/MarketPulse.csproj

# Publish (self-contained folder, share this)
dotnet publish MarketPulse/MarketPulse.csproj -c Release -r win-x64 --self-contained false -o publish/
```

After publishing, copy the entire `publish/` folder to the target machine and run `MarketPulse.exe`. The target machine needs the Windows App Runtime 1.8 installed but not .NET SDK or Visual Studio.

## Data Sources

| Group | Primary | Fallback(s) |
|---|---|---|
| Commodities (metals) | GoldAPI.io | Alpha Vantage |
| Commodities (oil) | OilPriceAPI | Alpha Vantage |
| Cryptocurrency | CoinGecko | Binance |
| Currencies / Iran Gold | TGJU | Bonbast → Alanchand |
| Global FX rates | Frankfurter (ECB) | — |

Source indicator dots on each row show which source served the data. First successful source wins; errors fall through to the next.

> **Alpha Vantage** free tier: 25 requests/day. It is the last fallback for commodities only.

## API Keys

Three data sources require API keys. Copy `MarketPulse/Services/ApiKeys.cs.example` to `MarketPulse/Services/ApiKeys.cs` (gitignored) and fill in your own:

| Service | Sign up |
|---|---|
| [GoldAPI.io](https://www.goldapi.io/) | Free tier available |
| [OilPriceAPI](https://www.oilpriceapi.com/) | Free tier available |
| [Alpha Vantage](https://www.alphavantage.co/) | Free tier: 25 req/day |

CoinGecko, Binance, TGJU, Bonbast, Alanchand, and Frankfurter require no API key.

## Architecture

```
MarketPulse/
├── Program.cs                  WinUI 3 unpackaged bootstrap (ComWrappers init)
├── App.xaml / App.xaml.cs      Application singleton; hosts MarketDataService
├── MainWindow.xaml/.cs         NavigationView shell; Mica backdrop; system tray
│
├── Models/
│   ├── MarketItem.cs           Observable entity for all price rows
│   └── SourceInfo.cs           Record describing a data source (id, colour, name)
│
├── Services/
│   ├── MarketDataService.cs    Singleton; 5-min timer; fallback pipeline per group
│   ├── ApiKeys.cs              API key constants
│   └── Sources/                One class per data provider
│       ├── GoldApiSource       XAU, XAG, XPT, XPD (goldapi.io)
│       ├── OilPriceSource      WTI, Brent crude (oilpriceapi.com)
│       ├── AlphaVantageSource  Copper, NatGas, Wheat, Corn (fallback)
│       ├── CoinGeckoSource     Top 20 crypto (no key; 100 req/min)
│       ├── BinanceSource       Crypto fallback (public API, no key)
│       ├── TgjuSource          USD/TMN, EUR, GBP, gold, all Iranian coin types
│       ├── BonbastSource       Open-market IRR rates (28+ currencies + gold)
│       ├── AlanchandSource     HTML scraper fallback for USDT/TMN + Iran gold
│       └── FrankfurterSource   ECB FX rates (no key)
│
├── ViewModels/
│   ├── BaseViewModel.cs        Marshals DataService events to UI thread
│   ├── DashboardViewModel.cs   Manages 8 pinned items
│   ├── CommoditiesViewModel.cs Sortable commodity list
│   ├── CryptoViewModel.cs      Sortable crypto list
│   ├── CurrenciesViewModel.cs  Sortable currencies list
│   └── IranGoldViewModel.cs    Sortable Iran gold & coin list
│
├── Views/
│   ├── DashboardPage           8 Fluent Design cards in UniformGridLayout
│   ├── CommoditiesPage         MarketTable + refresh bar
│   ├── CryptoPage              MarketTable + refresh bar
│   ├── CurrenciesPage          MarketTable + refresh bar
│   ├── IranGoldPage            MarketTable + refresh bar
│   └── Controls/
│       └── MarketTable         Reusable sortable table UserControl
│
├── Helpers/
│   └── TrayHelper.cs           Win32 P/Invoke Shell_NotifyIcon; minimize-to-tray
│
└── Converters/
    ├── PriceColorConverter     decimal → green/red SolidColorBrush
    ├── PriceSignConverter      decimal → "+1.23%" string
    ├── SourceColorConverter    SourceInfo → SolidColorBrush
    ├── NumberFormatConverter   large number abbreviation (B/M/K)
    ├── TomanFormatConverter    Toman value → N0 string
    └── BoolToVisibilityConverter
```

## Key Design Notes

- **Unpackaged WinUI 3** — plain `.exe`, no MSIX or Store. Distribute by copying the publish folder.
- **Fallback pipeline** — each market group has ordered sources; first success wins. Source dot shows which source served each row.
- **Thread marshaling** — `MarketDataService` fires events from a thread-pool timer. `BaseViewModel` captures `DispatcherQueue` at construction and enqueues all UI updates.
- **Prices in Toman** — TGJU returns Rials (÷10 to convert). Bonbast returns Toman directly.
- **System tray** — `Closed` event is intercepted (`args.Handled = true`) and window hidden unless the tray menu's Exit was chosen. Double-click tray icon to restore; right-click for an Open/Exit context menu.
