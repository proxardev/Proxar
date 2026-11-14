using Proxar.Tasks;

namespace Proxar.MongoDBExtension.Interfaces;

public interface IMongoDocumentContainer
{
    public T? GetChild<T>(long id) where T : class, IMongoDocument;

    public ZFTask<T?> LoadChild<T>(long id) where T : class, IMongoDocument;

    public long GetMongoDBConfigId();
}
