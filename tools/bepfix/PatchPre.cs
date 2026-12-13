using System;
using System.Linq;
using Mono.Cecil;
using Mono.Cecil.Cil;
// PatchPre <in BepInEx.Preloader.dll> <out>: drop Module.GetPEKind call (stripped mscorlib in SpeedRunners 2)
class P {
  static void Main(string[] a) {
    var m = ModuleDefinition.ReadModule(a[0]);
    int n = 0;
    foreach (var t in m.GetTypes()) foreach (var me in t.Methods) {
      if (!me.HasBody) continue;
      var il = me.Body.GetILProcessor();
      foreach (var ins in me.Body.Instructions.ToList()) {
        var mr = ins.Operand as MethodReference;
        if (mr != null && mr.Name == "GetPEKind") {
          // stack: module, &peKind, &machine -> pop x3
          ins.OpCode = OpCodes.Pop; ins.Operand = null;
          il.InsertAfter(ins, il.Create(OpCodes.Pop));
          il.InsertAfter(ins, il.Create(OpCodes.Pop));
          n++;
        }
      }
    }
    m.Write(a[1]);
    Console.WriteLine("patched " + n);
  }
}
