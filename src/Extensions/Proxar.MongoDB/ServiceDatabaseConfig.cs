
namespace Proxar.MongoDBExtension;

public static class ServiceDatabaseConfig
{
    public static int MaxUpwardSearchDocDepth = 100_000;
    public static int ServiceEntitySaveCycle = 60 * 5;

    /// <summary>
    /// service中每次执行保存，保存的entity数量
    /// </summary>
    public static int ServiceEntityPerSaveCnt = 10;

    public static int PerLoadCntOnLoadAll = 100;
}