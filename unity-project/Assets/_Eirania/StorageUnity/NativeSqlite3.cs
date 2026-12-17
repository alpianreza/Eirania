using System;
using System.Runtime.InteropServices;
using System.Text;

namespace Eirania.Storage.Unity
{
    /// <summary>
    /// Minimal cross-platform P/Invoke bindings to native sqlite3 (no paid plugins).
    /// Supports both UTF-8 text and parameterized prepared statements.
    /// </summary>
    public static class NativeSqlite3
    {
        public const int SQLITE_OK = 0;
        public const int SQLITE_ROW = 100;
        public const int SQLITE_DONE = 101;
        public const int SQLITE_NULL = 5;
        public const int SQLITE_OPEN_READWRITE = 0x00000002;
        public const int SQLITE_OPEN_CREATE = 0x00000004;
        public const int SQLITE_OPEN_FULLMUTEX = 0x00010000;

        private static readonly IntPtr SQLITE_TRANSIENT = new IntPtr(-1);
        private const string DllName = "sqlite3";

        private static bool? _cachedAvailable;
        private static string _cachedVersion = string.Empty;

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_libversion")]
        private static extern IntPtr sqlite3_libversion();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_initialize")]
        private static extern int sqlite3_initialize();

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_open_v2")]
        private static extern int sqlite3_open_v2(byte[] filenameUtf8, out IntPtr db, int flags, IntPtr vfs);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_close_v2")]
        private static extern int sqlite3_close_v2(IntPtr db);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_exec")]
        private static extern int sqlite3_exec(IntPtr db, byte[] sqlUtf8, IntPtr callback, IntPtr arg, out IntPtr errmsg);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_free")]
        private static extern void sqlite3_free(IntPtr ptr);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_prepare_v2")]
        private static extern int sqlite3_prepare_v2(IntPtr db, byte[] sqlUtf8, int numBytes, out IntPtr stmt, out IntPtr tail);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_step")]
        private static extern int sqlite3_step(IntPtr stmt);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_finalize")]
        private static extern int sqlite3_finalize(IntPtr stmt);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_bind_text")]
        private static extern int sqlite3_bind_text(IntPtr stmt, int index, byte[] valUtf8, int nBytes, IntPtr destructor);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_bind_int")]
        private static extern int sqlite3_bind_int(IntPtr stmt, int index, int val);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_bind_double")]
        private static extern int sqlite3_bind_double(IntPtr stmt, int index, double val);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_bind_null")]
        private static extern int sqlite3_bind_null(IntPtr stmt, int index);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_column_type")]
        private static extern int sqlite3_column_type(IntPtr stmt, int col);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_column_text")]
        private static extern IntPtr sqlite3_column_text(IntPtr stmt, int col);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_column_bytes")]
        private static extern int sqlite3_column_bytes(IntPtr stmt, int col);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_column_int")]
        private static extern int sqlite3_column_int(IntPtr stmt, int col);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_column_double")]
        private static extern double sqlite3_column_double(IntPtr stmt, int col);

        [DllImport(DllName, CallingConvention = CallingConvention.Cdecl, EntryPoint = "sqlite3_errmsg")]
        private static extern IntPtr sqlite3_errmsg(IntPtr db);

        public static bool IsAvailable()
        {
            if (_cachedAvailable.HasValue) return _cachedAvailable.Value;
            try
            {
                IntPtr ptr = sqlite3_libversion();
                _cachedVersion = ReadNullTerminatedUtf8(ptr);
                if (!string.IsNullOrEmpty(_cachedVersion))
                {
                    sqlite3_initialize();
                    _cachedAvailable = true;
                }
                else
                {
                    _cachedAvailable = false;
                }
            }
            catch
            {
                _cachedAvailable = false;
                _cachedVersion = string.Empty;
            }
            return _cachedAvailable.Value;
        }

        public static string GetVersion()
        {
            IsAvailable();
            return _cachedVersion;
        }

