using IC.Interview.BlockchainTracker.Service.ApiModels;
using IC.Interview.BlockchainTracker.Service.BlockCypher.ApiModels;
using IC.Interview.BlockchainTracker.Service.Models;
using IC.Interview.BlockchainTracker.Service.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IC.Interview.BlockchainTracker.Service.Controllers;

[AllowAnonymous]
[ApiExplorerSettings(GroupName = "v1")]
[Consumes("application/json")]
[Produces("application/json")]
[ServiceApi]
[ApiController]
[Route("api/v1/blockchain_info")]
public sealed class BlockchainApiController : ControllerBase
{
    private readonly IBlockchainManualTracker _manualTracker;
    private readonly IBlockchainHistoryProvider _historyProvider;
    private readonly TimeProvider _timeProvider;

    public BlockchainApiController(
        IBlockchainManualTracker manualTracker,
        IBlockchainHistoryProvider historyProvider,
        TimeProvider timeProvider)
    {
        _manualTracker = manualTracker;
        _historyProvider = historyProvider;
        _timeProvider = timeProvider;
    }

    [Produces<ApiResponse<TrackNowApiError, TrackNowApiResult<BlockCypherBitcoinBlockchainResponse>>>]
    [HttpPost("bitcoin/track_now")]
    public async Task<ApiActionResult<TrackNowApiError, TrackNowApiResult<BlockCypherBitcoinBlockchainResponse>>> TrackNowBitcoinAsync(
        [FromBody] TrackNowApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _manualTracker.TrackBitcoinAsync(request.ChainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot<BlockCypherBitcoinBlockchainResponse> success => new TrackNowApiResult<BlockCypherBitcoinBlockchainResponse>
            {
                SnapshotRequestedAt = success.RequestedAt,
                BlockCypherResponse = success.RawResponse
            },
            TrackNowError error => MapTrackNowError(error)
        };
    }

    [Produces<ApiResponse<TrackNowApiError, TrackNowApiResult<BlockCypherDashBlockchainResponse>>>]
    [HttpPost("dash/track_now")]
    public async Task<ApiActionResult<TrackNowApiError, TrackNowApiResult<BlockCypherDashBlockchainResponse>>> TrackNowDashAsync(
        [FromBody] TrackNowApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _manualTracker.TrackDashAsync(request.ChainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot<BlockCypherDashBlockchainResponse> success => new TrackNowApiResult<BlockCypherDashBlockchainResponse>
            {
                SnapshotRequestedAt = success.RequestedAt,
                BlockCypherResponse = success.RawResponse
            },
            TrackNowError error => MapTrackNowError(error)
        };
    }

    [Produces<ApiResponse<TrackNowApiError, TrackNowApiResult<BlockCypherLitecoinBlockchainResponse>>>]
    [HttpPost("litecoin/track_now")]
    public async Task<ApiActionResult<TrackNowApiError, TrackNowApiResult<BlockCypherLitecoinBlockchainResponse>>> TrackNowLitecoinAsync(
        [FromBody] TrackNowApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _manualTracker.TrackLitecoinAsync(request.ChainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot<BlockCypherLitecoinBlockchainResponse> success => new TrackNowApiResult<BlockCypherLitecoinBlockchainResponse>
            {
                SnapshotRequestedAt = success.RequestedAt,
                BlockCypherResponse = success.RawResponse
            },
            TrackNowError error => MapTrackNowError(error)
        };
    }

    [Produces<ApiResponse<TrackNowApiError, TrackNowApiResult<BlockCypherBitcoinBlockchainResponse>>>]
    [HttpPost("ethereum/track_now")]
    public async Task<ApiActionResult<TrackNowApiError, TrackNowApiResult<BlockCypherEthereumBlockchainResponse>>> TrackNowEthereumAsync(
        [FromBody] TrackNowApiRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _manualTracker.TrackEthereumAsync(request.ChainId, cancellationToken);
        return result switch
        {
            BlockchainStateSnapshot<BlockCypherEthereumBlockchainResponse> success => new TrackNowApiResult<BlockCypherEthereumBlockchainResponse>
            {
                SnapshotRequestedAt = success.RequestedAt,
                BlockCypherResponse = success.RawResponse
            },
            TrackNowError error => MapTrackNowError(error)
        };
    }

