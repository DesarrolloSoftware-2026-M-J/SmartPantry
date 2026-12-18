using System;
using System.Threading;
using System.Threading.Tasks;
using NSubstitute;
using NSubstitute.ExceptionExtensions;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;
using Xunit;

namespace SmartPantry.ExternalCalls;

public class ExternalCallRecorderUnitTests
{
    private readonly IRepository<ExternalCallLog, Guid> _repo = Substitute.For<IRepository<ExternalCallLog, Guid>>();
    private readonly IUnitOfWorkManager _uowManager = Substitute.For<IUnitOfWorkManager>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly ExternalCallRecorder _recorder;

    public ExternalCallRecorderUnitTests()
    {
        _uowManager.Begin(Arg.Any<AbpUnitOfWorkOptions>(), Arg.Any<bool>()).Returns(_uow);
        _recorder = new ExternalCallRecorder(_repo, _uowManager, SimpleGuidGenerator.Instance);
    }

    [Fact]
    public async Task Should_Insert_Log_With_Given_Data_And_Complete_The_Unit_Of_Work()
    {
        await _recorder.RecordAsync(ExternalCallType.Text, 250, ExternalCallResult.Success);

        await _repo.Received(1).InsertAsync(
            Arg.Is<ExternalCallLog>(l =>
                l.CallType == ExternalCallType.Text &&
                l.DurationMs == 250 &&
                l.Result == ExternalCallResult.Success),
            true,
            Arg.Any<CancellationToken>());
        await _uow.Received(1).CompleteAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_Record_Errors_Too()
    {
        await _recorder.RecordAsync(ExternalCallType.Barcode, 10, ExternalCallResult.Error);

        await _repo.Received(1).InsertAsync(
            Arg.Is<ExternalCallLog>(l => l.Result == ExternalCallResult.Error),
            true,
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Should_Not_Complete_Unit_Of_Work_When_Insert_Fails()
    {
        _repo.InsertAsync(Arg.Any<ExternalCallLog>(), Arg.Any<bool>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new InvalidOperationException("falla simulada"));

        await Should.ThrowAsync<InvalidOperationException>(
            () => _recorder.RecordAsync(ExternalCallType.Barcode, 10, ExternalCallResult.Success));

        await _uow.DidNotReceive().CompleteAsync(Arg.Any<CancellationToken>());
    }
}