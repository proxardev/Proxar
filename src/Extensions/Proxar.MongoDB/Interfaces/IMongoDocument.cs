namespace Proxar.MongoDBExtension.Interfaces;

public interface IMongoDocument
{
    public MongoDocStatus MongoDocStatus { get; set; }

    public long DocId { get; set; }

    public long GetDocId();
    public long SetDocId();
}
