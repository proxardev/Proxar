
using Proxar.MongoDBExtension.Interfaces;
using System.Diagnostics.CodeAnalysis;

namespace Proxar.MongoDBExtension;

public static class FunctionConfig
{
    [AllowNull]
    public static Func<long, IMongoDocument> GetMongoDBDocumentEntityDelegate { get; private set; }

    private static bool haveSetMongoDBDocumentEntityDelegate = false;

    public static void SetMongoDBDocumentEntityDelegate(Func<long, IMongoDocument> func)
    {
        if (haveSetMongoDBDocumentEntityDelegate)
        {
            return;
        }
        haveSetMongoDBDocumentEntityDelegate = true;
        GetMongoDBDocumentEntityDelegate = func;
    }
}