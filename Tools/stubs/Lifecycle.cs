// Stubs for Unity 6.5+'s statics clean-up attributes (Unity.Scripting.LifecycleManagement), so compile_check knows them.
namespace Unity.Scripting.LifecycleManagement
{
    [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Struct | System.AttributeTargets.Property | System.AttributeTargets.Field | System.AttributeTargets.Event, AllowMultiple = true)]
    public sealed class AutoStaticsCleanupAttribute : System.Attribute { }
    [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Struct | System.AttributeTargets.Property | System.AttributeTargets.Field | System.AttributeTargets.Event, AllowMultiple = true)]
    public sealed class NoAutoStaticsCleanupAttribute : System.Attribute { }
}
