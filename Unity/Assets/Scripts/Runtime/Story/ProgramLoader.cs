using System;
using System.IO;
using System.Text;
using Mark8Comic.Core.Programs;
using Newtonsoft.Json;

namespace Mark8Comic.Runtime.Story
{
    /// <summary>program.json 的结构不对时抛出，Message 里带是哪一条。</summary>
    public sealed class ProgramFormatException : Exception
    {
        public ProgramFormatException(string message) : base(message) { }
        public ProgramFormatException(string message, Exception inner) : base(message, inner) { }
    }

    /// <summary>用 Newtonsoft 把 program/program.json 的文本转成 Core/Programs 的模型，并检查结构。</summary>
    public static class ProgramLoader
    {
        public static ProgramSet Parse(string json)
        {
            ProgramSet set;
            try
            {
                set = JsonConvert.DeserializeObject<ProgramSet>(json);
            }
            catch (JsonException ex)
            {
                throw new ProgramFormatException("program.json 无法解析：" + ex.Message, ex);
            }
            if (set == null) throw new ProgramFormatException("program.json 为空。");
            if (set.schemaVersion != 1)
            {
                throw new ProgramFormatException("program.json 的 schemaVersion 不认识：期望 1，实际 " + set.schemaVersion + "。");
            }
            if (set.programs == null || set.programs.Count == 0) throw new ProgramFormatException("program.json 里没有程序。");
            var all = new StringBuilder();
            foreach (var program in set.programs)
            {
                if (program == null) continue;
                foreach (var problem in program.Validate())
                {
                    if (all.Length > 0) all.Append("；");
                    all.Append(problem);
                }
            }
            if (all.Length > 0) throw new ProgramFormatException("program.json 结构不对：" + all);
            return set;
        }

        public static ProgramSet ParseFile(string path)
        {
            return Parse(File.ReadAllText(path));
        }
    }
}
