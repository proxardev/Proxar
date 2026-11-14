using Proxar.Tasks;

namespace Proxar.MongoDBExtension;

internal sealed class SingleThreadAsyncReaderWriterLock
{
    private int state = 0; // >0 = readers, -1 = writer

    private readonly Queue<(ZFTask, int)> waiters = new();
    private const int typeRead = 0;
    private const int typeWrite = 1;


    #region Read Lock

    public async ZFTask EnterReadLockAsync()
    {
        // 有写者在处理，排队
        if (state < 0)
        {
            var task = ZFTask.CreateZFTask();
            waiters.Enqueue((task, typeRead));
            await task;
        }

        state++;
    }

    public void ExitReadLock()
    {
        state--;

        if (state == 0)
        {
            WakeUpWaiters();
        }
    }

    #endregion

    #region Write Lock

    public async ZFTask EnterWriteLockAsync()
    {
        // 有读者或其他写者，排队
        if (state != 0)
        {
            var task = ZFTask.CreateZFTask();
            waiters.Enqueue((task, typeWrite));
            await task;
        }
        state = -1;
    }

    public void ExitWriteLock()
    {
        state = 0;
        WakeUpWaiters();
    }

    #endregion

    #region Wakeup

    private void WakeUpWaiters()
    {
        var count = waiters.Count;
        if (count == 0)
        {
            return;
        }
        var (_, firstType) = waiters.Peek();
        for (int i = 0; i < count; i++)
        {
            var (task, type) = waiters.Peek();
            if (type != firstType)
            {
                break;
            }
            waiters.Dequeue();
            task.SetResult();
            if (firstType == typeWrite)
            {
                break;
            }
        }
    }

    #endregion
}