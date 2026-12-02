using System;
using Shouldly;
using Xunit;

namespace SmartPantry.ExternalCalls;

public class ExternalCallLogTests
{
    [Fact]
    public void Debe_guardar_tipo_duracion_y_resultado()
    {
        var log = new ExternalCallLog(Guid.NewGuid(), ExternalCallType.Text, 120, ExternalCallResult.Error);

        log.CallType.ShouldBe(ExternalCallType.Text);
        log.DurationMs.ShouldBe(120);
        log.Result.ShouldBe(ExternalCallResult.Error);
    }

    [Fact]
    public void Debe_corregir_una_duracion_negativa_a_cero()
    {
        var log = new ExternalCallLog(Guid.NewGuid(), ExternalCallType.Barcode, -5, ExternalCallResult.Success);

        log.DurationMs.ShouldBe(0);
    }
}