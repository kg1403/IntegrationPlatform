namespace Application.Domain;

/// <summary>Catalogue of supported integration operation types.</summary>
public enum OperationType
{
    DataSync = 0,
    FileImport = 1,
    ReportGeneration = 2,
    WebhookDispatch = 3,
    ExternalData = 4
}
