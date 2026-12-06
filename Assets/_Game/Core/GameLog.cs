using System;
using System.Diagnostics;
using Debug = UnityEngine.Debug;
using Object = UnityEngine.Object;

namespace GoldMineFrontier.Core
{
    /// <summary>
    /// The one place game code writes to the log, so every message has the same shape:
    /// "[Category] What happened: why (values)". Category is the module or system name (Boot, Events, Save, Economy).
    /// Info is for development only and is removed from release builds; Warning/Error always stay.
    /// (개발용 로그와 오류 메시지 양식을 하나로 통일)
    /// </summary>
    public static class GameLog
    {
        /// <summary>Builds "[Category] message". Used by all log methods and by tests.</summary>
        public static string Format(string category, string message)
        {
            string cat = string.IsNullOrWhiteSpace(category) ? "Game" : category.Trim();
            return "[" + cat + "] " + (message ?? string.Empty);
        }

        /// <summary>Development-only progress message. Compiled out of release builds.</summary>
        [Conditional("UNITY_EDITOR"), Conditional("DEVELOPMENT_BUILD")]
        public static void Info(string category, string message, Object context = null)
        {
            Debug.Log(Format(category, message), context);
        }

        /// <summary>Something unexpected that the game handled (a request was refused, data was ignored).</summary>
        public static void Warning(string category, string message, Object context = null)
        {
            Debug.LogWarning(Format(category, message), context);
        }

        /// <summary>A bug or broken data: the game could not do what it should.</summary>
        public static void Error(string category, string message, Object context = null)
        {
            Debug.LogError(Format(category, message), context);
        }

        /// <summary>Logs an error line with context, then the exception with its stack trace.</summary>
        public static void Exception(string category, string message, Exception exception, Object context = null)
        {
            Debug.LogError(Format(category, message + (exception != null ? ": " + exception.GetType().Name + " " + exception.Message : string.Empty)), context);
            if (exception != null)
            {
                Debug.LogException(exception, context);
            }
        }
    }
}
