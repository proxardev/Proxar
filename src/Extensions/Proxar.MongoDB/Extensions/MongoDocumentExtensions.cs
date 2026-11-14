using MongoDB.Bson;
using Proxar.MongoDBExtension.Interfaces;

namespace Proxar.MongoDBExtension.Extensions;

public static class MongoDocumentExtensions
{
    private static void SetFlag(this IMongoDocument self, MongoDocStatus flag)
    {
        self.MongoDocStatus |= flag;
    }

    private static void RemoveFlag(this IMongoDocument self, MongoDocStatus flag)
    {
        self.MongoDocStatus &= ~flag;
    }

    private static bool HasFlag(this IMongoDocument self, MongoDocStatus flag)
    {
        return (self.MongoDocStatus & flag) == flag;
    }


    public static void SetRemoveMongoDoc(this IMongoDocument self)
    {
        self.SetFlag(MongoDocStatus.Delete);
    }

    public static void SetCancelRemoveMongoDoc(this IMongoDocument self)
    {
        self.RemoveFlag(MongoDocStatus.Delete);
    }

    internal static DataBaseDataType GetSaveData(this IMongoDocument self)
    {
        var entity = self.GetHostEntity();
        var databaseConfigId = entity.GetDatabaseConfigId();
        var collectionName = entity.GetCollectionName();
        if (entity.HasFlag(EntityStatus.IsDBDelete))
        {
            var type = DatabaseCommandType.Delete;
            return (databaseConfigId, collectionName, entity.Id, null, type);
        }
        var data = entity.ToBsonDocument();
        return (databaseConfigId, collectionName, entity.Id, data, DatabaseCommandType.Save);
    }

    internal static bool ValidSetDirty(this IMongoDocument self)
    {
        return self.HasFlag(MongoDocStatus.Delete) || self.HasFlag(MongoDocStatus.Save);
    }

    internal static void SetNotDirty(this IMongoDocument self)
    {
        self.RemoveFlag(MongoDocStatus.Delete);
        self.RemoveFlag(MongoDocStatus.Save);
    }
}