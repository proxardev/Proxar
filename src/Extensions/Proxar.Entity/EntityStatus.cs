
namespace Proxar.Entity;

[Flags]
public enum EntityStatus : ushort
{
    None = 0,
    IsFromPool = 1,
    IsRegister = 1 << 1,
    IsComponentFlag = 1 << 2,
    IsCreated = 1 << 3,
    IsNew = 1 << 4,

    IsDBSave = 1 << 5,
    IsDBDelete = 1 << 6,
}