using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using PCRadio.Services.Interfaces;

namespace PCRadio.Services;

public class WindowSettingsPersistence : IWindowSettingsPersistence
{
    private readonly AppSettings _settings;
    private readonly ILogger<WindowSettingsPersistence> _logger;
    private readonly IAppStateService _appState;
    private readonly object _saveGate = new();
    private CancellationTokenSource? _saveCancellation;

    public WindowSettingsPersistence(IOptions<AppSettings> options, IAppStateService appState, ILogger<WindowSettingsPersistence> logger)
    {
        _settings = options.Value;
        _appState = appState;
        _logger = logger;
    }

    public void OnSizeChanged(int width, int height)
    {
        _settings.WindowWidth = width;
        _settings.WindowHeight = height;
        _appState.IsNavMenuExpanded = width >= AppSettings.DEFAULT_WINDOW_WIDTH;

        var cancellationSource = new CancellationTokenSource();

        lock (_saveGate)
        {
            _saveCancellation?.Cancel();
            _saveCancellation = cancellationSource;
        }

        _ = Task.Run(async () =>
        {
            try
            {
                try
                {
                    await Task.Delay(300, cancellationSource.Token).ConfigureAwait(false);
                    await _settings.SaveAsync().ConfigureAwait(false);
                }
                catch (OperationCanceledException) when (cancellationSource.IsCancellationRequested)
                {
                }
                catch (Exception error)
                {
                    _logger.LogError(error, "Unable to save window size");
                }
            }
            finally
            {
                lock (_saveGate)
                {
                    if (ReferenceEquals(_saveCancellation, cancellationSource))
                    {
                        _saveCancellation = null;
                    }
                }

                cancellationSource.Dispose();
            }
        });
    }
}