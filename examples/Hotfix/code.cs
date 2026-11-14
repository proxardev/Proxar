//namespace Hotfix;

//// 新建类库项目 Hotfix.OrderPrice.dll
//// 仅引用 HarmonyLib + 主程序契约 DLL
//using HarmonyLib;
//using ZS;


//[Hotfix]   // 上面定义的标记
//[HarmonyPatch(typeof(TestInfo), nameof(TestInfo.TestFunc))]
//public class OrderPricePatch
//{
//    // 把 OrderService.GetPrice 实例方法整体换掉
//    [HarmonyPrefix]
//    public static bool Prefix(TestInfo __instance, int qty, ref int __result)
//    {
//        __result = qty * 6;   // 新逻辑
//        Console.WriteLine("asd222asdas22dasd");
//        return false;            // 不执行原方法
//    }
//}
//[Hotfix]   // 上面定义的标记
//[HarmonyPatch(typeof(TestInfo), nameof(TestInfo.TestFunc2))]
//public class OrderPricePatch2
//{
//    // 把 OrderService.GetPrice 实例方法整体换掉
//    [HarmonyPrefix]
//    public static bool Prefix(TestInfo __instance, int qty, ref int __result)
//    {
//        __result = qty * 6;   // 新逻辑
//        Console.WriteLine("2222222222222222222222222");
//        return false;            // 不执行原方法
//    }
//}