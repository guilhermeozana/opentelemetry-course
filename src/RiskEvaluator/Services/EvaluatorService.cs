using System.Diagnostics;
using Grpc.Core;
using OpenTelemetry;
using OpenTelemetry.Trace;
using RiskEvaluator.Services.Rules;
using Status = OpenTelemetry.Trace.Status;

namespace RiskEvaluator.Services;

public class EvaluatorService : Evaluator.EvaluatorBase
{
    private readonly ILogger<EvaluatorService> _logger;
    private readonly IEnumerable<IRule> _rules;

    public EvaluatorService(ILogger<EvaluatorService> logger, IEnumerable<IRule> rules)
    {
        _logger = logger;
        _rules = rules;
    }

    public override Task<RiskEvaluationReply> Evaluate(RiskEvaluationRequest request, ServerCallContext context)
    {
        try
        {
            var clientId = Baggage.Current.GetBaggage("client.id");
            _logger.LogInformation("Evaluating risk for {Email} {id}", request.Email, clientId);

            Activity.Current?.SetTag("client.id", clientId);
        
            var score = _rules.Sum(rule => rule.Evaluate(request));

            var level = score switch
            {
                <= 5 =>  RiskLevel.Low,
                <= 20 => RiskLevel.Medium,
                _ => RiskLevel.High
            };
        
            Activity.Current?.SetTag("evaluation.email", request.Email);

            Activity.Current?.AddEvent(new ActivityEvent(
                name: "RiskResult",
                tags: new ActivityTagsCollection(
                    new KeyValuePair<string, object?>[]
                    {
                        new("risk.score", score),
                        new("risk.level", level)
                    }
                )
            ));
        
            return Task.FromResult(new RiskEvaluationReply()
            {
                RiskLevel = level,
            });
        }
        catch (Exception e)
        {
            Activity.Current?.SetStatus(ActivityStatusCode.Error);
            Activity.Current?.AddException(e);
            
            return Task.FromResult(new RiskEvaluationReply()
            {
                RiskLevel = RiskLevel.High
            });
        }
        
        
    }
}