namespace Proxar.MongoDBExtension;

internal enum DatabaseCommandType
{
    None,
    Query,
    Save,
    Delete,
    QueryDocumentId,
}