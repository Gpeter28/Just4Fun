using System;
using UnityEngine;

namespace Just4Fun.Utils
{
    public static class DebugLogger
    {
        public static void UnityLog(object message, UnityEngine.Object context = null)
        {
            if (context == null)
            {
                Debug.Log(message);
                return;
            }

            Debug.Log(message, context);
        }

        public static void UnityWarning(object message, UnityEngine.Object context = null)
        {
            if (context == null)
            {
                Debug.LogWarning(message);
                return;
            }

            Debug.LogWarning(message, context);
        }

        public static void UnityError(object message, UnityEngine.Object context = null)
        {
            if (context == null)
            {
                Debug.LogError(message);
                return;
            }

            Debug.LogError(message, context);
        }

        public static void UnityException(Exception exception, UnityEngine.Object context = null)
        {
            if (context == null)
            {
                Debug.LogException(exception);
                return;
            }

            Debug.LogException(exception, context);
        }
    }
}

