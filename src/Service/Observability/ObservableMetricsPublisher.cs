using IC.Interview.BlockchainTracker.Infrastructure.PostgreSql;
using IC.Interview.BlockchainTracker.Service.Repositories;

namespace IC.Interview.BlockchainTracker.Service.Observability;

public sealed class ObservableMetricsPublisher : BackgroundService
{
    private readonly IPostgreSqlPrimaryContextFactory _postgresPrimary;
    private readonly IBlockchainDataRepository _dataRepository;
    private readonly IApplicationMetrics _applicationMetrics;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ObservableMetricsPublisher> _logger;

    public ObservableMetricsPublisher(
        IPostgreSqlPrimaryContextFactory postgresPrimary,
        IBlockchainDataRepository dataRepository,
        IApplicationMetrics applicationMetrics,
        TimeProvider timeProvider,
        ILogger<ObservableMetricsPublisher> logger)
    {
        _postgresPrimary = postgresPrimary;
        _dataRepository = dataRepository;
        _applicationMetrics = applicationMetrics;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(15), _timeProvider);
        do
        {
            try
            {
                await CollectAndPushMetricsAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "An error occurred during observable metrics pushing");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task CollectAndPushMetricsAsync(CancellationToken cancellationToken)
    {
        await using var contextOwner = await _postgresPrimary.CreateNonTransactionalAsync(cancellationToken);

        var lastHeights = await _dataRepository.GetLastKnownHeightForAllAsync(
            contextOwner.Context,
            cancellationToken);

        _applicationMetrics.PushLastKnownHeightPerChain(lastHeights);
    }
}
