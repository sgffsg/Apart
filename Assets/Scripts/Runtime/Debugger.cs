using UnityEngine;

namespace Scripts.Runtime
{
    public static class Debugger
    {
        public static void Log(object log)
        {
            Debug.Log(string.Format("{0}", log));
        }

        public static void Log(LogType type, object log)
        {
            Debug.Log(string.Format("[{0}] {1}", type, log));
        }

        public static void ClearConsole()
        {
#if UNITY_EDITOR
            var logEntries = System.Type.GetType("UnityEditor.LogEntries, UnityEditor.dll");
            if (logEntries == null)
            {
                return;
            }

            var clearMethod = logEntries.GetMethod("Clear", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public);
            clearMethod?.Invoke(null, null);
#endif
        }
    }
}
