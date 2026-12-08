using DALLib.Exceptions;
using DALLib.File;
using DALLib.Scripting;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Xml;

namespace STSCTool
{
    public class Program
    {
        static void Main(string[] args)
        {
            // Language
            CultureInfo.DefaultThreadCurrentCulture = new CultureInfo("en-US");
            CultureInfo.DefaultThreadCurrentUICulture = new CultureInfo("en-US");
            if (args.Length == 0)
            {
                Console.WriteLine("Error: Not Enough Arguments!");
                Console.WriteLine("  STSCTool {.bin/.txt}");
                Console.ReadKey(true);
                return;
            }
            STSCMacros.Fill();
            for (int i = 0; i < args.Length; ++i)
            {
                var file = new STSCFile();
                if (Path.GetExtension(args[i]) == ".bin")
                {
                    // 新版 STSC2（Ren Dystopia 等）：走 STSC2File
                    if (IsSTSC2(args[i]))
                    {
                        try
                        {
                            var script2 = new STSC2File();
                            script2.Load(args[i]);
                            File.WriteAllLines(Path.ChangeExtension(args[i], ".txt"),
                                STSC2TextHandler.ConvertToText(script2), Encoding.UTF8);
                            Console.WriteLine("STSC2: {0} -> .txt", Path.GetFileName(args[i]));
                        }
                        catch (Exception e)
                        {
                            Console.WriteLine("Error (STSC2): {0}", e.Message);
                        }
                        continue;
                    }

                    bool parsed = true;
                    try
                    {
                        file.Load(args[i]);
                    }catch (STSCDisassembleException e)
                    {
                        Console.WriteLine("Error: {0}.", e.Message);
                        Console.WriteLine("This usually means the Script is corrupt or one or more STSCFile's definitions are incorrect.");
                        Console.WriteLine("or the opcode being read is not yet implemented");
                        Console.WriteLine("Please check the output file for finding out what instruction went wrong.");
                        Console.WriteLine("Disassembler must abort now!");
                        parsed = false;
                        if (args.Length == 1)
                            Console.ReadKey(true);
                    }
                    if (!parsed)
                    {
                        // 只写 .partial.txt 便于排查，不产出“看起来正常”的残缺 txt
                        File.WriteAllLines(Path.ChangeExtension(args[i], ".partial.txt"),
                            STSCTextHandler.ConvertToText(file), Encoding.UTF8);
                        continue;
                    }
                    File.WriteAllLines(Path.ChangeExtension(args[i], ".txt"), STSCTextHandler.ConvertToText(file), Encoding.UTF8);
                }
                else
                {
                    STSCTextHandler.ConvertToObject(file, File.ReadAllLines(args[i], Encoding.UTF8));
                    file.Save(Path.ChangeExtension(args[i], ".bin"));
                }
            }
        }

        /// <summary>
        /// 判断是否为 STSC2 脚本：签名 "STSC" 之后是形如 "2.0.7" 的版本字符串，
        /// 而老格式这里是 headerSize(u32) + version(u32)。
        /// </summary>
        static bool IsSTSC2(string path)
        {
            using (var fs = File.OpenRead(path))
            {
                var head = new byte[16];
                if (fs.Read(head, 0, head.Length) < head.Length)
                    return false;
                if (Encoding.ASCII.GetString(head, 0, 4) != "STSC")
                    return false;
                // 版本字符串里必然带 '.'（0x2E），老格式的两个 u32 不会有
                for (int i = 4; i < head.Length; ++i)
                    if (head[i] == (byte)'.')
                        return true;
                return false;
            }
        }
    }
}
