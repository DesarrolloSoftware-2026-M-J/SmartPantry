using System.Threading.Tasks;

namespace SmartPantry.ExternalCalls;

public interface IExternalCallRecorder
{
    Task RecordAsync(ExternalCallType callType, int durationMs, ExternalCallResult result);
}