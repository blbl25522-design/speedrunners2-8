using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
// PatchBep <in BepInEx.dll> <out>: make Chainloader.IsHeadless return false (SystemInfo.graphicsDeviceID is stripped in SpeedRunners 2)
class P {
  static void Main(string[] a) {
    var m = ModuleDefinition.ReadModule(a[0]);
    var t = m.GetType("BepInEx.Bootstrap.Chainloader");
    var g = t.Properties.First(p => p.Name == "IsHeadless").GetMethod;
    g.Body.Instructions.Clear(); g.Body.ExceptionHandlers.Clear(); g.Body.Variables.Clear();
    var il = g.Body.GetILProcessor();
    il.Emit(OpCodes.Ldc_I4_0); il.Emit(OpCodes.Ret);
    m.Write(a[1]);
    Console.WriteLine("patched");
  }
}
