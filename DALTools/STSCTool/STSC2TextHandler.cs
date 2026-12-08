using DALLib.File;
using DALLib.Scripting;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace STSCTool
{
    /// <summary>
    /// STSC2（Date A Live: Ren Dystopia 等新格式脚本）→ 文本
    /// 输出格式与 STSCFile 版本保持一致，便于复用同一套提取脚本：
    ///   MesTitle(CHAR_&lt;id&gt;)
    ///   PlayVoice(1, 1, "0011_09_001")
    ///   Mes(1, 1, "台词")
    /// </summary>
    public class STSC2TextHandler
    {
        public static string[] ConvertToText(STSC2File file)
        {
            var strings = new List<string>();
            if (file.Sequence == null || file.Sequence.Lines == null)
                return strings.ToArray();

            foreach (var line in file.Sequence.Lines)
            {
                switch (line.Name)
                {
                    case "Name / NameOff":
                        {
                            var node = line.arguments.Count > 0 ? line.arguments[0] as STSC2Node : null;
                            if (node?.Value != null)
                                strings.Add($"MesTitle(CHAR_{Convert.ToInt32(node.Value)})");
                            break;
                        }
                    case "MesVoice+ 2/Idx":
                        {
                            // 参数: byte(2=普通/1=索引?), node(索引), node(语音 id 字符串)
                            var node = line.arguments.Count > 2 ? line.arguments[2] as STSC2Node : null;
                            var voice = node?.Value as string;
                            if (!string.IsNullOrEmpty(voice))
                                strings.Add($"PlayVoice(1, 1, \"{voice}\")");
                            break;
                        }
                    case "Mes":
                        {
                            var text = line.arguments.Count > 3 ? line.arguments[3] as string : null;
                            strings.Add($"Mes(1, 1, \"{Escape(text ?? string.Empty)}\")");
                            break;
                        }
                }
            }
            return strings.ToArray();
        }

        /// <summary>转义引号与换行，保持单行可被解析器按 "Mes(...)" 读取</summary>
        private static string Escape(string text)
        {
            var sb = new StringBuilder(text.Length + 8);
            foreach (var c in text)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\r': break;
                    case '\n': sb.Append("\\n"); break;
                    case '\u3000': sb.Append(' '); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }
}
