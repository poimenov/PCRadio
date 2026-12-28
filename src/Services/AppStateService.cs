using System.Globalization;
using Microsoft.Extensions.Options;
using PCRadio.DataAccess.Models;
using PCRadio.Services.Interfaces;

namespace PCRadio.Services;

public class AppStateService : IAppStateService
{
    private readonly string _initialLanguage;

    public AppStateService(IOptions<AppSettings> options)
    {
        _initialLanguage = options.Value.DefaultLanguage ?? string.Empty;
    }

    public string InitialLanguage => _initialLanguage;

    private HistoryRecordEqualityComparer historyRecordEqualityComparer = new HistoryRecordEqualityComparer();
    private FavoriteStationEqualityComparer favoriteStationEqualityComparer = new FavoriteStationEqualityComparer();
    private FavoriteStation? _favoriteStation;
    public FavoriteStation? FavoriteStation
    {
        get => _favoriteStation;
        set
        {
            if (!favoriteStationEqualityComparer.Equals(_favoriteStation, value))
            {
                _favoriteStation = value;
                if (value != null)
                {
                    FavoriteStationChanged?.Invoke(value);
                }
            }
        }
    }
    private HistoryRecord? _lastHistoryRecord;
    public HistoryRecord? LastHistoryRecord
    {
        get => _lastHistoryRecord;
        set
        {
            if (!historyRecordEqualityComparer.Equals(_lastHistoryRecord, value))
            {
                _lastHistoryRecord = value;
                if (value != null)
                {
                    HistoryRecordChanged?.Invoke(value);
                }
            }
        }
    }

    private string _title = string.Empty;
    public string Title
    {
        get => _title;
        set
        {
            if (_title != value)
            {
                _title = value;
                TitleChanged?.Invoke(_title);
            }
        }
    }

    private int _currentStationId;
    public int CurrentStationId
    {
        get => _currentStationId;
        set
        {
            if (_currentStationId != value)
            {
                _currentStationId = value;
                CurrentStationIdChanged?.Invoke(_currentStationId);
            }
        }
    }
    private bool _isRadioBrowserStationsListLoading;

    public bool IsRadioBrowserStationsListLoading
    {
        get => _isRadioBrowserStationsListLoading;
        set
        {
            if (_isRadioBrowserStationsListLoading != value)
            {
                _isRadioBrowserStationsListLoading = value;
                RadioBrowserStationsListLoadingChanged?.Invoke(value);
            }
        }
    }

    private bool _isNavMenuExpanded;

    public bool IsNavMenuExpanded
    {
        get => _isNavMenuExpanded;
        set
        {
            if (_isNavMenuExpanded != value)
            {
                _isNavMenuExpanded = value;
                NavMenuExpandedChanged?.Invoke(value);
            }
        }
    }

    public void NotifyGenresChanged() => GenresChanged?.Invoke();
    public void NotifyCultureChanged(CultureInfo culture) => CultureChanged?.Invoke(culture);

    public event Action<string>? TitleChanged;
    public event Action<int>? CurrentStationIdChanged;
    public event Action<HistoryRecord>? HistoryRecordChanged;
    public event Action<FavoriteStation>? FavoriteStationChanged;
    public event Action<bool>? RadioBrowserStationsListLoadingChanged;
    public event Action<bool>? NavMenuExpandedChanged;
    public event Action? GenresChanged;
    public event Action<CultureInfo>? CultureChanged;
}
