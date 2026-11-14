namespace Proxar.MongoDBExtension.Interfaces;



[Flags]
public enum MongoDocStatus : byte
{
    Save = 1 << 0,
    Delete = 1 << 1,
}