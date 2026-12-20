using System;
using Mark8Comic.Core.Assembler;

namespace Mark8Comic.Core.Tests
{
    // 汇编器行为用例：标号（前向/后向引用）、ORG/EQU/DB/DW、各种进制的字面量、
    // 表达式、清单输出和带行号的报错。
    internal static class AssemblerTests
    {
        private static void Assert(bool cond, string what)
        {
            if (!cond) throw new Exception(what);
        }

        private static void AssertEq(long actual, long expected, string what)
        {
            if (actual != expected) throw new Exception(what + "：期望 " + expected + "，实际 " + actual);
        }

        private static AssembleResult Asm(params string[] lines)
        {
            return new Assembler8008().Assemble(lines);
        }

        private static byte[] Ok(params string[] lines)
        {
            AssembleResult r = Asm(lines);
            Assert(r.Success, "汇编失败：" + string.Join("; ", r.Errors));
            return r.Bytes;
        }

        private static void Fail(string what, params string[] lines)
        {
            AssembleResult r = Asm(lines);
            Assert(!r.Success, what + "：应当报错，却汇编成功了");
            Assert(r.Errors.Length > 0 && r.Errors[0].Contains("第 "), "错误信息要带行号：" + string.Join("; ", r.Errors));
            Assert(r.Bytes.Length == 0 && r.Listing.Length == 0, "出错时 Bytes 和 Listing 应为空");
        }

        // ---------- 标号 ----------

        [CoreTest]
        public static void BackwardReference()
        {
            byte[] b = Ok(
                "LOOP:  MVI A,1",
                "      DCR B",
                "      JNZ LOOP",   // 后向引用
                "      HLT");
            AssertEq(b.Length, 7, "MVI(2)+DCR(1)+JNZ(3)+HLT(1)");
            AssertEq(b[3], 0x48, "JNZ 操作码");
            AssertEq(b[4], 0x00, "JNZ 低字节 = LOOP 的低 8 位");
            AssertEq(b[5], 0x00, "JNZ 高字节");
        }

        [CoreTest]
        public static void ForwardReference()
        {
            byte[] b = Ok(
                "      JNZ DONE",   // 前向引用
                "      HLT",
                "DONE: MVI A,7",    // 前向引用的标号在后面定义
                "      HLT");
            AssertEq(b.Length, 7, "JNZ(3)+HLT(1)+MVI(2)+HLT(1)");
            AssertEq(b[1], 0x04, "JNZ 指向 DONE=0004H");
        }

        [CoreTest]
        public static void LabelsWithoutColonAndOnTheirOwnLine()
        {
            byte[] b = Ok(
                "START  MVI A,1",   // 无冒号标签
                "HERE:",            // 独占一行的标签
                "      HLT");
            AssertEq(b.Length, 3, "MVI(2)+HLT(1)");
        }

        [CoreTest]
        public static void CaseInsensitiveSymbolsAndMnemonics()
        {
            byte[] b = Ok(
                "loop: mvi a,5",
                "      jnz LOOP",
                "      hlt");
            AssertEq(b.Length, 6, "小写也能汇编");
        }

        [CoreTest]
        public static void DuplicateAndReservedLabelsAreRejected()
        {
            Fail("重复标号要报错", "X: HLT", "X: HLT");
            Fail("用助记符当标号要报错", "MVI: HLT");
            Fail("用寄存器名当标号要报错", "A: HLT");
        }

        // ---------- ORG / EQU / DB / DW ----------

        [CoreTest]
        public static void OrgMovesTheCounter()
        {
            AssembleResult r = Asm(
                "      MVI A,1",
                "      ORG 100H",
                "MSG:  DB 'H'");
            Assert(r.Success, string.Join("; ", r.Errors));
            AssertEq(r.StartAddress, 0, "从 0 开始");
            AssertEq(r.Bytes.Length, 0x101, "镜像铺到 100H（中间填 0）");
            AssertEq(r.Bytes[0], 0x06, "MVI A 操作码");
            AssertEq(r.Bytes[0x100], 0x48, "ORG 100H 后 DB 'H' 落在 100H（'H'=48H）");
        }