    [Produces<ApiResponse<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherBitcoinBlockchainResponse>>>]
    [HttpPost("bitcoin/history")]
    public ApiActionResult<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherBitcoinBlockchainResponse>> GetBitcoinHistory(
        [FromBody] GetSnapshotHistoryRequest request,
        CancellationToken cancellationToken)
    {
        var stream = _historyProvider.GetSnapshotHistoryAsync<BlockCypherBitcoinBlockchainResponse>(
            request.ChainId,
            request.NewestSnapshotTimestamp ?? _timeProvider.GetUtcNow().UtcDateTime,
            request.Count ?? GetSnapshotHistoryRequest.DefaultCount,
            cancellationToken);

        return new GetSnapshotHistoryResult<BlockCypherBitcoinBlockchainResponse>
        {
            History = stream.Select(static snapshot
                => new SnapshotApiContainer<BlockCypherBitcoinBlockchainResponse>
                {
                    CreatedAt = snapshot.SnapshotRequestedAt,
                    Response = snapshot.ResponseDto
                })
        };
    }

    [Produces<ApiResponse<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherBitcoinBlockchainResponse>>>]
    [HttpPost("dash/history")]
    public ApiActionResult<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherDashBlockchainResponse>> GetDashHistory(
        [FromBody] GetSnapshotHistoryRequest request,
        CancellationToken cancellationToken)
    {
        var stream = _historyProvider.GetSnapshotHistoryAsync<BlockCypherDashBlockchainResponse>(
            request.ChainId,
            request.NewestSnapshotTimestamp ?? _timeProvider.GetUtcNow().UtcDateTime,
            request.Count ?? GetSnapshotHistoryRequest.DefaultCount,
            cancellationToken);

        return new GetSnapshotHistoryResult<BlockCypherDashBlockchainResponse>
        {
            History = stream.Select(static snapshot
                => new SnapshotApiContainer<BlockCypherDashBlockchainResponse>
                {
                    CreatedAt = snapshot.SnapshotRequestedAt,
                    Response = snapshot.ResponseDto
                })
        };
    }

    [Produces<ApiResponse<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherLitecoinBlockchainResponse>>>]
    [HttpPost("litecoin/history")]
    public ApiActionResult<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherLitecoinBlockchainResponse>> GetLitecoinHistory(
        [FromBody] GetSnapshotHistoryRequest request,
        CancellationToken cancellationToken)
    {
        var stream = _historyProvider.GetSnapshotHistoryAsync<BlockCypherLitecoinBlockchainResponse>(
            request.ChainId,
            request.NewestSnapshotTimestamp ?? _timeProvider.GetUtcNow().UtcDateTime,
            request.Count ?? GetSnapshotHistoryRequest.DefaultCount,
            cancellationToken);

        return new GetSnapshotHistoryResult<BlockCypherLitecoinBlockchainResponse>
        {
            History = stream.Select(static snapshot
                => new SnapshotApiContainer<BlockCypherLitecoinBlockchainResponse>
                {
                    CreatedAt = snapshot.SnapshotRequestedAt,
                    Response = snapshot.ResponseDto
                })
        };
    }

    [Produces<ApiResponse<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherEthereumBlockchainResponse>>>]
    [HttpPost("ethereum/history")]
    public ApiActionResult<ApiErrorCode, GetSnapshotHistoryResult<BlockCypherEthereumBlockchainResponse>> GetEthereumHistory(
        [FromBody] GetSnapshotHistoryRequest request,
        CancellationToken cancellationToken)
    {
        var stream = _historyProvider.GetSnapshotHistoryAsync<BlockCypherEthereumBlockchainResponse>(
            request.ChainId,
            request.NewestSnapshotTimestamp ?? _timeProvider.GetUtcNow().UtcDateTime,
            request.Count ?? GetSnapshotHistoryRequest.DefaultCount,
            cancellationToken);

        return new GetSnapshotHistoryResult<BlockCypherEthereumBlockchainResponse>
        {
            History = stream.Select(static snapshot
                => new SnapshotApiContainer<BlockCypherEthereumBlockchainResponse>
                {
                    CreatedAt = snapshot.SnapshotRequestedAt,
                    Response = snapshot.ResponseDto
                })
        };
    }

    private static ApiError<TrackNowApiError> MapTrackNowError(TrackNowError error) => error switch
    {
        TrackNowError.UnsupportedChain => Error(TrackNowApiError.UnsupportedChain, $"Requested chain is not supported."),
        TrackNowError.Busy => Error(TrackNowApiError.Busy, "Blockchain tracker is busy now, try again later."),
        TrackNowError.BlockCypherCallError => Error(TrackNowApiError.InternalError, "An error occurred during BlockCypher API call, try again later."),
        TrackNowError.InternalError => Error(TrackNowApiError.InternalError, "Unexpected internal error"),
        _ => throw new ArgumentOutOfRangeException(null)
    };
    private static ApiError<TError> Error<TError>(TError code, string details)
        where TError : unmanaged, Enum, IConvertible
        => new()
        {
            Code = code,
            Details = details
        };
}
