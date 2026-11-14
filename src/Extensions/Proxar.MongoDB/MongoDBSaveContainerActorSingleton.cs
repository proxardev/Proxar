using Proxar.ActorSingletonCore;
using Proxar.Core;
using Proxar.MongoDBExtension.Interfaces;
using Proxar.ServiceCore;
using Proxar.Timer;
using Proxar.Utilities;
namespace Proxar.MongoDBExtension;




public sealed class MongoDBSaveContainerActorSingleton :
    ActorSingleton<MongoDBSaveContainerActorSingleton>,
    ISingletonInitializer
{
    private Queue<long> collectQueue = new();
    private HashSet<long> collectSet = new();
    private Queue<long> processingQueue = new();
    private HashSet<long> processingSet = new();
    private bool processing = false;
    private bool needContinueProcess = false;
    private SaveProcessMode mode = SaveProcessMode.Partial;
    private Queue<DataBaseDataType> immediateData = new();


    public override void Dispose()
    {
    }

    public void Enter(long intsId)
    {
        if (collectSet.Contains(intsId)
            || processingSet.Contains(intsId))
        {
            return;
        }
        collectSet.Add(intsId);
        collectQueue.Enqueue(intsId);
    }

    public void NowSave(long instId)
    {
        collectSet.Remove(instId);
        processingSet.Remove(instId);
        SaveEntity(instId);
    }

    public void Initialize()
    {
        TimerActorSingleton.Current.IntervalTimerCall(1000 * ServiceDatabaseConfig.ServiceEntitySaveCycle,
                this.StartSaveLoop);
    }

    private void StartSaveLoop()
    {
        if (processing)
        {
            this.needContinueProcess = true;
            return;
        }
        processing = true;
        SwapHelper.Swap(ref this.collectSet, ref this.processingSet);
        SwapHelper.Swap(ref this.collectQueue, ref this.processingQueue);
        this.SaveLoop();
    }

    private void SaveLoop()
    {
        var cnt = processingQueue.Count;
        if (this.mode == SaveProcessMode.Partial)
        {
            cnt = Math.Min(ServiceDatabaseConfig.ServiceEntityPerSaveCnt,
                processingQueue.Count);
        }
        var processingList = new List<DataBaseDataType>();
        var entityList = new List<IMongoDocument>();
        DataBaseDataType data;
        for (int i = 0; i < cnt; i++)
        {
            var instId = processingQueue.Dequeue();

            if (!this.processingSet.Contains(instId))
            {
                continue;
            }
            var entity = FunctionConfig.GetMongoDBDocumentEntityDelegate(instId);
            if (entity == null)
            {
                continue;
            }
            if (!entity.ValidSetDirty())
            {
                continue;
            }
            entityList.Add(entity);
            data = entity.GetSaveData();
            processingList.Add(data);
        }

        var mongoDBServiceId = Service.GetUniqueService<MongoDBService>();
        var mongoDBServiceProxy = Service.GetServiceProxy<MongoDBServiceProxy>(mongoDBServiceId);
        mongoDBServiceProxy.Raw.ReceiveSaveData(processingList);

        foreach (var entity in entityList)
        {
            entity.SetNotDirty();
        }

        if (processingQueue.Count > 0)
        {
            Service.NextFrame(this.SaveLoop);
            return;
        }
        this.processingSet.Clear();
        processing = false;
        if (needContinueProcess)
        {
            StartSaveLoop();
        }
    }

    private void SaveEntity(long entityInstId)
    {
        var entity = FunctionConfig.GetMongoDBDocumentEntityDelegate(entityInstId);
        if (entity == null)
        {
            return;
        }
        if (!entity.ValidSetDirty())
        {
            return;
        }
        var processingList = new List<DataBaseDataType>();
        var mongoDBServiceId = Service.GetUniqueService<MongoDBService>();
        var data = entity.GetSaveData();
        processingList.Add(data);
        var mongoDBServiceProxy = Service.GetServiceProxy<MongoDBServiceProxy>(mongoDBServiceId);
        mongoDBServiceProxy.Raw.ReceiveSaveData(processingList);
        entity.SetNotDirty();
    }


    public void NowSaveAll()
    {
        var oldMode = this.mode;
        this.mode = SaveProcessMode.Full;
        if (processing)
        {
            foreach (var instId in this.collectQueue)
            {

                this.processingQueue.Enqueue(instId);
            }
            this.processingSet.UnionWith(this.collectSet);
            this.collectQueue.Clear();
            this.collectSet.Clear();
            this.SaveLoop();
        }
        else
        {
            this.StartSaveLoop();
        }
        this.mode = oldMode;
    }
}