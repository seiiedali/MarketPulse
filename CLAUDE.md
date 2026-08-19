# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

MarketPulse — a Windows 11 native market-data dashboard built with WinUI 3 (Windows App SDK) and C#/.NET 8. Shows live prices for Iranian currencies, gold/coins, global commodities, and crypto. Runs in the system tray between refreshes.

## Prerequisites

- .NET 8 SDK (`winget install Microsoft.DotNet.SDK.8`)
- Windows App SDK 1.6 (installed via NuGet, no separate install needed)
- Windows 10 1903+ / Windows 11 target machine

## Commands

```bash
# Restore packages
dotnet restore MarketPulse/MarketPulse.csproj

# Build (Debug)
dotnet build MarketPulse/MarketPulse.csproj -c Debug

# Build (Release, self-contained)
dotnet publish MarketPulse/MarketPulse.csproj -c Release -r win-x64 --self-contained true -o publish/

# Run
dotnet run --project MarketPulse/MarketPulse.csproj
```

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
│   ├── ApiKeys.cs              API key constants (GoldAPI, OilPrice, AlphaVantage)
│   └── Sources/                One class per data provider
│       ├── GoldApiSource       XAU, XAG, XPT, XPD (goldapi.io)
│       ├── OilPriceSource      WTI, Brent crude (oilpriceapi.com)
│       ├── AlphaVantageSource  Copper, NatGas, Wheat, Corn (fallback commodities)
│       ├── CoinGeckoSource     20 top crypto (no key; 100 req/min)
│       ├── BinanceSource       Crypto fallback (public API, no key)
│       ├── TgjuSource          USD/TMN, EUR, GBP, gold, all Iranian coin types
│       ├── BonbastSource       Open-market IRR rates (28+ currencies + gold)
│       ├── AlanchandSource     HTML scraper fallback for USDT/TMN + Iran gold
│       └── FrankfurterSource   ECB FX rates (no key)
│
├── ViewModels/
│   ├── BaseViewModel.cs        Marshals DataService events to UI thread (DispatcherQueue)
│   ├── DashboardViewModel.cs   Manages 8 pinned items (swap order)
│   ├── CommoditiesViewModel.cs Sortable commodity list
│   ├── CryptoViewModel.cs      Sortable crypto list
│   ├── CurrenciesViewModel.cs  Sortable currencies→Toman list
│   └── IranGoldViewModel.cs    Sortable Iran gold & coin list
│
├── Views/
│   ├── DashboardPage           8 Fluent Design cards in UniformGridLayout
│   ├── CommoditiesPage         MarketTable control + refresh bar
│   ├── CryptoPage              MarketTable control + refresh bar
│   ├── CurrenciesPage          MarketTable control + refresh bar
│   ├── IranGoldPage            MarketTable control + refresh bar
│   └── Controls/
│       └── MarketTable         Reusable sortable table UserControl; source dot per row
│
├── Helpers/
│   └── TrayHelper.cs           Win32 P/Invoke Shell_NotifyIcon; minimize-to-tray
│
└── Converters/
    ├── PriceColorConverter     decimal → green/red SolidColorBrush
    ├── PriceSignConverter      decimal → "+1.23%" string
    ├── SourceColorConverter    SourceInfo → SolidColorBrush (hex colour)
    ├── NumberFormatConverter   large number abbreviation (B/M/K)
    ├── TomanFormatConverter    Toman value → N0 string
    └── BoolToVisibilityConverter
```

## Key Design Decisions

- **Unpackaged WinUI 3** — produces a plain `.exe`; no MSIX/Store dependency. Deploy by copying the publish folder.
- **Fallback pipeline** — each market group has ordered sources; first success wins, falls through on error. Source dot icon shows which source served each row.
- **Thread marshaling** — `MarketDataService` fires events from a `System.Threading.Timer` (thread pool). `BaseViewModel` captures `DispatcherQueue` at construction and TryEnqueue all UI updates.
- **Prices in Toman** — TGJU returns Rials (÷10 to convert). Bonbast returns Toman directly.
- **Alpha Vantage limit** — free tier is 25 req/day. It's the last fallback for commodities only; avoid calling it if primary sources succeed.
- **System tray** — `Closed` event is intercepted (`args.Handled = true`) and window hidden instead; double-click tray icon to restore, right-click for an Open/Exit context menu (`TrayHelper` builds the menu via `CreatePopupMenu`/`TrackPopupMenuEx`). Exit sets a `_isExiting` flag on `MainWindow` before calling `Application.Current.Exit()` so `OnClosed` lets the real close through instead of hiding to tray again.
- **Window/taskbar icon** — WinUI 3 unpackaged apps don't pick up `ApplicationIcon` at runtime; `MainWindow.ApplyIcon()` calls `AppWindow.SetIcon()` explicitly with `Assets\AppIcon.ico`. The tray icon itself is loaded separately via `LoadImage` in `TrayHelper` (falls back to the stock `IDI_APPLICATION` icon if the file is missing).

## API Keys (in Services/ApiKeys.cs)

`ApiKeys.cs` is gitignored. Copy `ApiKeys.cs.example` → `ApiKeys.cs` and fill in real keys.

| Service | Notes |
|---|---|
| GoldAPI.io | XAU, XAG, XPT, XPD |
| OilPriceAPI | WTI, Brent |
| Alpha Vantage | Copper, NatGas, Wheat, Corn — 25 req/day free tier |
