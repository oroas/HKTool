using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace HKPracticeToolLauncher
{
    public static class MonoInjector
    {
        private const uint PROCESS_ALL_ACCESS = 0x001F0FFF;
        private const uint MEM_COMMIT = 0x1000;
        private const uint MEM_RESERVE = 0x2000;
        private const uint MEM_RELEASE = 0x8000;
        private const uint PAGE_EXECUTE_READWRITE = 0x40;
        private const uint PAGE_READWRITE = 0x04;
        private const uint INFINITE = 0xFFFFFFFF;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr VirtualAllocEx(IntPtr hProcess, IntPtr lpAddress, UIntPtr dwSize, uint flAllocationType, uint flProtect);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool VirtualFreeEx(IntPtr hProcess, IntPtr lpAddress, UIntPtr dwSize, uint dwFreeType);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool WriteProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, UIntPtr nSize, out UIntPtr lpNumberOfBytesWritten);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr CreateRemoteThread(IntPtr hProcess, IntPtr lpThreadAttributes, UIntPtr dwStackSize, IntPtr lpStartAddress, IntPtr lpParameter, uint dwCreationFlags, out uint lpThreadId);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern uint WaitForSingleObject(IntPtr hHandle, uint dwMilliseconds);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetExitCodeThread(IntPtr hThread, out uint lpExitCode);

        public static bool Inject(Process proc, string dllPath, string nsName, string className, string methodName, out string error)
        {
            error = null;
            if (proc == null || proc.HasExited)
            {
                error = "Target process is not running.";
                return false;
            }

            if (!File.Exists(dllPath))
            {
                error = "DLL not found: " + dllPath;
                return false;
            }

            // 1. Find mono-2.0-bdwgc.dll in target process
            ProcessModule monoMod = null;
            proc.Refresh();
            foreach (ProcessModule m in proc.Modules)
            {
                if (string.Equals(m.ModuleName, "mono-2.0-bdwgc.dll", StringComparison.OrdinalIgnoreCase))
                {
                    monoMod = m;
                    break;
                }
            }

            if (monoMod == null)
            {
                error = "mono-2.0-bdwgc.dll is not loaded in target process yet.";
                return false;
            }

            // 2. Parse PE exports from mono-2.0-bdwgc.dll on disk
            Dictionary<string, uint> exports;
            try
            {
                exports = ReadPeExports(monoMod.FileName);
            }
            catch (Exception ex)
            {
                error = "Failed to parse Mono DLL exports: " + ex.Message;
                return false;
            }

            string[] needed = new string[]
            {
                "mono_get_root_domain",
                "mono_thread_attach",
                "mono_domain_assembly_open",
                "mono_assembly_get_image",
                "mono_class_from_name",
                "mono_class_get_method_from_name",
                "mono_runtime_invoke"
            };

            long baseAddr = monoMod.BaseAddress.ToInt64();
            long[] fnAddrs = new long[needed.Length];
            for (int i = 0; i < needed.Length; i++)
            {
                uint rva;
                if (!exports.TryGetValue(needed[i], out rva))
                {
                    error = "Missing export in mono-2.0-bdwgc.dll: " + needed[i];
                    return false;
                }
                fnAddrs[i] = baseAddr + rva;
            }

            IntPtr hProc = OpenProcess(PROCESS_ALL_ACCESS, false, proc.Id);
            if (hProc == IntPtr.Zero)
            {
                error = "OpenProcess failed (Win32 error " + Marshal.GetLastWin32Error() + "). Try running as Administrator.";
                return false;
            }

            IntPtr remoteStrings = IntPtr.Zero;
            IntPtr remoteData = IntPtr.Zero;
            IntPtr remoteCode = IntPtr.Zero;

            try
            {
                // 3. Write UTF-8 strings into target process
                byte[] bDll = Encoding.UTF8.GetBytes(dllPath + "\0");
                byte[] bNs = Encoding.UTF8.GetBytes(nsName + "\0");
                byte[] bCls = Encoding.UTF8.GetBytes(className + "\0");
                byte[] bMth = Encoding.UTF8.GetBytes(methodName + "\0");

                int totalStrLen = bDll.Length + bNs.Length + bCls.Length + bMth.Length;
                remoteStrings = VirtualAllocEx(hProc, IntPtr.Zero, (UIntPtr)totalStrLen, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (remoteStrings == IntPtr.Zero)
                {
                    error = "VirtualAllocEx (strings) failed.";
                    return false;
                }

                byte[] strBlob = new byte[totalStrLen];
                int off = 0;
                long pDll = remoteStrings.ToInt64() + off; Buffer.BlockCopy(bDll, 0, strBlob, off, bDll.Length); off += bDll.Length;
                long pNs  = remoteStrings.ToInt64() + off; Buffer.BlockCopy(bNs,  0, strBlob, off, bNs.Length);  off += bNs.Length;
                long pCls = remoteStrings.ToInt64() + off; Buffer.BlockCopy(bCls, 0, strBlob, off, bCls.Length); off += bCls.Length;
                long pMth = remoteStrings.ToInt64() + off; Buffer.BlockCopy(bMth, 0, strBlob, off, bMth.Length);

                UIntPtr written;
                if (!WriteProcessMemory(hProc, remoteStrings, strBlob, (UIntPtr)strBlob.Length, out written))
                {
                    error = "WriteProcessMemory (strings) failed.";
                    return false;
                }

                // 4. Write INJECT_DATA struct (11 x 8-byte pointers = 88 bytes)
                byte[] dataBlob = new byte[88];
                for (int i = 0; i < 7; i++)
                {
                    BitConverter.GetBytes(fnAddrs[i]).CopyTo(dataBlob, i * 8);
                }
                BitConverter.GetBytes(pDll).CopyTo(dataBlob, 0x38);
                BitConverter.GetBytes(pNs).CopyTo(dataBlob,  0x40);
                BitConverter.GetBytes(pCls).CopyTo(dataBlob, 0x48);
                BitConverter.GetBytes(pMth).CopyTo(dataBlob, 0x50);

                remoteData = VirtualAllocEx(hProc, IntPtr.Zero, (UIntPtr)dataBlob.Length, MEM_COMMIT | MEM_RESERVE, PAGE_READWRITE);
                if (remoteData == IntPtr.Zero || !WriteProcessMemory(hProc, remoteData, dataBlob, (UIntPtr)dataBlob.Length, out written))
                {
                    error = "Failed to allocate/write INJECT_DATA.";
                    return false;
                }

                // 5. Build x64 shellcode stub
                byte[] code = BuildX64Stub();
                remoteCode = VirtualAllocEx(hProc, IntPtr.Zero, (UIntPtr)code.Length, MEM_COMMIT | MEM_RESERVE, PAGE_EXECUTE_READWRITE);
                if (remoteCode == IntPtr.Zero || !WriteProcessMemory(hProc, remoteCode, code, (UIntPtr)code.Length, out written))
                {
                    error = "Failed to allocate/write shellcode.";
                    return false;
                }

                // 6. Execute in remote thread
                uint tid;
                IntPtr hThread = CreateRemoteThread(hProc, IntPtr.Zero, UIntPtr.Zero, remoteCode, remoteData, 0, out tid);
                if (hThread == IntPtr.Zero)
                {
                    error = "CreateRemoteThread failed (Win32 error " + Marshal.GetLastWin32Error() + ").";
                    return false;
                }

                WaitForSingleObject(hThread, 15000);
                uint exitCode = 0;
                GetExitCodeThread(hThread, out exitCode);
                CloseHandle(hThread);

                if (exitCode != 1)
                {
                    error = "Mono injection stub returned failure (exitCode=" + exitCode + ").";
                    return false;
                }

                return true;
            }
            finally
            {
                if (remoteCode != IntPtr.Zero) VirtualFreeEx(hProc, remoteCode, UIntPtr.Zero, MEM_RELEASE);
                if (remoteData != IntPtr.Zero) VirtualFreeEx(hProc, remoteData, UIntPtr.Zero, MEM_RELEASE);
                if (remoteStrings != IntPtr.Zero) VirtualFreeEx(hProc, remoteStrings, UIntPtr.Zero, MEM_RELEASE);
                CloseHandle(hProc);
            }
        }

        private static byte[] BuildX64Stub()
        {
            // x64 ThreadProc(INJECT_DATA* rcx)
            // Prologue:
            //   53                   push rbx
            //   56                   push rsi
            //   57                   push rdi
            //   48 83 EC 20          sub rsp, 0x20
            //   48 89 CB             mov rbx, rcx
            // 1) mono_get_root_domain():
            //   FF 13                call qword ptr [rbx + 0x00]
            //   48 85 C0             test rax, rax
            //   74 4C                jz fail
            //   48 89 C6             mov rsi, rax
            // 2) mono_thread_attach(domain):
            //   48 89 F1             mov rcx, rsi
            //   FF 53 08             call qword ptr [rbx + 0x08]
            // 3) mono_domain_assembly_open(domain, dllPath):
            //   48 89 F1             mov rcx, rsi
            //   48 8B 53 38          mov rdx, qword ptr [rbx + 0x38]
            //   FF 53 10             call qword ptr [rbx + 0x10]
            //   48 85 C0             test rax, rax
            //   74 37                jz fail
            // 4) mono_assembly_get_image(assembly):
            //   48 89 C1             mov rcx, rax
            //   FF 53 18             call qword ptr [rbx + 0x18]
            //   48 85 C0             test rax, rax
            //   74 2B                jz fail
            // 5) mono_class_from_name(image, ns, cls):
            //   48 89 C1             mov rcx, rax
            //   48 8B 53 40          mov rdx, qword ptr [rbx + 0x40]
            //   4C 8B 43 48          mov r8,  qword ptr [rbx + 0x48]
            //   FF 53 20             call qword ptr [rbx + 0x20]
            //   48 85 C0             test rax, rax
            //   74 18                jz fail
            // 6) mono_class_get_method_from_name(klass, method, 0):
            //   48 89 C1             mov rcx, rax
            //   48 8B 53 50          mov rdx, qword ptr [rbx + 0x50]
            //   45 31 C0             xor r8d, r8d
            //   FF 53 28             call qword ptr [rbx + 0x28]
            //   48 85 C0             test rax, rax
            //   74 05                jz fail
            // 7) mono_runtime_invoke(method, NULL, NULL, NULL):
            //   48 89 C1             mov rcx, rax
            //   31 D2                xor edx, edx
            //   45 31 C0             xor r8d, r8d
            //   45 31 C9             xor r9d, r9d
            //   FF 53 30             call qword ptr [rbx + 0x30]
            //   B8 01 00 00 00       mov eax, 1
            //   EB 02                jmp done
            // fail:
            //   31 C0                xor eax, eax
            // done:
            //   48 83 C4 20          add rsp, 0x20
            //   5F                   pop rdi
            //   5E                   pop rsi
            //   5B                   pop rbx
            //   C3                   ret

            // Let's emit with exact branch offsets computed dynamically so there's zero chance of a miscounted jump!
            var buf = new List<byte>();
            var jzFixups = new List<int>();

            // Prologue
            buf.AddRange(new byte[] { 0x53, 0x56, 0x57, 0x48, 0x83, 0xEC, 0x20, 0x48, 0x89, 0xCB });

            // 1) mono_get_root_domain()
            buf.AddRange(new byte[] { 0xFF, 0x13 }); // call [rbx]
            buf.AddRange(new byte[] { 0x48, 0x85, 0xC0, 0x74, 0x00 }); // test rax, rax; jz fail
            jzFixups.Add(buf.Count - 1);
            buf.AddRange(new byte[] { 0x48, 0x89, 0xC6 }); // mov rsi, rax

            // 2) mono_thread_attach(rsi)
            buf.AddRange(new byte[] { 0x48, 0x89, 0xF1, 0xFF, 0x53, 0x08 });

            // 3) mono_domain_assembly_open(rsi, [rbx+0x38])
            buf.AddRange(new byte[] { 0x48, 0x89, 0xF1, 0x48, 0x8B, 0x53, 0x38, 0xFF, 0x53, 0x10 });
            buf.AddRange(new byte[] { 0x48, 0x85, 0xC0, 0x74, 0x00 });
            jzFixups.Add(buf.Count - 1);

            // 4) mono_assembly_get_image(rax)
            buf.AddRange(new byte[] { 0x48, 0x89, 0xC1, 0xFF, 0x53, 0x18 });
            buf.AddRange(new byte[] { 0x48, 0x85, 0xC0, 0x74, 0x00 });
            jzFixups.Add(buf.Count - 1);

            // 5) mono_class_from_name(rax, [rbx+0x40], [rbx+0x48])
            buf.AddRange(new byte[] { 0x48, 0x89, 0xC1, 0x48, 0x8B, 0x53, 0x40, 0x4C, 0x8B, 0x43, 0x48, 0xFF, 0x53, 0x20 });
            buf.AddRange(new byte[] { 0x48, 0x85, 0xC0, 0x74, 0x00 });
            jzFixups.Add(buf.Count - 1);

            // 6) mono_class_get_method_from_name(rax, [rbx+0x50], 0)
            buf.AddRange(new byte[] { 0x48, 0x89, 0xC1, 0x48, 0x8B, 0x53, 0x50, 0x45, 0x31, 0xC0, 0xFF, 0x53, 0x28 });
            buf.AddRange(new byte[] { 0x48, 0x85, 0xC0, 0x74, 0x00 });
            jzFixups.Add(buf.Count - 1);

            // 7) mono_runtime_invoke(rax, 0, 0, 0)
            buf.AddRange(new byte[] { 0x48, 0x89, 0xC1, 0x31, 0xD2, 0x45, 0x31, 0xC0, 0x45, 0x31, 0xC9, 0xFF, 0x53, 0x30 });
            buf.AddRange(new byte[] { 0xB8, 0x01, 0x00, 0x00, 0x00 }); // mov eax, 1
            buf.AddRange(new byte[] { 0xEB, 0x02 }); // jmp done

            int failOffset = buf.Count;
            buf.AddRange(new byte[] { 0x31, 0xC0 }); // xor eax, eax

            // Epilogue
            buf.AddRange(new byte[] { 0x48, 0x83, 0xC4, 0x20, 0x5F, 0x5E, 0x5B, 0xC3 });

            // Patch all jz rel8 offsets
            for (int i = 0; i < jzFixups.Count; i++)
            {
                int immIdx = jzFixups[i];
                int nextIp = immIdx + 1;
                buf[immIdx] = (byte)(failOffset - nextIp);
            }

            return buf.ToArray();
        }

        private static Dictionary<string, uint> ReadPeExports(string pePath)
        {
            var result = new Dictionary<string, uint>(StringComparer.Ordinal);
            byte[] pe = File.ReadAllBytes(pePath);

            int e_lfanew = BitConverter.ToInt32(pe, 0x3C);
            int numSections = BitConverter.ToUInt16(pe, e_lfanew + 6);
            int optHeaderSize = BitConverter.ToUInt16(pe, e_lfanew + 20);
            int optHeaderOffset = e_lfanew + 24;
            ushort magic = BitConverter.ToUInt16(pe, optHeaderOffset);
            bool is64 = (magic == 0x20B);

            int dataDirOffset = optHeaderOffset + (is64 ? 112 : 96);
            uint exportRva = BitConverter.ToUInt32(pe, dataDirOffset);
            if (exportRva == 0) return result;

            int sectionTableOffset = optHeaderOffset + optHeaderSize;
            int exportFileOff = RvaToFileOffset(pe, sectionTableOffset, numSections, exportRva);
            if (exportFileOff < 0) return result;

            uint numberOfNames = BitConverter.ToUInt32(pe, exportFileOff + 24);
            uint addrOfFunctionsRva = BitConverter.ToUInt32(pe, exportFileOff + 28);
            uint addrOfNamesRva = BitConverter.ToUInt32(pe, exportFileOff + 32);
            uint addrOfOrdinalsRva = BitConverter.ToUInt32(pe, exportFileOff + 36);

            int fnOff = RvaToFileOffset(pe, sectionTableOffset, numSections, addrOfFunctionsRva);
            int nameOff = RvaToFileOffset(pe, sectionTableOffset, numSections, addrOfNamesRva);
            int ordOff = RvaToFileOffset(pe, sectionTableOffset, numSections, addrOfOrdinalsRva);

            for (uint i = 0; i < numberOfNames; i++)
            {
                uint nameRva = BitConverter.ToUInt32(pe, nameOff + (int)(i * 4));
                int strOff = RvaToFileOffset(pe, sectionTableOffset, numSections, nameRva);
                if (strOff < 0) continue;

                int end = strOff;
                while (end < pe.Length && pe[end] != 0) end++;
                string fnName = Encoding.ASCII.GetString(pe, strOff, end - strOff);

                ushort ordinal = BitConverter.ToUInt16(pe, ordOff + (int)(i * 2));
                uint fnRva = BitConverter.ToUInt32(pe, fnOff + ordinal * 4);
                result[fnName] = fnRva;
            }

            return result;
        }

        private static int RvaToFileOffset(byte[] pe, int sectionTableOffset, int numSections, uint rva)
        {
            for (int i = 0; i < numSections; i++)
            {
                int sec = sectionTableOffset + i * 40;
                uint virtSize = BitConverter.ToUInt32(pe, sec + 8);
                uint virtAddr = BitConverter.ToUInt32(pe, sec + 12);
                uint rawSize = BitConverter.ToUInt32(pe, sec + 16);
                uint rawPtr = BitConverter.ToUInt32(pe, sec + 20);
                uint span = Math.Max(virtSize, rawSize);
                if (rva >= virtAddr && rva < virtAddr + span)
                {
                    return (int)(rawPtr + (rva - virtAddr));
                }
            }
            return -1;
        }
    }
}
