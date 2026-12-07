namespace TenderLens.Contracts;

public sealed record DocumentIdentity(
    string SourceSystem,
    string SourceDocumentId,
    string ContentChecksum,
    string ObjectStorageKey);
