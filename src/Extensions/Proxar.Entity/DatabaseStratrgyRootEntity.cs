
using Proxar.Entity;
using Proxar.Entity.Interfaces;
using Proxar.MongoDBExtension.Interfaces;

namespace Proxar.ServiceCore;

public class DatabaseStratrgyRootEntity :
    EntityBase, IDatabaseStrategy,
    IFactoryEntity<DatabaseStratrgyRootEntity, ushort>
{
    public DatabaseStratrgyRootEntity(ushort databaseConfigId)
    {
        this.DatabaseConfigId = databaseConfigId;
    }

    public static DatabaseStratrgyRootEntity FractoryCreateEntity(ushort args1)
    {
        return new DatabaseStratrgyRootEntity(args1);
    }

    public int GetDatabaseId()
    {
        return DatabaseConfigId;
    }

    public void InitConfig(ushort databaseConfigId)
    {
        this.DatabaseConfigId = databaseConfigId;
    }
}