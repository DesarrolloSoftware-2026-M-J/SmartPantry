using System;
using Volo.Abp.Auditing;
using Volo.Abp.Domain.Entities;

namespace SmartPantry.ExternalCalls;

public class ExternalCallLog : AggregateRoot<Guid>, IHasCreationTime
{
    public ExternalCallType CallType { get; private set; }
    public int DurationMs { get; private set; }
    public ExternalCallResult Result { get; private set; }
    public DateTime CreationTime { get; set; }

    private ExternalCallLog()
    {
    }

    public ExternalCallLog(
        Guid id,
        ExternalCallType callType,
        int durationMs,
        ExternalCallResult result)
        : base(id)
    {
        CallType = callType;
        DurationMs = Math.Max(durationMs, 0);
        Result = result;
    }
}