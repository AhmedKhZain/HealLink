using Common.Errors;
using Common.ResultOf;
using healLink.Application.Common.Interfaces.Repositories;
using healLink.Application.Common.Interfaces.Service;
using MediatR;

namespace healLink.Application.Patients.Commands.DeleteGuardian;

public class DeleteGuardianCommandHandler
    (IUnitOfWork unitOfWork,
    IPatientGuardianRepository guardianRepository) : IRequestHandler<DeleteGuardianCommand, ResultOf<Done>>
{
    public async Task<ResultOf<Done>> Handle(DeleteGuardianCommand request, CancellationToken cancellationToken)
    {
        var patientGuardian = await guardianRepository.GetPatientGuardianByIdAsync(request.patientguardianId, true);

        if (patientGuardian is null)
        {
            return Error.NotFound("PatientGuardian not found");
        }

        var ruselt = await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            guardianRepository.DeletePatientGuardian(patientGuardian);
            await Task.CompletedTask;
        });

        return new Done();
    }
}
