using System.Diagnostics;

namespace RiskEvaluator.Diagnostics;

public static class ApplicationDiagnostics
{
    public static readonly string ActivitySourceName = "RiskEvaluator.Application";
    public static readonly ActivitySource ActivitySource = new(ActivitySourceName);
}