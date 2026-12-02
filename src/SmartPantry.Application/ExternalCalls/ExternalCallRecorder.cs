using System;
using System.Threading.Tasks;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Guids;
using Volo.Abp.Uow;

namespace SmartPantry.ExternalCalls;

public class ExternalCallRecorder : IExternalCallRecorder, ITransientDependency
{
    private readonly IRepository<ExternalCallLog, Guid> _repository;
    private readonly IUnitOfWorkManager _unitOfWorkManager;
    private readonly IGuidGenerator _guidGenerator;

    public ExternalCallRecorder(
        IRepository<ExternalCallLog, Guid> repository,
        IUnitOfWorkManager unitOfWorkManager,
        IGuidGenerator guidGenerator)
    {
        _repository = repository;
        _unitOfWorkManager = unitOfWorkManager;
        _guidGenerator = guidGenerator;
    }

    public async Task RecordAsync(ExternalCallType callType, int durationMs, ExternalCallResult result)
    {
        using var uow = _unitOfWorkManager.Begin(requiresNew: true, isTransactional: false);

        var log = new ExternalCallLog(_guidGenerator.Create(), callType, durationMs, result);
        await _repository.InsertAsync(log, autoSave: true);

        await uow.CompleteAsync();
    }
}