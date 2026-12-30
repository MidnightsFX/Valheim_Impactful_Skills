using System.Runtime.CompilerServices;
using System.Text;

namespace ImpactfulSkills
{
    internal static class Logger
    {
        private static bool DebugEnabled => ValConfig.EnableDebugMode != null && ValConfig.EnableDebugMode.Value;

        public static void LogDebug(string message)
        {
            if (DebugEnabled) { ImpactfulSkills.Log.LogInfo(message); }
        }

        // The compiler picks this one for $"" messages, and skips building them while debug mode is off.
        public static void LogDebug(DebugMessage message)
        {
            if (DebugEnabled) { ImpactfulSkills.Log.LogInfo(message.ToString()); }
        }

        public static void LogInfo(string message) => ImpactfulSkills.Log.LogInfo(message);
        public static void LogWarning(string message) => ImpactfulSkills.Log.LogWarning(message);
        public static void LogError(string message) => ImpactfulSkills.Log.LogError(message);

        [InterpolatedStringHandler]
        internal readonly ref struct DebugMessage
        {
            private readonly StringBuilder text;

            public DebugMessage(int literalLength, int formattedCount, out bool enabled)
            {
                enabled = DebugEnabled;
                text = enabled ? new StringBuilder(literalLength) : null;
            }

            public void AppendLiteral(string value) => text.Append(value);
            public void AppendFormatted<T>(T value) => text.Append(value);
            public void AppendFormatted<T>(T value, string format) => text.AppendFormat("{0:" + format + "}", value);
            public override string ToString() => text.ToString();
        }
    }
}

namespace System.Runtime.CompilerServices
{
    // The compiler looks this up by name, and .NET Framework does not have it.
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Struct)]
    internal sealed class InterpolatedStringHandlerAttribute : Attribute { }
}
