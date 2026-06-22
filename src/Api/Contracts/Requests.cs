using System.ComponentModel.DataAnnotations;
using Application.Domain;

namespace Api.Contracts;

/// <summary>Body for the synchronous execution endpoint.</summary>
public sealed record SyncOperationRequest
{
    /// <summary>The operation type to run.</summary>
    [Required]
    [EnumDataType(typeof(OperationType))]
    public OperationType Type { get; init; }

    /// <summary>Optional serialized request payload.</summary>
    public string? Payload { get; init; }
}

/// <summary>Body for the asynchronous register endpoint.</summary>
public sealed record RegisterOperationRequest
{
    [Required]
    [EnumDataType(typeof(OperationType))]
    public OperationType Type { get; init; }

    public string? Payload { get; init; }
}

/// <summary>Query parameters for the history/list endpoint.</summary>
public sealed record OperationHistoryQuery
{
    public OperationStatus? Status { get; init; }

    public OperationType? Type { get; init; }

    [Range(0, int.MaxValue)]
    public int Skip { get; init; }

    [Range(1, 200)]
    public int Take { get; init; } = 50;
}
