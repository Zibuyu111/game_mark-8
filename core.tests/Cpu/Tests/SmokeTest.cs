using System;
using Mark8Comic.Core.Assembler;
using Mark8Comic.Core.Intel8008;
using Mark8Comic.Core.Runtime8008;

namespace Mark8Comic.Core.Tests
{
    internal static class SmokeTest
    {
        [CoreTest]
        public static void AssemblesMovA()
        {
            AssembleResult r = new Assembler8008().Assemble(new[] { "MOV A,B" });
            if (!r.Success) throw new Exception(string.Join(";", r.Errors));
            if (r.Bytes.Length != 1 || r.Bytes[0] != 0xC1) throw new Exception("MOV A,B != C1: " + r.Bytes[0].ToString("X2"));
        }

        [CoreTest]
        public static void AddsTwoRegisters()
        {
            Machine8008 m = new Machine8008();
            Cpu8008 cpu = new Cpu8008(m);
            m.Memory[0] = 0x06; m.Memory[1] = 40;  // MVI A,40
            m.Memory[2] = 0x0E; m.Memory[3] = 2;   // MVI B,2
            m.Memory[4] = 0x81;                    // ADD B
            m.Memory[5] = 0x00;                    // HLT
            long used = cpu.Run(1000);
            if (cpu.GetReg(Reg8008.A) != 42) throw new Exception("A=" + cpu.GetReg(Reg8008.A));
            if (used != 8 + 8 + 5 + 4) throw new Exception("states=" + used);
            if (!cpu.IsHalted) throw new Exception("not halted");
        }
    }
}
