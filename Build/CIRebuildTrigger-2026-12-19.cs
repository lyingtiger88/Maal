namespace Build;

// Triggers the Windows and Android GitHub Actions workflows after repository visibility changed.
internal static class CIRebuildTrigger
{
    internal const string Reason = "Public repository build retry 2026-12-19";
}
