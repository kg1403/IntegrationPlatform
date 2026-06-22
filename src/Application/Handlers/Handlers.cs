using Application.Domain;
using Application.Options;
using Microsoft.Extensions.Options;

namespace Application.Handlers;

public sealed class DataSyncHandler(IOptions<SimulatedHandlerOptions> options)
    : SimulatedOperationHandler(options)
{
    public override OperationType Type => OperationType.DataSync;
    protected override string BuildResult(Operation operation) =>
        $"{{\"synced\":true,\"operationId\":\"{operation.Id}\"}}";
}

public sealed class FileImportHandler(IOptions<SimulatedHandlerOptions> options)
    : SimulatedOperationHandler(options)
{
    public override OperationType Type => OperationType.FileImport;
    protected override string BuildResult(Operation operation) =>
        $"{{\"imported\":true,\"rows\":128,\"operationId\":\"{operation.Id}\"}}";
}

public sealed class ReportGenerationHandler(IOptions<SimulatedHandlerOptions> options)
    : SimulatedOperationHandler(options)
{
    public override OperationType Type => OperationType.ReportGeneration;
    protected override string BuildResult(Operation operation) =>
        $"{{\"report\":\"report-{operation.Id}.pdf\"}}";
}

public sealed class WebhookDispatchHandler(IOptions<SimulatedHandlerOptions> options)
    : SimulatedOperationHandler(options)
{
    public override OperationType Type => OperationType.WebhookDispatch;
    protected override string BuildResult(Operation operation) =>
        $"{{\"dispatched\":true,\"statusCode\":200,\"operationId\":\"{operation.Id}\"}}";
}

public sealed class ExternalDataHandler(IOptions<SimulatedHandlerOptions> options)
    : SimulatedOperationHandler(options)
{
    public override OperationType Type => OperationType.ExternalData;
    protected override string BuildResult(Operation operation) =>
        $"{{\"fetched\":true,\"records\":42,\"operationId\":\"{operation.Id}\"}}";
}
