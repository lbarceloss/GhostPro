using System;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Linq;

namespace GhostPro
{
    public class Mem
    {
        [DllImport("kernel32.dll")]
        private static extern IntPtr OpenProcess(int dwDesiredAccess, bool bInheritHandle, int dwProcessId);

        [DllImport("kernel32.dll")]
        private static extern bool ReadProcessMemory(IntPtr hProcess, IntPtr lpBaseAddress, byte[] lpBuffer, int dwSize, out int lpNumberOfBytesRead);

        [DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr hObject);

        private const int PROCESS_VM_READ = 0x0010;

        private const int PROCESS_WM_READ = 0x0010;        private const int PROCESS_ALL_ACCESS = 0x1F0FFF;
        private const int PROCESS_QUERY_INFORMATION = 0x0400;

        public Process TheProcess = null;
        public IntPtr pHandle = IntPtr.Zero;
        public IntPtr MainModuleBase = IntPtr.Zero;

        public bool OpenProcess(string procName)
        {
            if (procName.EndsWith(".exe"))
                procName = procName.Replace(".exe", "");

            Process[] procs = Process.GetProcessesByName(procName);
            if (procs.Length > 0)
            {
                TheProcess = procs[0];
                pHandle = OpenProcess(PROCESS_ALL_ACCESS, false, TheProcess.Id);

                if (TheProcess.MainModule != null)
                {
                    MainModuleBase = TheProcess.MainModule.BaseAddress;
                    return true;
                }
            }
            return false;
        }

        public float ReadFloat(string code, string file = "", bool noPrefix = false)
        {
            byte[] buffer = ReadBytes(code, 4);
            if (buffer == null) return 0.0f;
            return BitConverter.ToSingle(buffer, 0);
        }

        public int ReadInt(string code)
        {
            byte[] buffer = ReadBytes(code, 4);
            if (buffer == null) return 0;
            return BitConverter.ToInt32(buffer, 0);
        }

        public int ReadByte(string code)
        {
            byte[] buffer = ReadBytes(code, 1);
            if (buffer == null) return 0;
            return buffer[0];
        }

        public string ReadString(string code, string file = "", int length = 32)
        {
            byte[] buffer = ReadBytes(code, length);
            if (buffer == null) return "";

            string result = Encoding.UTF8.GetString(buffer).Split('\0')[0];
            return result;
        }

        public byte[] ReadBytes(string code, int length)
        {
            IntPtr address = GetAddress(code);
            if (address == IntPtr.Zero) return null;

            return ReadBytes(address, length);
        }

        public byte[] ReadBytes(IntPtr address, int length)
        {
            if (address == IntPtr.Zero) return null;

            byte[] buffer = new byte[length];
            int bytesRead;
            ReadProcessMemory(pHandle, address, buffer, length, out bytesRead);
            return buffer;
        }

        public IntPtr GetAddress(string code)
        {
            if (TheProcess == null || pHandle == IntPtr.Zero) return IntPtr.Zero;

            string[] parts = code.Split(',');

            string firstPart = parts[0].Trim();
            IntPtr finalAddress = IntPtr.Zero;

            if (firstPart.Contains("+"))
            {
                string[] moduleInfo = firstPart.Split('+');
                string moduleName = moduleInfo[0].Replace(".exe", "");

                int baseOffset = Convert.ToInt32(moduleInfo[1], 16);

                finalAddress = IntPtr.Add(MainModuleBase, baseOffset);
            }
            else
            {
                finalAddress = new IntPtr(Convert.ToInt32(firstPart, 16));
            }

            for (int i = 1; i < parts.Length; i++)
            {
                byte[] buff = new byte[4];
                int bytesRead;
                if (!ReadProcessMemory(pHandle, finalAddress, buff, 4, out bytesRead))
                    return IntPtr.Zero;

                int pointerAddress = BitConverter.ToInt32(buff, 0);
                int nextOffset = Convert.ToInt32(parts[i].Trim(), 16);

                finalAddress = new IntPtr(pointerAddress + nextOffset);
            }

            return finalAddress;
        }

        ~Mem()
        {
            if (pHandle != IntPtr.Zero)
                CloseHandle(pHandle);
        }
    }
}
