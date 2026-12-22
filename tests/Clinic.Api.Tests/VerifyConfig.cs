using System.Runtime.CompilerServices;

namespace Clinic.Api.Tests;

public static class VerifyConfig
{
    [ModuleInitializer]
    public static void Init()
    {
        UseProjectRelativeDirectory("Snapshots");
        VerifierSettings.DontScrubDateTimes();
        VerifierSettings.ScrubMembers("traceId");
    }
}