        [CoreTest]
        public static void EquDefinesConstants()
        {
            byte[] b = Ok(
                "TTY   EQU 3",
                "      MVI A,TTY AND 0FFH",
                "      OUT TTY",
                "      HLT");
            AssertEq(b.Length, 4, "MVI(2)+OUT(1)+HLT(1)");
            AssertEq(b[1], 3, "EQU 常量进立即数");
            AssertEq(b[2], 0x57, "OUT 3 = 57H");
        }

        [CoreTest]
        public static void EquFromLabelArithmetic()
        {
            byte[] b = Ok(
                "MSG:  DB 'A','B'",
                "ENDMSG EQU MSG+2",   // EQU 引用前面的标号
                "      MVI A,ENDMSG-MSG",
                "      HLT");
            AssertEq(b[3], 2, "ENDMSG-MSG = 2（b[2] 是 MVI 的操作码）");
        }

        [CoreTest]
        public static void DbEmitsBytes()
        {
            byte[] b = Ok(
                "MSG:  DB 'H','E',12O,1010B,10,0FFH",
                "      HLT");
            AssertEq(b.Length, 7, "DB 6 项 + HLT");
            AssertEq(b[0], 0x48, "'H'");
            AssertEq(b[1], 0x45, "'E'");
            AssertEq(b[2], 10, "12O 八进制 = 10");
            AssertEq(b[3], 10, "1010B 二进制 = 10");
            AssertEq(b[4], 10, "十进制 10");
            AssertEq(b[5], 0xFF, "0FFH");
        }

        [CoreTest]
        public static void DwEmitsLittleEndianAddresses()
        {
            // JMP/CALL 的地址是低字节在前（facts F-342），DW 保持同一风格
            byte[] b = Ok(
                "TGT:  DW 0123H",
                "      HLT");
            AssertEq(b.Length, 3, "DW(2)+HLT");
            AssertEq(b[0], 0x23, "低字节在前");
            AssertEq(b[1], 0x01, "高 6 位");
        }

        [CoreTest]
        public static void DwOfLabelsPicksUpForwardAddresses()
        {
            byte[] b = Ok(
                "      MVI A,1",
                "VEC:  DW HANDLER",   // 前向引用
                "      HLT",
                "HANDLER: MVI A,2",
                "      RET");
            AssertEq(b[2], 0x05, "HANDLER = 0005H 的低字节");
            AssertEq(b[3], 0x00, "高字节");
        }

        // ---------- 各种进制的字面量 ----------

        [CoreTest]
        public static void AllNumberLiteralForms()
        {
            byte[] b = Ok(
                "      MVI A,255",        // 十进制
                "      MVI A,0FFH",       // H 后缀十六进制（手册写法）
                "      MVI A,0FFh",       // 大小写
                "      MVI A,0xFF",       // 0x 前缀
                "      MVI A,377O",       // O 后缀八进制
                "      MVI A,377Q",       // Q 后缀八进制
                "      MVI A,0377",       // 前导 0 八进制
                "      MVI A,11111111B",  // B 后缀二进制
                "      MVI A,0b11111111", // 0b 前缀二进制
                "      MVI A,'~'",        // 字符字面量（~ = 7EH）
                "      HLT");
            AssertEq(b.Length, 21, "10 条 MVI + HLT");
            for (int i = 0; i < 9; i++)
            {
                AssertEq(b[i * 2 + 1], 0xFF, "第 " + (i + 1) + " 种写法的值");
            }
            AssertEq(b[19], 0x7E, "字符字面量 '~' 是 7EH");
        }

        [CoreTest]
        public static void CharacterLiterals()
        {
            byte[] b = Ok("      DB 'A','0',' ',0", "      HLT");
            AssertEq(b[0], 0x41, "'A'");
            AssertEq(b[1], 0x30, "'0'");
            AssertEq(b[2], 0x20, "' '");
        }