        public static IntPtr Open(string path)
        {
            IntPtr db;
            int rc = sqlite3_open_v2(ToNullTerminatedUtf8(path), out db, SQLITE_OPEN_READWRITE | SQLITE_OPEN_CREATE | SQLITE_OPEN_FULLMUTEX, IntPtr.Zero);
            if (rc != SQLITE_OK)
            {
                string err = (db != IntPtr.Zero) ? GetErrorMessage(db) : ("code " + rc);
                if (db != IntPtr.Zero) sqlite3_close_v2(db);
                throw new InvalidOperationException("sqlite3_open_v2 failed: " + err);
            }
            return db;
        }

        public static void Close(IntPtr db)
        {
            if (db != IntPtr.Zero) sqlite3_close_v2(db);
        }

        public static void Exec(IntPtr db, string sql)
        {
            IntPtr errPtr;
            int rc = sqlite3_exec(db, ToNullTerminatedUtf8(sql), IntPtr.Zero, IntPtr.Zero, out errPtr);
            if (rc != SQLITE_OK)
            {
                string msg = ReadNullTerminatedUtf8(errPtr);
                if (errPtr != IntPtr.Zero) sqlite3_free(errPtr);
                throw new InvalidOperationException("sqlite3_exec failed (" + rc + "): " + msg);
            }
        }

        public static IntPtr Prepare(IntPtr db, string sql)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(sql);
            IntPtr stmt;
            IntPtr tail;
            int rc = sqlite3_prepare_v2(db, bytes, bytes.Length, out stmt, out tail);
            if (rc != SQLITE_OK)
            {
                throw new InvalidOperationException("sqlite3_prepare_v2 failed (" + rc + "): " + GetErrorMessage(db));
            }
            return stmt;
        }

        public static int Step(IntPtr stmt) { return sqlite3_step(stmt); }
        public static void FinalizeStmt(IntPtr stmt) { if (stmt != IntPtr.Zero) sqlite3_finalize(stmt); }

        public static void BindTextOrNull(IntPtr stmt, int index, string value)
        {
            if (value == null)
            {
                sqlite3_bind_null(stmt, index);
                return;
            }
            byte[] bytes = Encoding.UTF8.GetBytes(value);
            sqlite3_bind_text(stmt, index, bytes, bytes.Length, SQLITE_TRANSIENT);
        }

        public static void BindInt(IntPtr stmt, int index, int value) { sqlite3_bind_int(stmt, index, value); }
        public static void BindDouble(IntPtr stmt, int index, double value) { sqlite3_bind_double(stmt, index, value); }

        public static string ColumnTextOrNull(IntPtr stmt, int col)
        {
            if (sqlite3_column_type(stmt, col) == SQLITE_NULL) return null;
            IntPtr ptr = sqlite3_column_text(stmt, col);
            int len = sqlite3_column_bytes(stmt, col);
            if (ptr == IntPtr.Zero || len <= 0) return string.Empty;
            byte[] buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }

        public static int ColumnInt(IntPtr stmt, int col) { return sqlite3_column_int(stmt, col); }
        public static double ColumnDouble(IntPtr stmt, int col) { return sqlite3_column_double(stmt, col); }

        public static string GetErrorMessage(IntPtr db)
        {
            if (db == IntPtr.Zero) return string.Empty;
            return ReadNullTerminatedUtf8(sqlite3_errmsg(db));
        }

        private static byte[] ToNullTerminatedUtf8(string s)
        {
            byte[] raw = Encoding.UTF8.GetBytes(s ?? string.Empty);
            byte[] terminated = new byte[raw.Length + 1];
            Buffer.BlockCopy(raw, 0, terminated, 0, raw.Length);
            return terminated;
        }

        private static string ReadNullTerminatedUtf8(IntPtr ptr)
        {
            if (ptr == IntPtr.Zero) return string.Empty;
            int len = 0;
            while (Marshal.ReadByte(ptr, len) != 0) len++;
            if (len == 0) return string.Empty;
            byte[] buf = new byte[len];
            Marshal.Copy(ptr, buf, 0, len);
            return Encoding.UTF8.GetString(buf);
        }
    }
}
