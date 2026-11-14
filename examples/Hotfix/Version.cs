
/*
 * 定义热更的版本
 * 每次热更，都需要将GetHotfixVersion返回的版本提高，已经被热更的版本，不会再次执行
 */
namespace Hotfix;

public static class Version
{
    public static int GetHotfixVersion()
    {
        return 7;
    }
}