        [CoreTest]
        public static void Expressions()
        {
            byte[] b = Ok(
                "A1    EQU 100H",
                "      MVI A,A1 SHR 8",       // 1
                "      MVI A,A1 AND 0FFH",    // 0
                "      MVI A,2*3+1",          // 7
                "      MVI A,(4+1)/2",        // 2
                "      MVI A,10 MOD 3",       // 1
                "      MVI A,1 SHL 3",        // 8
                "      MVI A,8 SHR 2",        // 2
                "      MVI A,-1",             // FF
                "      MVI A,5 OR 2",         // 7
                "      HLT");
            AssertEq(b[1], 1, "SHR");
            AssertEq(b[3], 0, "AND");
            AssertEq(b[5], 7, "* +");
            AssertEq(b[7], 2, "()");
            AssertEq(b[9], 1, "MOD");
            AssertEq(b[11], 8, "SHL");
            AssertEq(b[13], 2, "SHR");
            AssertEq(b[15], 0xFF, "一元负号");
            AssertEq(b[17], 7, "OR");
        }

        // ---------- 清单 ----------

        [CoreTest]
        public static void ListingShowsAddressBytesSource()
        {
            AssembleResult r = Asm(
                "LOOP: MVI A,1",
                "      DCR B",
                "      JNZ LOOP");
            Assert(r.Success, string.Join("; ", r.Errors));
            AssertEq(r.Listing.Length, 3, "每条产生字节的语句一行");
            Assert(r.Listing[0].StartsWith("0000  06 01"), "第一行：地址 0000，字节 06 01，实际 '" + r.Listing[0] + "'");
            Assert(r.Listing[0].Contains("MVI A,1"), "清单带源码");
            Assert(r.Listing[2].StartsWith("0003  48 00 00"), "第三行：JNZ");
        }

        // ---------- 报错（都要带行号） ----------

        [CoreTest]
        public static void ErrorsCarryLineNumbers()
        {
            AssembleResult r = Asm(
                "      MVI A,1",
                "      JNZ NOWHERE",   // 第 2 行：未定义符号
                "      BOGUS X",       // 第 3 行：未知助记符
                "      MOV M,M",       // 第 4 行
                "      INR A",         // 第 5 行
                "      DB 'AB'",       // 第 6 行
                "      MVI A,300",     // 第 7 行
                "      JMP 0FFFFH",    // 第 8 行
                "      RST 9",         // 第 9 行
                "      MVI A,1 2 3");  // 第 10 行
            Assert(!r.Success, "以上错误加起来必须让汇编失败");
            Assert(r.Errors.Length >= 7, "至少 7 条错误，实际 " + r.Errors.Length);
            bool hasLine2 = false, hasLine9 = false;
            foreach (string e in r.Errors)
            {
                if (e.Contains("第 2 行")) hasLine2 = true;
                if (e.Contains("第 9 行")) hasLine9 = true;
            }
            Assert(hasLine2, "第 2 行的未定义符号要报行号：" + string.Join("; ", r.Errors));
            Assert(hasLine9, "第 9 行的 RST 9 要报行号");
        }

        [CoreTest]
        public static void OrgEquExpressionErrorsAreReported()
        {
            Fail("ORG 超范围", "      ORG 0FFFFH");
            Fail("EQU 没有标号", "      EQU 5");
            Fail("EQU 引用未定义符号", "      X EQU Y+1");
            Fail("DB 超字节范围", "      DB 300");
            Fail("DW 超地址范围", "      DW 0FFFFH");
            Fail("字符字面量不闭合", "      DB 'A");
            Fail("字符字面量太长", "      DB 'AB'");
            Fail("未知助记符", "      XYZ A");
            Fail("MOV 缺操作数", "      MOV A");
            Fail("OUT 超范围", "      OUT 40");
        }

        [CoreTest]
        public static void CommentOnlyLinesProduceNothing()
        {
            byte[] b = Ok(
                "; 这是整行注释",
                "      MVI A,1 ; 行尾注释，还可以带 'q' 字面量样子",
                "",
                "      HLT");
            AssertEq(b.Length, 3, "注释不产生字节");
        }

        [CoreTest]
        public static void EndStopsAssembly()
        {
            byte[] b = Ok(
                "      MVI A,1",
                "      END",
                "      这行根本不会被看");
            AssertEq(b.Length, 2, "END 之后忽略");
        }
    }
}
