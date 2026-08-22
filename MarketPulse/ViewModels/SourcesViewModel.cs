using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MarketPulse.Models;
using MarketPulse.Services;

namespace MarketPulse.ViewModels;

public partial class SourceRowViewModel : ObservableObject
{
    public required SourceInfo Info { get; init; }
    public required string GroupId { get; init; }
    public required int Position { get; init; }
    public required bool CanMoveUp { get; init; }
    public required bool CanMoveDown { get; init; }
    public string SharedNote { get; init; } = "";

    [ObservableProperty] private bool _isEnabled;

    public string Name => Info.Name;
    public string KindLabel => Info.Kind == SourceKind.Api ? "API" : "Scrape";
    public string Description => Info.Description;
    public string UsageLimit => Info.UsageLimit;
    public bool RequiresApiKey => Info.RequiresApiKey;
    public string HexColor => Info.HexColor;
    public bool HasSharedNote => !string.IsNullOrEmpty(SharedNote);
}

public partial class SourceGroupViewModel : ObservableObject
{
    public required string DisplayName { get; init; }
    public required string TablesUsed { get; init; }
    public string UsedByLabel => $"Used by: {TablesUsed}";
    public ObservableCollection<SourceRowViewModel> Sources { get; } = [];
}

public partial class SourcesViewModel : ObservableObject
{
    private readonly MarketDataService _svc;
    public ObservableCollection<SourceGroupViewModel> Groups { get; } = [];

    public SourcesViewModel(MarketDataService svc)
    {
        _svc = svc;
        Reload();
    }

    private void Reload()
    {
        Groups.Clear();
        var allGroups = _svc.SourceGroups;

        // Track which other groups each source also feeds, so a shared fallback
        // (e.g. Alpha Vantage backing both metals and energy) is clearly labelled.
        var membership = new Dictionary<string, List<string>>();
        foreach (var g in allGroups)
            foreach (var s in g.AllSources)
            {
                if (!membership.TryGetValue(s.SourceId, out var list))
                    membership[s.SourceId] = list = [];
                list.Add(g.DisplayName);
            }

        foreach (var group in allGroups)
        {
            var gvm = new SourceGroupViewModel { DisplayName = group.DisplayName, TablesUsed = group.TablesUsed };
            var ordered = _svc.GetOrderedSources(group);

            for (int i = 0; i < ordered.Count; i++)
            {
                var src = ordered[i];
                var otherGroups = membership[src.SourceId].Where(n => n != group.DisplayName).ToList();

                var row = new SourceRowViewModel
                {
                    Info        = SourceInfo.FromId(src.SourceId),
                    GroupId     = group.Id,
                    Position    = i + 1,
                    CanMoveUp   = i > 0,
                    CanMoveDown = i < ordered.Count - 1,
                    IsEnabled   = _svc.IsSourceEnabled(src.SourceId),
                    SharedNote  = otherGroups.Count > 0
                        ? $"Also used as a fallback in: {string.Join(", ", otherGroups)}"
                        : "",
                };
                row.PropertyChanged += (_, e) =>
                {
                    if (e.PropertyName == nameof(SourceRowViewModel.IsEnabled))
                        _svc.SetSourceEnabled(row.Info.Id, row.IsEnabled);
                };
                gvm.Sources.Add(row);
            }
            Groups.Add(gvm);
        }
    }

    public void MoveUp(SourceRowViewModel row)
    {
        _svc.MoveSourcePriority(row.GroupId, row.Info.Id, -1);
        Reload();
    }

    public void MoveDown(SourceRowViewModel row)
    {
        _svc.MoveSourcePriority(row.GroupId, row.Info.Id, 1);
        Reload();
    }
}
